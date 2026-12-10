namespace Platform.Modules.IdentityAdmin.Commands;

using Microsoft.AspNetCore.Identity;
using Platform.Authentication.Identity.Domain;
using Platform.Authentication;
using Platform.DDD.Application.Contracts.Commands;
using Platform.DDD.Domain.Services;
using Platform.Authorization.Abstractions;

/// <summary>
/// F13: soft-delete user (BR-027). Lock account permanently instead of deleting the row.
/// Sets LockoutEnabled = true, LockoutEnd = MaxValue, new SecurityStamp to invalidate sessions.
/// </summary>
public sealed class DeleteUserCommandHandler : IAsyncCommandHandler<DeleteUserCommand>
{
    private readonly UserManager<User> _userManager;
    private readonly ICurrentUser<CurrentUserInfo> _currentUser;
    private readonly IRoleGovernanceValidator _roleGovernanceValidator;

    public DeleteUserCommandHandler(
        UserManager<User> userManager,
        ICurrentUser<CurrentUserInfo> currentUser,
        IRoleGovernanceValidator roleGovernanceValidator)
    {
        _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _roleGovernanceValidator = roleGovernanceValidator ?? throw new ArgumentNullException(nameof(roleGovernanceValidator));
    }

    public async Task HandleAsync(DeleteUserCommand command, CancellationToken cancellationToken)
    {
        var actor = await _currentUser.GetAsync(cancellationToken);
        if (actor?.UserId == null)
            throw new UnauthorizedAccessException("Current user not found");

        if (actor.UserId.Value == command.UserId)
            throw new InvalidOperationException("Cannot delete your own account");

        var user = await _userManager.FindByIdAsync(command.UserId.ToString());
        if (user == null)
            throw new InvalidOperationException($"User {command.UserId} not found");

        if (!await _roleGovernanceValidator.CanManageUserAsync(actor.UserId.Value, user.Id, cancellationToken))
            throw new UnauthorizedAccessException("You cannot manage a user whose role level is greater than or equal to your own");

        if (!await _roleGovernanceValidator.IsWithinActorScopeAsync(actor.UserId.Value, user.TenantId, user.OrgId, cancellationToken))
            throw new UnauthorizedAccessException("You cannot manage a user outside your tenant or organization");

        // F13 / BR-027: soft-delete via permanent lockout, not row deletion.
        var lockResult = await _userManager.SetLockoutEnabledAsync(user, true);
        if (!lockResult.Succeeded)
            throw new InvalidOperationException($"Failed to enable lockout: {string.Join("; ", lockResult.Errors.Select(e => e.Description))}");

        var lockEndResult = await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        if (!lockEndResult.Succeeded)
            throw new InvalidOperationException($"Failed to lock user: {string.Join("; ", lockEndResult.Errors.Select(e => e.Description))}");

        // Rotate SecurityStamp to invalidate all existing tokens/sessions.
        var stampResult = await _userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
            throw new InvalidOperationException($"Failed to update security stamp: {string.Join("; ", stampResult.Errors.Select(e => e.Description))}");
    }
}
