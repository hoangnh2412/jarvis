using Platform.Authentication;
using Platform.Caching;

namespace Platform.Modules.Account.Services;

/// <summary>
/// <see cref="IRevokedSessionCache"/> dùng <c>Platform.Caching</c> — chặn request có jti đã thu hồi
/// mà token chưa hết hạn (BR-012). Hiện chỉ dùng tầng memory (mỗi instance); môi trường nhiều instance
/// cần thêm distributed (Redis) bằng cách cấu hình <c>Cache:DefaultDistributedType</c> /
/// <c>Cache:DefaultDistributedGroup</c> và gọi thêm <c>.DistributedExpires(ttl)</c> khi set — để sau khi có
/// yêu cầu triển khai nhiều instance (doc-debt).
/// </summary>
public sealed class CacheRevokedSessionCache(ICacheService cache) : IRevokedSessionCache
{
    /// <summary>Tên mục cache đăng ký trong <see cref="PlatformCacheOptions.Items"/> — xem <c>AccountDependencyInjection</c>.</summary>
    internal const string CacheItemName = "IamRevokedSession";

    public async Task<bool> IsRevokedAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var result = await cache.TryGetAsync<bool>(Key(sessionId), cancellationToken).ConfigureAwait(false);
        return result is { HasValue: true, Value: true };
    }

    public Task MarkRevokedAsync(Guid sessionId, TimeSpan ttl, CancellationToken cancellationToken = default) =>
        cache.SetAsync(Key(sessionId).MemExpires(ttl), true, cancellationToken);

    private static CacheParam Key(Guid sessionId) =>
        CacheParam.Create(CacheItemName).WithParam("sessionId", sessionId.ToString());
}
