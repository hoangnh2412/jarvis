using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Platform.Authentication.Identity.Domain;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.Authorization.Services;
using Platform.Modules.IdentityAdmin.Abstractions;
using Platform.Modules.IdentityAdmin.Services;

namespace Platform.Modules.IdentityAdmin.Authorization;

/// <summary>
/// Đưa claim của ba role hệ thống về use case Jarvis §5.8, và bảo đảm đã có một user ADMIN.
/// Wildcard chỉ ở ADMIN: engine bỏ qua ABAC khi role cấp quyền mang <c>*</c>.
/// </summary>
public sealed class SystemAuthorizationAligner(
    IPlatformIdentityStore store,
    PlatformIdentityManagers platformIdentity,
    AuthorizationDataSeeder seeder,
    OperandValidator operandValidator,
    IPermissionCatalogProvider permissionCatalog)
{
    public const string AdminRole = "ADMIN";

    public const string TenantAdminRole = "TENANT_ADMIN";

    public const string OrgAdminRole = "ORG_ADMIN";

    public const string SameTenantPolicy = "P_SAME_TENANT";

    public const string SameOrgPolicy = "P_SAME_ORG";

    /// <summary>
    /// DEC-ARC-007: permission/policy seed cho TenantAdmin/OrgAdmin đã chuyển sang engine
    /// (step 02 — SystemRolePermissionEngine). AlignAsync giữ lại:
    /// - Catalog seed fallback (runtime, sau migration SQL)
    /// - EnsureBootstrapAdminAsync (System Install cần)
    /// - EnsurePlatformTenantClaimsForAdminUsersAsync (platform permission claims)
    /// </summary>
    public async Task AlignAsync(CancellationToken cancellationToken = default)
    {
        // Catalog seed fallback — migration SQL đã insert, runtime chỉ thêm phần chưa có
        await GetDb().SeedAsync(seeder.BuildCatalog(), operandValidator, cancellationToken).ConfigureAwait(false);

        await EnsureBootstrapAdminAsync(cancellationToken).ConfigureAwait(false);
        await EnsurePlatformTenantClaimsForAdminUsersAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsurePlatformTenantClaimsForAdminUsersAsync(CancellationToken cancellationToken)
    {
        var targets = await platformIdentity.Users.GetUsersInRoleAsync(AdminRole).ConfigureAwait(false);
        if (targets.Count == 0)
            targets = await platformIdentity.Users.GetUsersInRoleAsync(TenantAdminRole).ConfigureAwait(false);

        var platformCodes = PlatformPermissionClaimExtensions.GetPlatformPermissionCodes(permissionCatalog);
        foreach (var user in targets)
        {
            await platformIdentity.Users
                .EnsurePlatformPermissionClaimsAsync(user, platformCodes, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task EnsureUserPermissionClaimAsync(
        User user,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        var claims = await platformIdentity.Users.GetClaimsAsync(user).ConfigureAwait(false);
        if (claims.Any(claim =>
                string.Equals(claim.Type, PermissionCatalog.ClaimType, StringComparison.Ordinal)
                && string.Equals(claim.Value, permissionCode, StringComparison.Ordinal)))
        {
            return;
        }

        var added = await platformIdentity.Users.AddClaimAsync(
            user,
            new System.Security.Claims.Claim(PermissionCatalog.ClaimType, permissionCode))
            .ConfigureAwait(false);
        if (!added.Succeeded)
        {
            throw new InvalidOperationException(
                $"Không gán được claim {permissionCode} cho user {user.UserName}: "
                + string.Join("; ", added.Errors.Select(error => error.Description)));
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private async Task EnsureBootstrapAdminAsync(CancellationToken cancellationToken)
    {
        if ((await platformIdentity.Users.GetUsersInRoleAsync(AdminRole).ConfigureAwait(false)).Count > 0)
            return;

        var tenantAdmins = await platformIdentity.Users.GetUsersInRoleAsync(TenantAdminRole).ConfigureAwait(false);
        var bootstrap = tenantAdmins.OrderBy(user => user.Id).FirstOrDefault();
        if (bootstrap is null)
            return;

        var assigned = await platformIdentity.Users.AddToRoleAsync(bootstrap, AdminRole).ConfigureAwait(false);
        if (!assigned.Succeeded)
        {
            throw new InvalidOperationException(
                "Không gán được role ADMIN cho tài khoản cài đặt: "
                + string.Join("; ", assigned.Errors.Select(error => error.Description)));
        }
    }

    private static async Task<Guid?> FindRoleIdAsync(
        IdentityDbContextBase context,
        string normalizedName,
        CancellationToken cancellationToken)
    {
        return await context.Roles
            .Where(role => role.NormalizedName == normalizedName)
            .Select(role => (Guid?)role.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task EnsurePermissionsAsync(
        IdentityDbContextBase context,
        Guid roleId,
        IReadOnlyCollection<string> codes,
        CancellationToken cancellationToken)
    {
        var existing = await context.RoleClaims
            .Where(claim => claim.RoleId == roleId && claim.ClaimType == PermissionCatalog.ClaimType)
            .Select(claim => claim.ClaimValue)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var held = new HashSet<string>(existing.Where(value => value != null)!, StringComparer.Ordinal);

        var added = false;
        foreach (var code in codes)
        {
            if (held.Contains(code))
                continue;

            context.RoleClaims.Add(new IdentityRoleClaim<Guid>
            {
                RoleId = roleId,
                ClaimType = PermissionCatalog.ClaimType,
                ClaimValue = code,
            });
            added = true;
        }

        if (added)
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task EnsurePolicyAsync(
        IdentityDbContextBase context,
        Guid roleId,
        string policyCode,
        CancellationToken cancellationToken)
    {
        var exists = await context.RoleClaims.AnyAsync(
            claim => claim.RoleId == roleId && claim.ClaimType == "Policy" && claim.ClaimValue == policyCode,
            cancellationToken).ConfigureAwait(false);
        if (exists)
            return;

        context.RoleClaims.Add(new IdentityRoleClaim<Guid>
        {
            RoleId = roleId,
            ClaimType = "Policy",
            ClaimValue = policyCode,
        });
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private IdentityDbContextBase GetDb() => store.DbContext;
}
