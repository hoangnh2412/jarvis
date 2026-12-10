namespace Platform.Authorization.EntityFramework.Persistence;

/// <summary>
/// Phiên đăng nhập của user. Id = jti trong JWT, dùng để theo dõi và thu hồi phiên.
/// BR-012: thu hồi phiên buộc đăng nhập lại. BR-013: user xem và huỷ phiên.
/// BR-014: admin buộc đăng xuất. BR-015: giới hạn phiên đồng thời.
/// </summary>
public sealed class UserSession
{
    /// <summary>Trùng với claim <c>jti</c> trong access token.</summary>
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    /// <summary>Tenant scope; null cho phiên Platform (root).</summary>
    public Guid? TenantId { get; set; }

    /// <summary>Org scope; null cho phiên Platform hoặc tenant-wide.</summary>
    public Guid? OrgId { get; set; }

    /// <summary><c>platform</c> hoặc <c>app</c>.</summary>
    public string Realm { get; set; } = string.Empty;

    /// <summary>User-Agent + IP khi tạo phiên (thông tin thiết bị).</summary>
    public string? DeviceInfo { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public bool IsRevoked { get; set; }
}
