using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Platform.Authorization.Abstractions;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.Modules.IdentityAdmin.Abstractions;
using Platform.Modules.IdentityAdmin.Services;
using Platform.Modules.IdentityAdmin.Authorization;
using Platform.Authentication.Realms;

namespace Platform.Modules.IdentityAdmin.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Policy = PlatformRolePermissions.View)]
[Route("api/v{version:apiVersion}/platform/authorization")]
public sealed class PlatformAuthorizationCatalogController(
    IPermissionProvider permissions,
    IPermissionCatalogProvider catalog,
    IdentityDbContextBase identityDb) : PlatformApiControllerBase
{
    [HttpGet("catalog")]
    public async Task<IActionResult> Catalog(CancellationToken cancellationToken)
    {
        var policyRows = await identityDb.Policies
            .AsNoTracking()
            .OrderBy(p => p.Code)
            .Select(p => new { p.Code, p.Name, p.IsSystemPolicy })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            permissions = catalog.GetPlatformRoleCatalogPermissions().Select(permission => new
            {
                permission.Code,
                permission.Module,
                permission.Group,
                permission.DisplayName,
            }),
            policies = policyRows,
        });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userId = PrincipalUserId.Require(User);

        var granted = await permissions.GetPermissionsAsync(userId, cancellationToken).ConfigureAwait(false);
        if (granted.Any(catalog.IsFullAccessPermission))
        {
            foreach (var descriptor in catalog.GetPlatformRoleCatalogPermissions())
                granted.Add(descriptor.Code);
        }

        return Ok(granted.OrderBy(code => code, StringComparer.Ordinal).ToArray());
    }
}
