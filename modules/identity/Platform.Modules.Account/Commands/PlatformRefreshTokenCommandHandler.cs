using Microsoft.EntityFrameworkCore;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Application.Contracts.Commands;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.DDD.Domain.Shared.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Platform.Modules.Account.Services;

namespace Platform.Modules.Account.Commands;

/// <summary>
/// Làm mới phiên Platform: xác thực refresh token cũ, thu hồi, phát token mới (BR-011).
/// Tương đương <see cref="AppRefreshTokenCommandHandler"/> cho realm App.
/// </summary>
public sealed class PlatformRefreshTokenCommandHandler(
    IPlatformIdentityStore platformStore,
    AccountAccessTokenIssuer tokens,
    IHttpContextAccessor httpContextAccessor,
    IOptions<SessionOptions> sessionOptions) : IAsyncCommandHandler<PlatformRefreshTokenCommand, LoginResponse>
{
    public async Task<LoginResponse> HandleAsync(PlatformRefreshTokenCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            throw new BusinessException(AccountErrorCode.RefreshTokenInvalid);

        var db = platformStore.DbContext;
        var hash = PlatformRefreshTokens.Hash(command.RefreshToken.Trim());
        var row = await db.Set<UserRefreshToken>()
            .FirstOrDefaultAsync(item => item.TokenHash == hash, cancellationToken)
            .ConfigureAwait(false);
        if (row is null || row.RevokedAtUtc is not null || row.ExpiresAtUtc <= DateTime.UtcNow)
            throw new BusinessException(AccountErrorCode.RefreshTokenInvalid);

        var user = await db.Users
            .FirstOrDefaultAsync(item => item.Id == row.UserId, cancellationToken)
            .ConfigureAwait(false);
        if (user is null)
            throw new BusinessException(AccountErrorCode.RefreshTokenInvalid);

        // Platform user phải không có tenant/org (root account).
        if (user.TenantId is not null || user.OrgId is not null)
            throw new BusinessException(AccountErrorCode.NotPlatformAccount);

        row.RevokedAtUtc = DateTimeExtension.UtcTimestamp();

        // BR-012/013/015: làm mới cũng tạo phiên mới (jti mới) — phiên cũ hết hạn tự nhiên theo ExpiresAtUtc gốc.
        var sessionId = await UserSessions.CreateAsync(
            db,
            user.Id,
            AccountRealms.Platform,
            tenantId: null,
            orgId: null,
            tokens.GetAccessTokenLifetime(),
            DeviceInfoHelper.Extract(httpContextAccessor.HttpContext),
            sessionOptions.Value.MaxConcurrentSessions,
            cancellationToken).ConfigureAwait(false);

        var nextRefreshToken = await PlatformRefreshTokens.IssueAsync(db, user.Id, cancellationToken).ConfigureAwait(false);

        return new LoginResponse
        {
            AccessToken = tokens.Issue(user, AccountRealms.Platform, includeTenantClaim: false, sessionId: sessionId),
            RefreshToken = nextRefreshToken,
            UserId = user.Id,
        };
    }
}
