using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication.Realms;
using Platform.Numbering.Abstractions;
using Platform.Numbering.Api.Models;

namespace Platform.Numbering.Api.Controllers;

/// <summary>Core — Next + Counter (3 endpoint).</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/numbering")]
[Authorize(Policy = RealmPolicies.App)]
public sealed class NumberingController(INumberingService numbering) : ControllerBase
{
    /// <summary>POST /next — Cấp số mới.</summary>
    [HttpPost("next")]
    public async Task<ActionResult<NumberingResult>> Next(
        [FromBody] NextRequest request, CancellationToken ct)
    {
        var result = await numbering.NextAsync(
            request.TemplateKey,
            request.Partition,
            request.Context,
            ct).ConfigureAwait(false);

        return Ok(result);
    }

    /// <summary>PUT /counter — Đặt lại counter.</summary>
    [HttpPut("counter")]
    public async Task<IActionResult> SetCounter(
        [FromBody] SetCounterRequest request, CancellationToken ct)
    {
        await numbering.SetCounterAsync(
            request.TemplateKey,
            request.Value,
            request.PeriodKey,
            request.Partition,
            request.Force,
            ct).ConfigureAwait(false);

        return Ok();
    }

    /// <summary>GET /counter — Counter hiện tại.</summary>
    [HttpGet("counter")]
    public async Task<ActionResult<CounterResponse>> GetCurrent(
        [FromQuery] string templateKey,
        [FromQuery] string? periodKey = null,
        [FromQuery] string? partition = null,
        CancellationToken ct = default)
    {
        var current = await numbering.GetCurrentAsync(templateKey, periodKey, partition, ct)
            .ConfigureAwait(false);

        return Ok(new CounterResponse(current ?? 0, periodKey ?? "", partition ?? "", null));
    }
}
