using Microsoft.EntityFrameworkCore;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.Modules.Account.Services;

namespace UnitTest.Account;

public sealed class UserSessionTests
{
    [Fact(DisplayName = "Login creates session")]
    public async Task CreateAsync_creates_session_and_returns_id()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var sessionId = await UserSessions.CreateAsync(db, userId, "app", Guid.NewGuid(), Guid.NewGuid(), TimeSpan.FromHours(1), "127.0.0.1 TestAgent", 0, CancellationToken.None);
        Assert.NotEqual(Guid.Empty, sessionId);
        var session = await db.Set<UserSession>().FirstOrDefaultAsync(s => s.Id == sessionId);
        Assert.NotNull(session);
        Assert.Equal(userId, session.UserId);
        Assert.Equal("app", session.Realm);
        Assert.False(session.IsRevoked);
    }

    [Fact(DisplayName = "Revoke marks session")]
    public async Task RevokeAsync_marks_session_as_revoked()
    {
        await using var db = CreateDb();
        var id = await UserSessions.CreateAsync(db, Guid.NewGuid(), "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);
        Assert.True(await UserSessions.RevokeAsync(db, id, CancellationToken.None));
        Assert.True((await db.Set<UserSession>().FirstAsync(s => s.Id == id)).IsRevoked);
    }

    [Fact(DisplayName = "Revoke unknown returns false")]
    public async Task RevokeAsync_returns_false_for_unknown()
    {
        await using var db = CreateDb();
        Assert.False(await UserSessions.RevokeAsync(db, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact(DisplayName = "ListActive excludes revoked")]
    public async Task ListActiveAsync_excludes_revoked()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var activeId = await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);
        var revokedId = await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);
        await UserSessions.RevokeAsync(db, revokedId, CancellationToken.None);
        var sessions = await UserSessions.ListActiveAsync(db, userId, CancellationToken.None);
        Assert.Single(sessions);
        Assert.Equal(activeId, sessions.First().Id);
    }

    [Fact(DisplayName = "RevokeAllExcept keeps excluded")]
    public async Task RevokeAllExceptAsync_keeps_excluded()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);
        var keep = await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);
        await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);
        Assert.Equal(2, await UserSessions.RevokeAllExceptAsync(db, userId, keep, CancellationToken.None));
        var active = await UserSessions.ListActiveAsync(db, userId, CancellationToken.None);
        Assert.Single(active);
        Assert.Equal(keep, active.First().Id);
    }

    [Fact(DisplayName = "BR-015: evicts oldest")]
    public async Task CreateAsync_evicts_oldest_when_exceeding_max()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var s1 = await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 2, CancellationToken.None);
        var s2 = await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 2, CancellationToken.None);
        var s3 = await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 2, CancellationToken.None);
        var active = await UserSessions.ListActiveAsync(db, userId, CancellationToken.None);
        Assert.Equal(2, active.Count);
        Assert.DoesNotContain(active, s => s.Id == s1);
    }

    [Fact(DisplayName = "Max=0 no limit")]
    public async Task CreateAsync_no_limit_when_max_zero()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        for (var i = 0; i < 5; i++) await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);
        Assert.Equal(5, (await UserSessions.ListActiveAsync(db, userId, CancellationToken.None)).Count);
    }

    [Fact(DisplayName = "Force logout revokes all")]
    public async Task RevokeAllExceptAsync_revokes_all_when_null()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);
        await UserSessions.CreateAsync(db, userId, "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);
        Assert.Equal(2, await UserSessions.RevokeAllExceptAsync(db, userId, null, CancellationToken.None));
        Assert.Empty(await UserSessions.ListActiveAsync(db, userId, CancellationToken.None));
    }

    /// <summary>Không được dùng refresh token để quay lại sau khi quản trị viên buộc đăng xuất.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RevokeAllForUserAsync_blocks_refresh_only_for_target(bool hasSession)
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        if (hasSession)
            await UserSessions.CreateAsync(db, target, "app", null, null, TimeSpan.FromHours(1), null, 0, CancellationToken.None);

        foreach (var id in new[] { target, target, Guid.NewGuid() })
            db.Set<UserRefreshToken>().Add(new UserRefreshToken
            {
                Id = Guid.NewGuid(), UserId = id, TokenHash = Guid.NewGuid().ToString(),
                CreatedAtUtc = DateTime.UtcNow, ExpiresAtUtc = DateTime.UtcNow.AddDays(1)
            });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var revoked = await UserSessions.RevokeAllForUserAsync(db, target, CancellationToken.None);
        db.ChangeTracker.Clear();
        Assert.Equal(hasSession ? 1 : 0, revoked.Count);
        Assert.Empty(await UserSessions.ListActiveAsync(db, target, CancellationToken.None));
        Assert.Equal(2, await db.Set<UserRefreshToken>().CountAsync(t => t.UserId == target && t.RevokedAtUtc != null));
        Assert.Single(await db.Set<UserRefreshToken>().Where(t => t.UserId != target && t.RevokedAtUtc == null).ToListAsync());
    }

    private static SessionTestDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<SessionTestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private sealed class SessionTestDbContext(DbContextOptions<SessionTestDbContext> options)
        : IdentityDbContextBase(options);
}