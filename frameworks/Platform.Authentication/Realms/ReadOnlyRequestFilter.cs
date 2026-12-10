using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Authentication.Realms;

/// <summary>
/// Chặn phương thức ghi khi request chỉ đọc (ADR 2026-11-19 realm-scope-lock D4): phiên mang <c>access_mode=readonly</c>
/// hoặc đích đổi sang đang khoá ghi (<see cref="RequestReadOnly"/>). Khác GET/HEAD/OPTIONS ⇒ 403
/// <see cref="ScopeErrorCode.ReadOnly"/>, trừ action có <see cref="AllowWhenReadOnlyAttribute"/> và endpoint công khai
/// (<c>[AllowAnonymous]</c> — đăng nhập lại khi trình duyệt còn giữ token chỉ đọc).
/// Chỉ phủ MVC — không phủ SignalR (<c>/hubs/</c>), SSE (<c>/sse/</c>), Elsa (<c>/elsa/</c>).
/// </summary>
public sealed class ReadOnlyRequestFilter : IAsyncActionFilter
{
    /// <summary>Chạy trước <c>ModelStateInvalidFilter</c> (-2000) để request chỉ đọc nhận 403, không phải 400.</summary>
    public const int Order = -3000;

    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var readOnly = RequestReadOnly.IsReadOnly(context.HttpContext);
        var isWrite = !IsReadMethod(context.HttpContext.Request.Method);
        var allowed = AllowsReadOnly(context.ActionDescriptor)
            || context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();
        if (!readOnly || !isWrite || allowed)
            return next();

        context.Result = new ObjectResult(ScopeErrorResponse.Create(ScopeErrorCode.ReadOnly))
        {
            StatusCode = StatusCodes.Status403Forbidden,
        };
        return Task.CompletedTask;
    }

    private static bool IsReadMethod(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

    private static bool AllowsReadOnly(ActionDescriptor action) =>
        action is ControllerActionDescriptor controllerAction
        && controllerAction.MethodInfo.IsDefined(typeof(AllowWhenReadOnlyAttribute), inherit: true);
}
