using Microsoft.AspNetCore.Http;
using Platform.Authentication;
using Platform.Modules.Setting.Services;

namespace Platform.Modules.Setting.API.Services;

/// <summary>
/// Phạm vi cấu hình dựa trên JWT: realm + org claim (SET-BR-001).
/// Platform realm → Platform; App realm + có OrgId → Org; App realm không OrgId → Tenant.
/// IsAdmin = true khi user có role Admin / TenantAdmin / OrgAdmin (SET-BR-007).
/// </summary>
public sealed class RealmSettingScope(IHttpContextAccessor httpContextAccessor) : ISettingScope
{
    private static readonly HashSet<string> AdminRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin", "TenantAdmin", "OrgAdmin",
    };

    public SettingScopeLevel Level
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (AccessTokenRealm.IsPlatform(user))
                return SettingScopeLevel.Platform;

            return AccessTokenClaims.GetOrgId(user) is not null
                ? SettingScopeLevel.Org
                : SettingScopeLevel.Tenant;
        }
    }

    public Guid? OrgId => AccessTokenClaims.GetOrgId(httpContextAccessor.HttpContext?.User);

    public bool IsAdmin
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return false;

            // Platform realm users are always admin for setting purposes.
            if (AccessTokenRealm.IsPlatform(user))
                return true;

            return user.Claims
                .Where(c => string.Equals(c.Type, System.Security.Claims.ClaimTypes.Role, StringComparison.OrdinalIgnoreCase)
                         || string.Equals(c.Type, "role", StringComparison.OrdinalIgnoreCase))
                .Any(c => AdminRoles.Contains(c.Value));
        }
    }
}
