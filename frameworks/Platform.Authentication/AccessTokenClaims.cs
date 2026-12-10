using System.Security.Claims;

namespace Platform.Authentication;

/// <summary>Claim phạm vi trên access token App (ngoài <c>realm</c> — xem <see cref="AccessTokenRealm"/>).</summary>
public static class AccessTokenClaims
{
    /// <summary>Org của phiên App — lấy từ hồ sơ tài khoản lúc đăng nhập.</summary>
    public const string OrgId = "org_id";

    /// <summary>Chế độ truy cập; <see cref="ReadOnlyMode"/> khi tenant/org đang khoá ghi.</summary>
    public const string AccessMode = "access_mode";

    public const string ReadOnlyMode = "readonly";

    public static bool IsReadOnly(ClaimsPrincipal? principal) =>
        string.Equals(principal?.FindFirstValue(AccessMode), ReadOnlyMode, StringComparison.OrdinalIgnoreCase);

    public static Guid? GetOrgId(ClaimsPrincipal? principal) =>
        Guid.TryParse(principal?.FindFirstValue(OrgId), out var id) && id != Guid.Empty ? id : null;
}
