using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Modules.IdentityAdmin.Abstractions;

namespace Platform.Modules.IdentityAdmin.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[AllowAnonymous]
[Route("api/v{version:apiVersion}/system/install")]
public sealed class SystemInstallController(ISystemInstallService install) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Install([FromBody] InstallBody body, CancellationToken cancellationToken)
    {
        var userId = await install.InstallAsync(
            new IdentityInstallRequest(
                body.User?.UserName ?? string.Empty,
                body.User?.Password ?? string.Empty,
                body.User?.DisplayName),
            cancellationToken).ConfigureAwait(false);
        return Created("/api/v1/platform/account/login", new { userId });
    }

    public sealed record InstallBody(TenantBody? Tenant, UserBody? User);

    public sealed record TenantBody(string Code, string Name);

    public sealed record UserBody(string UserName, string Password, string? DisplayName);
}
