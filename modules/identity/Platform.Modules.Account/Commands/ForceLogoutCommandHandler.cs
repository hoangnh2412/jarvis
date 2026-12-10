using Microsoft.EntityFrameworkCore;
using Platform.Authentication;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Application.Contracts.Commands;
using Platform.Modules.Account.Services;

namespace Platform.Modules.Account.Commands;

public sealed class ForceLogoutCommandHandler(
    IAppIdentityStore appIdentity,
    IPlatformIdentityStore platformIdentity,
    IRevokedSessionCache revokedSessionCache) : IAsyncCommandHandler<ForceLogoutCommand>
{
    /// <summary>Thời gian đánh dấu thu hồi trong cache — biên an toàn, không cần khớp đúng hạn token còn lại.</summary>
    private static readonly TimeSpan RevocationCacheTtl = TimeSpan.FromHours(24);

    public async Task HandleAsync(ForceLogoutCommand command, CancellationToken cancellationToken)
    {
        // Thu hồi mọi phiên trên cả hai store.
        await RevokeAndCacheAsync(appIdentity.DbContext, command.UserId, cancellationToken).ConfigureAwait(false);
        await RevokeAndCacheAsync(platformIdentity.DbContext, command.UserId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Thu hồi DB trước, rồi đánh dấu từng session Id đang hoạt động vào cache (BR-012, BR-014).</summary>
    private async Task RevokeAndCacheAsync(DbContext db, Guid userId, CancellationToken cancellationToken)
    {
        var activeSessions = await UserSessions.ListActiveAsync(db, userId, cancellationToken).ConfigureAwait(false);
        if (activeSessions.Count == 0)
            return;

        await UserSessions.RevokeAllExceptAsync(db, userId, exceptSessionId: null, cancellationToken)
            .ConfigureAwait(false);

        foreach (var session in activeSessions)
        {
            await revokedSessionCache.MarkRevokedAsync(session.Id, RevocationCacheTtl, cancellationToken)
                .ConfigureAwait(false);
        }
    }
}
