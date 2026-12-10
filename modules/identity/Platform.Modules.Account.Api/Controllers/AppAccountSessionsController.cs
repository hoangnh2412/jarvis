using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Account.Abstractions;
using Platform.Modules.Account.Services;
using Platform.Authentication.Realms;
using Platform.DDD.Application.Contracts.Commands;
using Platform.Modules.Account.Commands;

namespace Platform.Modules.Account.Api.Controllers;

/// <summary>
/// Quản lý phiên đăng nhập tầng App (BR-013: user xem và huỷ phiên).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/app/account/sessions")]
[Authorize]
public sealed class AppAccountSessionsController(
    ICurrentUser<CurrentUserInfo> currentUser,
    IAppIdentityStore identityStore,
    IAsyncCommandDispatcher commands,
    IRevokedSessionCache revokedSessionCache) : AppApiControllerBase
{
    /// <summary>Thời gian đánh dấu thu hồi trong cache — biên an toàn, không cần khớp đúng hạn token còn lại.</summary>
    private static readonly TimeSpan RevocationCacheTtl = TimeSpan.FromHours(24);

    /// <summary>Liệt kê phiên hoạt động của tôi.</summary>
    [HttpGet]
    public async Task<IActionResult> ListMySessions(CancellationToken cancellationToken)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        if (actor?.UserId is not Guid userId)
            throw new BusinessException(AccountErrorCode.SessionInvalid);

        var sessions = await UserSessions.ListActiveAsync(identityStore.DbContext, userId, cancellationToken)
            .ConfigureAwait(false);

        var currentSessionId = actor.TokenId;
        var dtos = sessions.Select(s => new SessionDto
        {
            Id = s.Id,
            Realm = s.Realm,
            DeviceInfo = s.DeviceInfo,
            CreatedAtUtc = s.CreatedAtUtc,
            ExpiresAtUtc = s.ExpiresAtUtc,
            IsCurrent = s.Id == currentSessionId,
        }).ToList();

        return Ok(dtos);
    }

    /// <summary>Thu hồi một phiên của tôi.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> RevokeSession(Guid id, CancellationToken cancellationToken)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        if (actor?.UserId is not Guid userId)
            throw new BusinessException(AccountErrorCode.SessionInvalid);

        // Kiểm phiên thuộc user hiện tại.
        var sessions = await UserSessions.ListActiveAsync(identityStore.DbContext, userId, cancellationToken)
            .ConfigureAwait(false);
        if (!sessions.Any(s => s.Id == id))
            throw new BusinessException(AccountErrorCode.SessionNotFound);

        await UserSessions.RevokeAsync(identityStore.DbContext, id, cancellationToken)
            .ConfigureAwait(false);
        await revokedSessionCache.MarkRevokedAsync(id, RevocationCacheTtl, cancellationToken)
            .ConfigureAwait(false);

        return Ok();
    }

    /// <summary>Thu hồi mọi phiên của tôi trừ phiên hiện tại.</summary>
    [HttpDelete]
    public async Task<IActionResult> RevokeAllExceptCurrent(CancellationToken cancellationToken)
    {
        var actor = await currentUser.GetAsync(cancellationToken);
        if (actor?.UserId is not Guid userId)
            throw new BusinessException(AccountErrorCode.SessionInvalid);

        var sessionsBeforeRevoke = await UserSessions.ListActiveAsync(identityStore.DbContext, userId, cancellationToken)
            .ConfigureAwait(false);

        var count = await UserSessions.RevokeAllExceptAsync(
            identityStore.DbContext, userId, actor.TokenId, cancellationToken)
            .ConfigureAwait(false);

        foreach (var session in sessionsBeforeRevoke)
        {
            if (session.Id == actor.TokenId)
                continue;
            await revokedSessionCache.MarkRevokedAsync(session.Id, RevocationCacheTtl, cancellationToken)
                .ConfigureAwait(false);
        }

        return Ok(new { revokedCount = count });
    }

    /// <summary>BR-014: admin buoc dang xuat tat ca phien cua user khac.</summary>
    [HttpDelete("~/api/v{version:apiVersion}/app/users/{userId:guid}/sessions")]
    public async Task<IActionResult> ForceLogoutUser(Guid userId, CancellationToken cancellationToken)
    {
        await commands.DispatchAsync(new ForceLogoutCommand { UserId = userId }, cancellationToken)
            .ConfigureAwait(false);
        return Ok();
    }
}
