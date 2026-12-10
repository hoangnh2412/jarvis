namespace Platform.Modules.IdentityAdmin.Commands;

using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Platform.Authentication;
using Platform.Authentication.Identity;
using Platform.Authentication.Identity.Domain;
using Platform.Authorization.Abstractions;
using Platform.DDD.Application.Contracts.Commands;
using Platform.DDD.Domain.Services;

public sealed class CreateRoleCommandHandler : IAsyncCommandHandler<CreateRoleCommand, CreateRoleResponse>
{
    private readonly RoleManager<Role> _roleManager;
    private readonly UserManager<User> _userManager;
    private readonly ICurrentUser<CurrentUserInfo> _currentUser;
    private readonly IRoleGovernanceValidator _roleGovernanceValidator;

    public CreateRoleCommandHandler(
        RoleManager<Role> roleManager,
        UserManager<User> userManager,
        ICurrentUser<CurrentUserInfo> currentUser,
        IRoleGovernanceValidator roleGovernanceValidator)
    {
        _roleManager = roleManager ?? throw new ArgumentNullException(nameof(roleManager));
        _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _roleGovernanceValidator = roleGovernanceValidator ?? throw new ArgumentNullException(nameof(roleGovernanceValidator));
    }

    public async Task<CreateRoleResponse> HandleAsync(CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var actor = await _currentUser.GetAsync(cancellationToken);
        if (actor?.UserId == null)
            throw new UnauthorizedAccessException("Current user not found");

        if (!await _roleGovernanceValidator.CanCreateRoleWithLevelAsync(actor.UserId.Value, command.RoleLevel, cancellationToken))
            throw new UnauthorizedAccessException("You cannot create a role with level greater than or equal to your own");

        // F14: resolve TenantId/OrgId from actor scope (BR-032).
        Guid? tenantId = command.TenantId;
        Guid? orgId = command.OrgId;
        if (tenantId is null && orgId is null)
        {
            var actorUser = await _userManager.FindByIdAsync(actor.UserId.Value.ToString());
            if (actorUser != null)
            {
                tenantId = actorUser.TenantId;
                orgId = actorUser.OrgId;
            }
        }

        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = command.Name,
            DisplayName = command.DisplayName,
            RoleLevel = command.RoleLevel,
            IsSystemRole = false,
            TenantId = tenantId,
            OrgId = orgId,
        };

        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Failed to create role: {string.Join("; ", result.Errors.Select(e => e.Description))}");

        if (!command.IsActive)
        {
            var claimResult = await _roleManager.AddClaimAsync(role, new Claim(IdentityClaimTypes.RoleActive, "false"));
            if (!claimResult.Succeeded)
                throw new InvalidOperationException($"Failed to create role: {string.Join("; ", claimResult.Errors.Select(e => e.Description))}");
        }

        return new CreateRoleResponse
        {
            RoleId = role.Id,
            Name = role.Name ?? command.Name
        };
    }
}
