using Microsoft.EntityFrameworkCore;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Domain.Shared.Extensions;

namespace Platform.Modules.Account.Services;

/// <summary>
/// Tạo / thu hồi / truy vấn phiên đăng nhập (UserSession).
/// BR-012 / BR-013 / BR-014 / BR-015.
/// </summary>
public static class UserSessions
{
    /// <summary>Tạo phiên mới, trả về session Id (dùng làm jti trong JWT).</summary>
    public static async Task<Guid> CreateAsync(
        DbContext db,
        Guid userId,
        string realm,
        Guid? tenantId,
        Guid? orgId,
        TimeSpan lifetime,
        string? deviceInfo,
        int maxConcurrentSessions,
        CancellationToken cancellationToken)
    {
        // BR-015: giới hạn phiên đồng thời — thu hồi phiên cũ nhất nếu vượt ngưỡng.
        if (maxConcurrentSessions > 0)
        {
            await EvictOldestSessionsAsync(db, userId, realm, maxConcurrentSessions, cancellationToken)
                .ConfigureAwait(false);
        }

        var session = new UserSession
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TenantId = tenantId,
            OrgId = orgId,
            Realm = realm,
            DeviceInfo = deviceInfo?.Length > 512 ? deviceInfo[..512] : deviceInfo,
            CreatedAtUtc = DateTimeExtension.UtcTimestamp(),
            ExpiresAtUtc = DateTimeExtension.UtcTimestamp().Add(lifetime),
            IsRevoked = false,
        };
        db.Set<UserSession>().Add(session);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return session.Id;
    }

    /// <summary>Thu hồi một phiên theo Id (BR-012, BR-013).</summary>
    public static async Task<bool> RevokeAsync(DbContext db, Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await db.Set<UserSession>()
            .FirstOrDefaultAsync(row => row.Id == sessionId && !row.IsRevoked, cancellationToken)
            .ConfigureAwait(false);
        if (session is null)
            return false;

        session.IsRevoked = true;
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>Thu hồi mọi phiên hoạt động của user, trừ phiên hiện tại (BR-013).</summary>
    public static async Task<int> RevokeAllExceptAsync(
        DbContext db,
        Guid userId,
        Guid? exceptSessionId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeExtension.UtcTimestamp();
        var sessions = await db.Set<UserSession>()
            .Where(row => row.UserId == userId && !row.IsRevoked && row.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var count = 0;
        foreach (var session in sessions)
        {
            if (exceptSessionId.HasValue && session.Id == exceptSessionId.Value)
                continue;
            session.IsRevoked = true;
            count++;
        }

        if (count > 0)
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return count;
    }

    /// <summary>Liệt kê phiên hoạt động của user (BR-013).</summary>
    public static async Task<IReadOnlyCollection<UserSession>> ListActiveAsync(
        DbContext db,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeExtension.UtcTimestamp();
        return await db.Set<UserSession>().AsTracking()
            .Where(row => row.UserId == userId && !row.IsRevoked && row.ExpiresAtUtc > now)
            .OrderByDescending(row => row.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>BR-014: buộc đăng xuất phải chặn cả quyền cấp phiên mới của tài khoản đích.</summary>
    public static async Task<IReadOnlyCollection<UserSession>> RevokeAllForUserAsync(
        DbContext db, Guid userId, CancellationToken cancellationToken)
    {
        // Refresh token còn hiệu lực sau khi phiên cuối hết hạn nên phải tra độc lập.
        var now = DateTimeExtension.UtcTimestamp();
        var tokens = await db.Set<UserRefreshToken>().AsTracking()
            .Where(row => row.UserId == userId && row.RevokedAtUtc == null && row.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var sessions = await ListActiveAsync(db, userId, cancellationToken).ConfigureAwait(false);

        foreach (var token in tokens)
            token.RevokedAtUtc = now;
        foreach (var session in sessions)
            session.IsRevoked = true;

        // Ghi cùng giao dịch trong từng kho để tránh chỉ thu hồi một loại token.
        if (tokens.Count != 0 || sessions.Count != 0)
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return sessions;
    }

    /// <summary>BR-015: thu hồi phiên cũ nhất khi số phiên >= maxConcurrentSessions.</summary>
    private static async Task EvictOldestSessionsAsync(
        DbContext db,
        Guid userId,
        string realm,
        int maxConcurrentSessions,
        CancellationToken cancellationToken)
    {
        var now = DateTimeExtension.UtcTimestamp();
        var activeSessions = await db.Set<UserSession>()
            .Where(row => row.UserId == userId && row.Realm == realm && !row.IsRevoked && row.ExpiresAtUtc > now)
            .OrderBy(row => row.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // Cần chỗ cho phiên mới nên >= (không phải >).
        var excess = activeSessions.Count - maxConcurrentSessions + 1;
        if (excess <= 0)
            return;

        for (var i = 0; i < excess && i < activeSessions.Count; i++)
            activeSessions[i].IsRevoked = true;

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
