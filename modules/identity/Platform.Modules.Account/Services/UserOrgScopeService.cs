using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Platform.Authorization.Abstractions;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Account.Abstractions;
using Platform.Modules.IdentityAdmin.Abstractions;
using Platform.Modules.IdentityAdmin.Authorization;
using Platform.Modules.IdentityAdmin.Services;
using Platform.OrgStructure;
using Platform.OrgStructure.Models;
using Platform.OrgStructure.Services;
using Platform.Orgs.Services;
using Platform.Tenants.Services;

namespace Platform.Modules.Account.Services;

/// <summary>
/// Thông tin user sau đăng nhập (<c>GET /api/v1/me</c>) và gán phạm vi đơn vị cho user.
/// Đơn vị tổ chức đọc qua <see cref="IOrgStructureManager"/> — không phụ thuộc DbContext của host.
/// </summary>
public sealed class UserOrgScopeService(
    IHttpContextAccessor httpContextAccessor,
    IPermissionProvider permissions,
    IPermissionCatalogProvider permissionCatalog,
    RealmUserOperations realmUsers,
    IOrgStructureManager structure,
    ICurrentTenant<TenantCatalogProfile> currentTenant,
    ICurrentOrg<OrgCatalogOrgProfile> currentOrg) : IAccountMeService, IUserOrgScopeAdminService
{
    private static readonly HashSet<string> RootRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin",
        "Administrator",
        "TenantAdmin",
    };

    public async Task<AccountMeResponseDto> GetMeAsync(CancellationToken cancellationToken = default)
    {
        var (userId, principal) = RequirePrincipal();
        var grantedSet = new HashSet<string>(
            await permissions.GetPermissionsAsync(userId, cancellationToken).ConfigureAwait(false),
            StringComparer.Ordinal);
        ExpandWildcard(grantedSet);

        var user = await realmUsers.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        var roles = await ResolveRolesAsync(principal, user, cancellationToken).ConfigureAwait(false);
        var account = await BuildAccountAsync(userId, principal, user, cancellationToken).ConfigureAwait(false);
        var permissionCodes = grantedSet.OrderBy(code => code, StringComparer.Ordinal).ToArray();
        var grantedModules = ExtractGrantedModules(grantedSet);

        var anchor = await ResolveAnchorUnitAsync(userId, principal, cancellationToken).ConfigureAwait(false);
        if (anchor is null)
        {
            return new AccountMeResponseDto(permissionCodes, roles, grantedModules, null, [], account);
        }

        var descendants = await structure.GetDescendantsAsync(anchor.Id, cancellationToken).ConfigureAwait(false);
        var units = new[] { anchor }
            .Concat(descendants)
            .OrderBy(unit => unit.Path, StringComparer.Ordinal)
            .Select(ToDto)
            .ToArray();
        return new AccountMeResponseDto(permissionCodes, roles, grantedModules, ToDto(anchor), units, account);
    }

    public async Task<UserOrgScopeResultDto> SetUserScopeAsync(
        Guid userId,
        Guid? organizationalUnitId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await currentTenant.GetIdAsync(cancellationToken).ConfigureAwait(false);
        var orgId = await currentOrg.GetIdAsync(cancellationToken).ConfigureAwait(false);
        if (tenantId is null || tenantId == Guid.Empty || orgId is null || orgId == Guid.Empty)
            throw new ForbiddenException(OrgStructureErrorCode.WorkingScopeMissing);

        var user = await realmUsers.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
            throw new NotFoundException(AccountErrorCode.UserNotFound);

        string? unitType = null;
        string? path = null;
        string? legalEntityId = null;
        Guid? resolvedUnitId = null;
        if (organizationalUnitId is Guid unitId && unitId != Guid.Empty)
        {
            var units = await structure.ListUnitsAsync(
                new ListOrganizationalUnitsQuery(orgId.Value, null, null, null),
                cancellationToken).ConfigureAwait(false);
            var unit = units.FirstOrDefault(item => item.Id == unitId);
            if (unit is null)
                throw new NotFoundException(OrgStructureErrorCode.UnitNotFound);
            unitType = unit.UnitTypeCatalogItemId.ToString();
            path = unit.Path;
            legalEntityId = unit.BusinessProfileId?.ToString();
            resolvedUnitId = unit.Id;
        }

        await realmUsers.SyncOrgClaimsAsync(
                user,
                resolvedUnitId ?? Guid.Empty,
                unitType ?? string.Empty,
                legalEntityId,
                path ?? string.Empty,
                Guid.Empty,
                cancellationToken)
            .ConfigureAwait(false);

        return new UserOrgScopeResultDto(
            user.Id,
            user.OrganizationalUnitId,
            user.UnitType,
            legalEntityId,
            path);
    }

    /// <summary>Đơn vị neo của user: claim OrganizationalUnitId trước, cột trên user sau.</summary>
    public async Task<OrganizationalUnitDescriptor?> ResolveAnchorUnitAsync(
        Guid userId,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        Guid? unitId = null;
        if (Guid.TryParse(principal.FindFirstValue("OrganizationalUnitId"), out var claimUnitId)
            && claimUnitId != Guid.Empty)
        {
            unitId = claimUnitId;
        }
        else
        {
            var user = await realmUsers.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false);
            if (user?.OrganizationalUnitId is Guid columnId && columnId != Guid.Empty)
                unitId = columnId;
        }

        if (unitId is not Guid resolved || resolved == Guid.Empty)
            return null;

        try
        {
            return await structure.GetUnitAsync(resolved, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<string>> ResolveRolesAsync(
        ClaimsPrincipal principal,
        Platform.Authentication.Identity.Domain.User? user,
        CancellationToken cancellationToken)
    {
        var fromToken = principal.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        if (fromToken.Length > 0)
            return fromToken;

        if (user is null)
            return fromToken;

        return await realmUsers.GetRoleNamesAsync(user, cancellationToken).ConfigureAwait(false);
    }

    private async Task<AccountMeUserDto> BuildAccountAsync(
        Guid userId,
        ClaimsPrincipal principal,
        Platform.Authentication.Identity.Domain.User? user,
        CancellationToken cancellationToken)
    {
        string? displayName = null;
        string? email = null;
        var userName = BlankToNull(user?.UserName);
        if (user is not null)
        {
            email = BlankToNull(user.Email);
            var claimName = await realmUsers.GetDisplayNameAsync(user, cancellationToken).ConfigureAwait(false);
            displayName = BlankToNull(claimName);
        }

        userName ??= BlankToNull(principal.FindFirstValue(ClaimTypes.Name)) ?? string.Empty;
        return new AccountMeUserDto(userId, userName, displayName, email);
    }

    private (Guid UserId, ClaimsPrincipal Principal) RequirePrincipal()
    {
        var principal = httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
            throw new UnauthorizedException(AccountErrorCode.SessionInvalid);

        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(raw, out var userId))
            throw new UnauthorizedException(AccountErrorCode.SessionInvalid);

        return (userId, principal);
    }

    private void ExpandWildcard(HashSet<string> granted)
    {
        if (!granted.Contains(PermissionCatalog.Wildcard)
            && !granted.Contains(PermissionCatalog.SystemAll))
            return;

        foreach (var descriptor in permissionCatalog.GetAllPermissions())
            granted.Add(descriptor.Code);
    }

    /// <summary>
    /// Derive danh sách module prefix từ permissions đã grant, dùng catalog để chỉ chấp nhận code hợp lệ.
    /// Wildcard đã expand trước → admin tự nhiên có tất cả module.
    /// </summary>
    private IReadOnlyList<string> ExtractGrantedModules(HashSet<string> grantedSet)
    {
        return permissionCatalog.GetAllPermissions()
            .Where(d => grantedSet.Contains(d.Code))
            .Select(d => ExtractModulePrefix(d.Code))
            .Where(prefix => prefix is not null)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(m => m, StringComparer.Ordinal)
            .ToArray()!;
    }

    private static string? ExtractModulePrefix(string code)
    {
        var dot = code.IndexOf('.');
        return dot > 0 ? code[..dot] : null;
    }

    private static AccountMeOrgUnitDto ToDto(OrganizationalUnitDescriptor unit) =>
        new(unit.Id, unit.Code, unit.Name, unit.UnitTypeCatalogItemId.ToString(), unit.Path);

    private static string? BlankToNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return value.Trim();
    }
}
