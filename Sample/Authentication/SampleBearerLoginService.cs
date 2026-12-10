using Microsoft.Extensions.Options;
using Platform.Authentication;
using Platform.Authentication.Basic;
using Platform.Authentication.Jwt;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Account;
using Sample.ErrorCodes;

namespace Sample.Authentication;

/// <summary>
/// <c>Authentication:Schemes:Bearer:Profiles:*:Source=Storage</c> — verify <see cref="Entities.BasicAuthUser"/> rồi phát JWT.
/// </summary>
public sealed class SampleBearerLoginService(
    IBasicCredentialProvider credentialProvider,
    DevBearerTokenIssuer tokenIssuer,
    IOptionsMonitor<AuthenticationJwtOption> jwtOptions)
{
    /// <summary>
    /// Profile Bearer không phải <c>Source=Storage</c> ⇒ <c>NotFoundException</c> <see cref="SampleErrorCode.BearerLoginDisabled"/>;
    /// sai / thiếu thông tin đăng nhập ⇒ <c>UnauthorizedException</c> <see cref="AccountErrorCode.InvalidCredentials"/>.
    /// </summary>
    public async Task<DevBearerTokenResult> LoginAsync(BearerLoginRequest request, CancellationToken cancellationToken = default)
    {
        if (jwtOptions.Get(PlatformAuthenticationSchemes.Bearer).Source != AuthenticationCredentialSource.Storage)
            throw new NotFoundException(SampleErrorCode.BearerLoginDisabled);

        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
            throw new UnauthorizedException(AccountErrorCode.InvalidCredentials);

        var validation = await credentialProvider.AuthenticateAsync(
            PlatformAuthenticationSchemes.Basic,
            request.Username.Trim(),
            request.Password,
            cancellationToken);

        return validation is null
            ? throw new UnauthorizedException(AccountErrorCode.InvalidCredentials)
            : tokenIssuer.IssueFromValidation(validation, request.ExpiresInMinutes);
    }
}

public sealed record BearerLoginRequest(
    string Username,
    string Password,
    int ExpiresInMinutes = 0);
