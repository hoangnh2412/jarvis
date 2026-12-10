using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Authentication.Realms;

/// <summary>
/// Giữ hành vi challenge / forbid mặc định, rồi ghi body lỗi có mã:
/// sai vùng → <see cref="ScopeErrorCode.RealmMismatch"/>; policy khác → <c>99403</c>; chưa đăng nhập → <c>99401</c>.
/// </summary>
public sealed class RealmAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        await _default.HandleAsync(next, context, policy, authorizeResult).ConfigureAwait(false);
        if (authorizeResult.Succeeded)
            return;

        // Scheme cookie có thể redirect — chỉ ghi body khi response vẫn là 401 / 403.
        if (authorizeResult.Challenged)
        {
            if (context.Response.StatusCode != StatusCodes.Status401Unauthorized)
                return;

            await ScopeErrorResponse.WriteAsync(context, StatusCodes.Status401Unauthorized, BaseErrorCode.Unauthorized)
                .ConfigureAwait(false);
            return;
        }

        if (context.Response.StatusCode != StatusCodes.Status403Forbidden)
            return;

        var realmFailed =authorizeResult.AuthorizationFailure?.FailedRequirements.OfType<RealmRequirement>().Any() == true;
        var code = realmFailed ? ScopeErrorCode.RealmMismatch : BaseErrorCode.Forbidden;
        await ScopeErrorResponse.WriteAsync(context, StatusCodes.Status403Forbidden, code).ConfigureAwait(false);
    }
}
