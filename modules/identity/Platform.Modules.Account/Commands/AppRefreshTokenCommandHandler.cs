using Microsoft.EntityFrameworkCore;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Application.Contracts.Commands;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.DDD.Domain.Shared.Extensions;
using Platform.Modules.Account.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Platform.Modules.Account.Services;

namespace Platform.Modules.Account.Commands;

public sealed class AppRefreshTokenCommandHandler(
    IAppIdentityStore tenantIdentity,
    AccountAccessTokenIssuer tokens,
    ICatalogLockReader locks,
    IHttpContextAccessor httpContextAccessor,
    IOptions<SessionOptions> sessionOptions) : IAsyncCommandHandler<AppRefreshTokenCommand, AppLoginResult>
{
    public async Task<AppLoginResult> HandleAsync(AppRefreshTokenCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            throw new BusinessException(AccountErrorCode.RefreshTokenInvalid);

        var db = tenantIdentity.DbContext;
        var hash = AppRefreshTokens.Hash(command.RefreshToken.Trim());
        var row = await db.Set<UserRefreshToken>()
            .FirstOrDefaultAsync(item => item.TokenHash == hash, cancellationToken)
            .ConfigureAwait(false);
        if (row is null || row.RevokedAtUtc is not null || row.ExpiresAtUtc <= DateTime.UtcNow)
            throw new BusinessException(AccountErrorCode.RefreshTokenInvalid);

        var user = await db.Users
            .FirstOrDefaultAsync(item => item.Id == row.UserId, cancellationToken)
            .ConfigureAwait(false);
        if (user is null || user.TenantId is not Guid tenantId || user.OrgId is not Guid orgId)
            throw new BusinessException(AccountErrorCode.RefreshTokenInvalid);

        // Chặn cấp phiên mới trong khoảng thời gian tài khoản đã khóa nhưng chưa thu hồi hết token.
        if (user.LockoutEnd is DateTimeOffset lockedUntil && lockedUntil > DateTimeOffset.UtcNow)
            throw new BusinessException(AccountErrorCode.AccountLocked);

        // Khoá có hiệu lực ở lần làm mới phiên kế tiếp (ADR 2026-11-19 D4).
        var readOnly = await AppSessionLock
            .RequireUsableAsync(locks, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);

        row.RevokedAtUtc = DateTimeExtension.UtcTimestamp();

        // BR-012/013/015: làm mới cũng tạo phiên mới (jti mới) — phiên cũ hết hạn tự nhiên theo ExpiresAtUtc gốc.
        var sessionId = await UserSessions.CreateAsync(
            db,
            user.Id,
            AccountRealms.App,
            tenantId,
            orgId,
            tokens.GetAccessTokenLifetime(),
            DeviceInfoHelper.Extract(httpContextAccessor.HttpContext),
            sessionOptions.Value.MaxConcurrentSessions,
            cancellationToken).ConfigureAwait(false);

        var nextRefreshToken = await AppRefreshTokens.IssueAsync(db, user.Id, cancellationToken).ConfigureAwait(false);
        return new AppLoginResult(
            tokens.Issue(user, AccountRealms.App, includeTenantClaim: true, readOnly: readOnly, sessionId: sessionId),
            nextRefreshToken,
            user.Id,
            tenantId,
            orgId);
    }
}
