using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Platform.Authentication;
using Platform.Authentication.Identity.Domain;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.Modules.IdentityAdmin.Services;

namespace Platform.Modules.IdentityAdmin.Authorization;

/// <summary>
/// API vận hành: user global (TenantId/OrgId null) hoặc user có claim <c>Platform.*</c> trực tiếp.
/// Các quyền <c>Platform.*.Manage</c> chỉ dùng menu FE — không mở toàn bộ API.
/// </summary>
public sealed class PlatformRootRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}

public sealed class PlatformRootAuthorizationHandler(
    PlatformIdentityManagers platformIdentity,
    IPlatformIdentityStore platformStore) : AuthorizationHandler<PlatformRootRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PlatformRootRequirement requirement)
    {
        var userId = ResolveUserId(context.User);
        if (userId is null)
            return;

        var user = await platformIdentity.Users.FindByIdAsync(userId.Value.ToString()).ConfigureAwait(false);
        if (user is null)
            return;

        var hasDirectPlatformClaim = await HasDirectPlatformClaimAsync(user).ConfigureAwait(false);
        var isGlobalPrincipal = user.TenantId is null && user.OrgId is null;
        if (!isGlobalPrincipal && !hasDirectPlatformClaim)
            return;

        var granted = await CollectPermissionsAsync(user).ConfigureAwait(false);
        var allowed = PermissionCatalog.Grants(granted, requirement.Permission)
            || PermissionCatalog.Grants(granted, PermissionCatalog.Wildcard)
            || PermissionCatalog.Grants(granted, PermissionCatalog.SystemAll);

        if (!allowed
            && isGlobalPrincipal
            && AccessTokenRealm.IsPlatform(context.User)
            && await IsAdminPlatformPrincipalAsync(user).ConfigureAwait(false))
        {
            allowed = true;
        }

        if (allowed)
            context.Succeed(requirement);
    }

    private async Task<bool> IsAdminPlatformPrincipalAsync(User user)
    {
        var roles = await platformIdentity.Users.GetRolesAsync(user).ConfigureAwait(false);
        return roles.Any(role =>
            string.Equals(role, SystemAuthorizationAligner.AdminRole, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<bool> HasDirectPlatformClaimAsync(User user)
    {
        var claims = await platformIdentity.Users.GetClaimsAsync(user).ConfigureAwait(false);

        return claims.Any(claim =>
            string.Equals(claim.Type, PermissionCatalog.ClaimType, StringComparison.Ordinal)
            && PlatformPermissionCodes.IsPlatformCode(claim.Value));
    }

    private async Task<IReadOnlyCollection<string>> CollectPermissionsAsync(User user)
    {
        var bag = new HashSet<string>(StringComparer.Ordinal);

        foreach (var claim in await platformIdentity.Users.GetClaimsAsync(user).ConfigureAwait(false))
        {
            if (string.Equals(claim.Type, PermissionCatalog.ClaimType, StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(claim.Value))
            {
                bag.Add(claim.Value);
            }
        }

        var db = platformStore.DbContext;
        var roleIds = await db.UserRoles
            .AsNoTracking()
            .Where(row => row.UserId == user.Id)
            .Select(row => row.RoleId)
            .ToListAsync()
            .ConfigureAwait(false);

        if (roleIds.Count == 0)
            return bag;

        var rolePermissions = await db.RoleClaims
            .AsNoTracking()
            .Where(row => roleIds.Contains(row.RoleId) && row.ClaimType == PermissionCatalog.ClaimType)
            .Select(row => row.ClaimValue ?? string.Empty)
            .ToListAsync()
            .ConfigureAwait(false);

        foreach (var permission in rolePermissions)
        {
            if (!string.IsNullOrWhiteSpace(permission))
                bag.Add(permission);
        }

        return bag;
    }

    private static Guid? ResolveUserId(ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : null;
    }
}