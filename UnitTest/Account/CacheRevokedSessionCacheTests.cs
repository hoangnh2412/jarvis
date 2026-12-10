using Platform.Caching;
using Platform.Modules.Account.Services;

namespace UnitTest.Account;

/// <summary>BR-012: CacheRevokedSessionCache dùng Platform.Caching để đánh dấu / kiểm tra jti bị thu hồi.</summary>
public sealed class CacheRevokedSessionCacheTests
{
    private static ICacheService CreateCache()
    {
        var options = new PlatformCacheOptions
        {
            Items =
            {
                [CacheRevokedSessionCache.CacheItemName] = new CacheEntryOption
                {
                    Key = "iam:revoked-session:{sessionId}",
                },
            },
        };

        var service = new CacheService(options);
        service.SetMemCache(new UnitTest.Caching.FakeMemoryCache());
        service.SetDistributedCacheRegistry(new DistributedCacheRegistry());
        return service;
    }

    [Fact(DisplayName = "Chưa đánh dấu → IsRevokedAsync trả false")]
    public async Task Not_marked_is_not_revoked()
    {
        var sut = new CacheRevokedSessionCache(CreateCache());
        Assert.False(await sut.IsRevokedAsync(Guid.NewGuid()));
    }

    [Fact(DisplayName = "MarkRevokedAsync rồi IsRevokedAsync → true")]
    public async Task Marked_session_is_revoked()
    {
        var sut = new CacheRevokedSessionCache(CreateCache());
        var sessionId = Guid.NewGuid();

        await sut.MarkRevokedAsync(sessionId, TimeSpan.FromMinutes(5));

        Assert.True(await sut.IsRevokedAsync(sessionId));
    }

    [Fact(DisplayName = "Đánh dấu session khác → session gốc vẫn không bị ảnh hưởng")]
    public async Task Marking_one_session_does_not_affect_another()
    {
        var sut = new CacheRevokedSessionCache(CreateCache());
        var sessionA = Guid.NewGuid();
        var sessionB = Guid.NewGuid();

        await sut.MarkRevokedAsync(sessionA, TimeSpan.FromMinutes(5));

        Assert.True(await sut.IsRevokedAsync(sessionA));
        Assert.False(await sut.IsRevokedAsync(sessionB));
    }

    [Fact(DisplayName = "Chưa đăng ký cache item (PlatformCacheOptions.Items rỗng) → không ném lỗi, coi như chưa thu hồi")]
    public async Task Unregistered_cache_item_is_safe_no_throw()
    {
        var service = new CacheService(new PlatformCacheOptions());
        service.SetMemCache(new UnitTest.Caching.FakeMemoryCache());
        service.SetDistributedCacheRegistry(new DistributedCacheRegistry());

        var sut = new CacheRevokedSessionCache(service);
        var sessionId = Guid.NewGuid();

        await sut.MarkRevokedAsync(sessionId, TimeSpan.FromMinutes(5));
        Assert.False(await sut.IsRevokedAsync(sessionId));
    }
}
