using System.Security.Claims;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Modules.IdentityAdmin.Services;

public static class PrincipalUserId
{
    /// <summary>Id user từ claim <c>NameIdentifier</c>; thiếu hoặc không phải Guid ⇒ <c>UnauthorizedException</c> 99401.</summary>
    public static Guid Require(ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var userId)
            ? userId
            : throw new UnauthorizedException(BaseErrorCode.Unauthorized);
    }
}
