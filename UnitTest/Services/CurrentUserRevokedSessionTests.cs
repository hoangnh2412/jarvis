using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Platform.Authentication;
using Platform.DDD.Domain.Services;

namespace UnitTest.Services;

/// <summary>BR-012: CurrentUser từ chối phiên (jti) đã bị thu hồi dù token còn hạn.</summary>
public sealed class CurrentUserRevokedSessionTests
{
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SessionId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact(DisplayName = "jti bị thu hồi trong cache → GetAsync trả null")]
    public async Task Revoked_session_yields_null()
    {
        var http = CreateHttp(UserId, SessionId);
        var store = new FixedCurrentUserStore(new CurrentUserInfo { UserId = UserId, UserName = "alice" });
        var cache = new InMemoryRevokedSessionCache();
        await cache.MarkRevokedAsync(SessionId, TimeSpan.FromHours(1));

        var user = new CurrentUser<CurrentUserInfo>(
            new CurrentUserAccessor<CurrentUserInfo>(), http, store, cache);

        Assert.Null(await user.GetAsync());
    }

    [Fact(DisplayName = "jti chưa bị thu hồi → GetAsync vẫn trả user bình thường")]
    public async Task NonRevoked_session_resolves_normally()
    {
        var http = CreateHttp(UserId, SessionId);
        var store = new FixedCurrentUserStore(new CurrentUserInfo { UserId = UserId, UserName = "alice" });
        var cache = new InMemoryRevokedSessionCache();

        var user = new CurrentUser<CurrentUserInfo>(
            new CurrentUserAccessor<CurrentUserInfo>(), http, store, cache);

        var info = await user.GetAsync();
        Assert.NotNull(info);
        Assert.Equal(UserId, info!.UserId);
    }

    [Fact(DisplayName = "Không đăng ký IRevokedSessionCache → cho qua như trước (backward-compatible)")]
    public async Task Null_cache_is_backward_compatible()
    {
        var http = CreateHttp(UserId, SessionId);
        var store = new FixedCurrentUserStore(new CurrentUserInfo { UserId = UserId, UserName = "alice" });

        var user = new CurrentUser<CurrentUserInfo>(
            new CurrentUserAccessor<CurrentUserInfo>(), http, store, revokedSessionCache: null);

        var info = await user.GetAsync();
        Assert.NotNull(info);
    }

    [Fact(DisplayName = "Không có claim jti → không gọi cache, vẫn resolve user bình thường")]
    public async Task Missing_jti_claim_skips_cache_check()
    {
        var http = CreateHttp(UserId, sessionId: null);
        var store = new FixedCurrentUserStore(new CurrentUserInfo { UserId = UserId, UserName = "alice" });
        var cache = new InMemoryRevokedSessionCache();

        var user = new CurrentUser<CurrentUserInfo>(
            new CurrentUserAccessor<CurrentUserInfo>(), http, store, cache);

        var info = await user.GetAsync();
        Assert.NotNull(info);
    }

    private static HttpContextAccessor CreateHttp(Guid userId, Guid? sessionId)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        if (sessionId.HasValue)
            claims.Add(new Claim("jti", sessionId.Value.ToString()));

        return new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test")),
            },
        };
    }

    private sealed class FixedCurrentUserStore(CurrentUserInfo info) : ICurrentUserStore<CurrentUserInfo>
    {
        public Task<CurrentUserInfo?> FindAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<CurrentUserInfo?>(info);
    }

    /// <summary>Fake IRevokedSessionCache — HashSet trong bộ nhớ, đủ cho test đơn vị không cần Platform.Caching thật.</summary>
    private sealed class InMemoryRevokedSessionCache : IRevokedSessionCache
    {
        private readonly HashSet<Guid> _revoked = [];

        public Task<bool> IsRevokedAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_revoked.Contains(sessionId));

        public Task MarkRevokedAsync(Guid sessionId, TimeSpan ttl, CancellationToken cancellationToken = default)
        {
            _revoked.Add(sessionId);
            return Task.CompletedTask;
        }
    }
}
