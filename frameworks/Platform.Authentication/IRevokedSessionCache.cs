namespace Platform.Authentication;

/// <summary>
/// Kiểm tra / đánh dấu phiên (jti trong JWT) đã bị thu hồi — chặn request dùng token còn hạn nhưng
/// phiên đã logout / force-logout (BR-012). Abstraction đặt ở tầng Authentication để <see cref="CurrentUser{TUser}"/>
/// dùng được mà không phụ thuộc ngược vào module Account hay Authorization (ADR C10/C12).
/// Implementation thực tế (dùng Platform.Caching) đăng ký ở module Account.
/// </summary>
public interface IRevokedSessionCache
{
    /// <summary>Phiên <paramref name="sessionId"/> (jti) có đang bị đánh dấu thu hồi không.</summary>
    Task<bool> IsRevokedAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Đánh dấu phiên bị thu hồi trong <paramref name="ttl"/> — đủ dài để vượt qua thời hạn token còn lại.</summary>
    Task MarkRevokedAsync(Guid sessionId, TimeSpan ttl, CancellationToken cancellationToken = default);
}
