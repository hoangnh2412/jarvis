using System.Text.Json;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication.Realms;
using Platform.Numbering.Abstractions;
using Platform.Numbering.Api.Models;
using Platform.Numbering.Persistence;

namespace Platform.Numbering.Api.Controllers;

/// <summary>History — List + Search + SoftDelete (3 endpoint).</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/numbering/history")]
[Authorize(Policy = RealmPolicies.App)]
public sealed class NumberingHistoryController(INumberingStore store, INumberingService numbering) : ControllerBase
{
    /// <summary>GET — Danh sách lịch sử (phân trang, lọc).</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid templateId,
        [FromQuery] int page = 1,
        [FromQuery] int size = 10,
        [FromQuery] string? status = "active",
        [FromQuery] string? from = null,
        [FromQuery] string? to = null,
        CancellationToken ct = default)
    {
        var (items, totalCount) = await store
            .ListHistoryAsync(templateId, status, from, to, page, size, ct)
            .ConfigureAwait(false);

        return Ok(new
        {
            items = items.Select(ToResponse).ToList(),
            totalCount,
            page,
            size,
        });
    }

    /// <summary>GET /search — Tra cứu theo context field.</summary>
    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<HistoryResponse>>> Search(
        [FromQuery] Guid templateId,
        [FromQuery] string contextField,
        [FromQuery] string contextValue,
        CancellationToken ct = default)
    {
        var rows = await store.FindByContextAsync(templateId, contextField, contextValue, ct)
            .ConfigureAwait(false);

        return Ok(rows.Select(ToResponse).ToList());
    }

    /// <summary>POST /{id}/delete — Xoá mềm.</summary>
    [HttpPost("{id:long}/delete")]
    public async Task<IActionResult> SoftDelete(long id, CancellationToken ct)
    {
        await numbering.SoftDeleteHistoryAsync(id, ct).ConfigureAwait(false);
        return Ok();
    }

    private static HistoryResponse ToResponse(NumberingHistoryEntity e) =>
        new(e.Id, e.Counter, e.FormattedValue, e.PeriodKey, e.PartitionKey,
            e.GeneratedAt,
            TryParseContext(e.ContextJson),
            e.IsDeleted, e.DeletedAt);

    private static Dictionary<string, string> TryParseContext(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
