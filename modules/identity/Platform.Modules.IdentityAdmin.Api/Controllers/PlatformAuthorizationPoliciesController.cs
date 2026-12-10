using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Modules.IdentityAdmin.Abstractions;
using Platform.Modules.IdentityAdmin.Authorization;
using Platform.Authentication.Realms;

namespace Platform.Modules.IdentityAdmin.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Policy = PlatformPolicyScopePermissions.View)]
[Route("api/v{version:apiVersion}/platform/authorization/policies")]
public sealed class PlatformAuthorizationPoliciesController(IAuthorizationPolicyAdminService policies) : PlatformApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var result = await policies.ListPoliciesAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("operands")]
    public IActionResult Operands() => Ok(policies.ListOperands());

    [HttpGet("operators")]
    public IActionResult Operators() => Ok(policies.ListOperators());

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await policies.GetPolicyAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = PlatformPolicyScopePermissions.Create)]
    public async Task<IActionResult> Create([FromBody] AuthorizationPolicyWriteDto input, CancellationToken cancellationToken)
    {
        var created = await policies.CreatePolicyAsync(input, cancellationToken);
        return Ok(created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PlatformPolicyScopePermissions.Update)]
    public async Task<IActionResult> Update(Guid id, [FromBody] AuthorizationPolicyWriteDto input, CancellationToken cancellationToken)
    {
        var updated = await policies.UpdatePolicyAsync(id, input, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PlatformPolicyScopePermissions.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await policies.DeletePolicyAsync(id, cancellationToken);
        return Ok();
    }
}