using Platform.Authentication.Realms;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Microsoft.AspNetCore.Http;

namespace Platform.MultiOrg.Middleware;

/// <summary>Áp working org/tenant lên accessor theo <see cref="IRequestScopeResolver"/> (một request).</summary>
/// <remarks>
/// Path nào chạy middleware lấy từ <c>Middlewares:MultiOrg</c> qua <c>UseCoreMiddleware</c>.
/// Request đã vào middleware thì luôn resolve scope. Bị từ chối thì ghi body có <c>code</c> + <c>error.message</c>.
/// </remarks>
public sealed class MultiOrgMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        IRequestScopeResolver scopeResolver,
        ICurrentOrgAccessor orgAccessor,
        ICurrentTenantAccessor tenantAccessor)
    {
        var resolution = await scopeResolver.ResolveAsync(context.RequestAborted).ConfigureAwait(false);
        if (resolution.IsForbidden)
        {
            var statusCode = resolution.StatusCode > 0 ? resolution.StatusCode : StatusCodes.Status403Forbidden;
            await ScopeErrorResponse
                .WriteAsync(context, statusCode, resolution.ErrorCode ?? ScopeErrorCode.OutOfScope)
                .ConfigureAwait(false);
            return;
        }

        if (!resolution.IsAllowed)
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        if (resolution.IsReadOnly)
            RequestReadOnly.Mark(context);

        using var orgScope = orgAccessor.BeginScope(resolution.OrgId!.Value);
        using var tenantScope = tenantAccessor.BeginScope(resolution.TenantId!.Value);
        await next(context).ConfigureAwait(false);
    }
}
