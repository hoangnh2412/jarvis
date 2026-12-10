namespace Platform.Modules.Account.Commands;

using Platform.Authentication;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Application.Contracts.Commands;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Account.Services;

public sealed class LogoutCommandHandler : IAsyncCommandHandler<LogoutCommand>
{
    /// <summary>Thời gian đánh dấu thu hồi trong cache — biên an toàn, không cần khớp đúng hạn token còn lại.</summary>
    private static readonly TimeSpan RevocationCacheTtl = TimeSpan.FromHours(24);

    private readonly ICurrentUser<CurrentUserInfo> _currentUser;
    private readonly IAppIdentityStore _appIdentity;
    private readonly IPlatformIdentityStore _platformIdentity;
    private readonly IRevokedSessionCache _revokedSessionCache;

    public LogoutCommandHandler(
        ICurrentUser<CurrentUserInfo> currentUser,
        IAppIdentityStore appIdentity,
        IPlatformIdentityStore platformIdentity,
        IRevokedSessionCache revokedSessionCache)
    {
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _appIdentity = appIdentity ?? throw new ArgumentNullException(nameof(appIdentity));
        _platformIdentity = platformIdentity ?? throw new ArgumentNullException(nameof(platformIdentity));
        _revokedSessionCache = revokedSessionCache ?? throw new ArgumentNullException(nameof(revokedSessionCache));
    }

    public async Task HandleAsync(LogoutCommand command, CancellationToken cancellationToken)
    {
        var actor = await _currentUser.GetAsync(cancellationToken);
        if (actor?.UserId == null)
            throw new BusinessException(AccountErrorCode.SessionInvalid);

        // BR-012: thu hồi phiên hiện tại (jti = TokenId trên CurrentUserInfo).
        if (actor.TokenId is Guid sessionId)
        {
            // Phiên App nằm trên TenantDB, phiên Platform trên MasterDB.
            // Thử cả hai store: phiên chỉ tồn tại ở một nơi.
            var revoked = await UserSessions.RevokeAsync(_appIdentity.DbContext, sessionId, cancellationToken)
                .ConfigureAwait(false);
            if (!revoked)
            {
                revoked = await UserSessions.RevokeAsync(_platformIdentity.DbContext, sessionId, cancellationToken)
                    .ConfigureAwait(false);
            }

            // Đánh dấu ngay trong cache để request kế tiếp (trước khi SaveChanges của store khác kịp đồng bộ,
            // hoặc instance khác chưa đọc lại DB) cũng chặn được token này.
            if (revoked)
            {
                await _revokedSessionCache.MarkRevokedAsync(sessionId, RevocationCacheTtl, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }
}
