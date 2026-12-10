using Platform.Authentication.Identity.Domain;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Application.Contracts.Commands;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Platform.Modules.Account.Services;
using Platform.Modules.IdentityAdmin.Services;

namespace Platform.Modules.Account.Commands;

public sealed class PlatformLoginCommandHandler(
    PlatformIdentityManagers platformIdentity,
    AccountAccessTokenIssuer tokens,
    IPlatformIdentityStore platformStore,
    IHttpContextAccessor httpContextAccessor,
    IOptions<SessionOptions> sessionOptions) : IAsyncCommandHandler<PlatformLoginCommand, LoginResponse>
{
    public async Task<LoginResponse> HandleAsync(PlatformLoginCommand command, CancellationToken cancellationToken)
    {
        var missingInput = string.IsNullOrWhiteSpace(command.Username)
            || string.IsNullOrWhiteSpace(command.Password);
        if (missingInput)
            throw new BusinessException(AccountErrorCode.LoginInputRequired);

        var user = await platformIdentity.Users.FindByNameAsync(command.Username.Trim()).ConfigureAwait(false);
        if (user == null)
            throw new BusinessException(AccountErrorCode.InvalidCredentials);

        if (await platformIdentity.Users.IsLockedOutAsync(user).ConfigureAwait(false))
            throw new BusinessException(AccountErrorCode.AccountLocked);

        var passwordValid = await platformIdentity.Users.CheckPasswordAsync(user, command.Password).ConfigureAwait(false);
        if (!passwordValid)
        {
            await platformIdentity.Users.AccessFailedAsync(user).ConfigureAwait(false);
            if (await platformIdentity.Users.IsLockedOutAsync(user).ConfigureAwait(false))
                throw new BusinessException(AccountErrorCode.AccountLocked);

            throw new BusinessException(AccountErrorCode.InvalidCredentials);
        }

        await platformIdentity.Users.ResetAccessFailedCountAsync(user).ConfigureAwait(false);

        var isPlatformAccount = user.TenantId is null && user.OrgId is null;
        if (!isPlatformAccount)
            throw new BusinessException(AccountErrorCode.NotPlatformAccount);

        // BR-012/013/015: tạo phiên đăng nhập, Id phiên dùng làm jti.
        var sessionId = await UserSessions.CreateAsync(
            platformStore.DbContext,
            user.Id,
            AccountRealms.Platform,
            tenantId: null,
            orgId: null,
            tokens.GetAccessTokenLifetime(),
            DeviceInfoHelper.Extract(httpContextAccessor.HttpContext),
            sessionOptions.Value.MaxConcurrentSessions,
            cancellationToken).ConfigureAwait(false);

        // F03: phát refresh token cho Platform (BR-011 — cả hai realm đều có refresh token).
        var refreshToken = await PlatformRefreshTokens.IssueAsync(
            platformStore.DbContext, user.Id, cancellationToken).ConfigureAwait(false);

        return new LoginResponse
        {
            AccessToken = tokens.Issue(user, AccountRealms.Platform, includeTenantClaim: false, sessionId: sessionId),
            RefreshToken = refreshToken,
            UserId = user.Id,
        };
    }
}
