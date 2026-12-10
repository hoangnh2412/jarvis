namespace Platform.Modules.IdentityAdmin.Queries;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Platform.Authentication;
using Platform.Authentication.Identity.Domain;
using Platform.DDD.Application.Contracts.Queries;
using Platform.DDD.Domain.Services;

public sealed class GetRolesQueryHandler : IAsyncQueryHandler<GetRolesQuery, IReadOnlyCollection<RoleSummaryDto>>
{
    private readonly RoleManager<Role> _roleManager;
    private readonly UserManager<User> _userManager;
    private readonly ICurrentUser<CurrentUserInfo> _currentUser;

    public GetRolesQueryHandler(
        RoleManager<Role> roleManager,
        UserManager<User> userManager,
        ICurrentUser<CurrentUserInfo> currentUser)
    {
        _roleManager = roleManager ?? throw new ArgumentNullException(nameof(roleManager));
        _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
    }

    public async Task<IReadOnlyCollection<RoleSummaryDto>> HandleAsync(GetRolesQuery query, CancellationToken cancellationToken = default)
    {
        var actor = await _currentUser.GetAsync(cancellationToken);
        if (actor?.UserId == null)
            throw new UnauthorizedAccessException("Current user not found");

        // F14: filter roles by actor scope (BR-032), same pattern as GetUsersQueryHandler.
        var actorUser = await _userManager.FindByIdAsync(actor.UserId.Value.ToString());

        IQueryable<Role> source = _roleManager.Roles;
        if (actorUser?.TenantId is { } tenantId)
            source = source.Where(r => r.TenantId == null || r.TenantId == tenantId);
        if (actorUser?.OrgId is { } orgId)
            source = source.Where(r => r.OrgId == null || r.OrgId == orgId);

        var roles = await source.ToListAsync(cancellationToken);
        var result = new List<RoleSummaryDto>(roles.Count);
        foreach (var role in roles)
        {
            var claims = await _roleManager.GetClaimsAsync(role);
            result.Add(new RoleSummaryDto
            {
                RoleId = role.Id,
                Name = role.Name ?? string.Empty,
                DisplayName = role.DisplayName,
                RoleLevel = role.RoleLevel,
                IsSystemRole = role.IsSystemRole,
                IsActive = IdentityAdminReader.IsActive(claims),
                Permissions = IdentityAdminReader.Permissions(claims),
                Policies = IdentityAdminReader.Policies(claims),
                TenantId = role.TenantId,
                OrgId = role.OrgId,
            });
        }

        return result;
    }
}
