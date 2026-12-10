using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication.Realms;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Numbering.Api.Models;
using Platform.Numbering.Enums;
using Platform.Numbering.Persistence;

namespace Platform.Numbering.Api.Controllers;

/// <summary>Template CRUD — 5 endpoint.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/numbering/templates")]
[Authorize(Policy = RealmPolicies.App)]
public sealed class NumberingTemplateController(INumberingStore store) : ControllerBase
{
    /// <summary>POST — Tạo mẫu số.</summary>
    [HttpPost]
    public async Task<ActionResult<TemplateResponse>> Create(
        [FromBody] CreateTemplateRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Key))
            throw new BadRequestException(NumberingErrorCode.TemplateNotFound.Code, "Key là bắt buộc");
        if (string.IsNullOrWhiteSpace(request.Format))
            throw new BadRequestException(NumberingErrorCode.FormatMissingSEQ.Code, "Format là bắt buộc");
        if (!request.Format.Contains("{SEQ", StringComparison.OrdinalIgnoreCase))
            throw new BusinessException(NumberingErrorCode.FormatMissingSEQ.Code);

        var key = request.Key.Trim().ToUpperInvariant();

        // Check duplicate — EF query filter scopes to ambient tenant+org
        var existing = await store.GetTemplateByKeyAsync(Guid.Empty, Guid.Empty, key, ct).ConfigureAwait(false);
        if (existing is not null)
            throw new ConflictException(NumberingErrorCode.TemplateDuplicate.Code);

        var cycle = ParseResetCycle(request.ResetCycle);
        if (request.Step <= 0)
            throw new BusinessException(NumberingErrorCode.StepInvalid.Code);

        var entity = new NumberingTemplateEntity
        {
            Id = Guid.NewGuid(),
            Key = key,
            Format = request.Format.Trim(),
            ResetCycle = cycle,
            Step = request.Step,
            HistoryEnabled = request.HistoryEnabled,
            Description = request.Description?.Trim() ?? string.Empty,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };

        await store.AddTemplateAsync(entity, ct).ConfigureAwait(false);
        await store.SaveChangesAsync(ct).ConfigureAwait(false);

        return Ok(ToResponse(entity));
    }

    /// <summary>GET — Danh sách mẫu số (phân trang, tìm kiếm).</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int size = 10,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken ct = default)
    {
        var (items, totalCount) = await store
            .ListTemplatesAsync(Guid.Empty, Guid.Empty, search, isActive, page, size, ct)
            .ConfigureAwait(false);

        return Ok(new
        {
            items = items.Select(ToResponse).ToList(),
            totalCount,
            page,
            size,
        });
    }

    /// <summary>GET/{id} — Chi tiết mẫu số + chuỗi.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TemplateDetailResponse>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await store.GetTemplateByIdAsync(id, ct).ConfigureAwait(false)
            ?? throw new NotFoundException(NumberingErrorCode.TemplateNotFound.Code);

        var sequences = await store.ListSequencesAsync(id, ct).ConfigureAwait(false);

        return Ok(new TemplateDetailResponse(
            entity.Id, entity.Key, entity.Format, entity.ResetCycle.ToString().ToLowerInvariant(),
            entity.Step, entity.HistoryEnabled, entity.Description,
            entity.IsActive, entity.CreatedAt,
            sequences.Select(s => new SequenceResponse(
                s.Id, s.PeriodKey, s.PartitionKey, s.Counter, s.State, s.LastGeneratedAt
            )).ToList()));
    }

    /// <summary>PUT/{id} — Sửa mẫu số (không cho sửa Key).</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TemplateResponse>> Update(
        Guid id, [FromBody] UpdateTemplateRequest request, CancellationToken ct)
    {
        var entity = await store.GetTemplateByIdAsync(id, ct).ConfigureAwait(false)
            ?? throw new NotFoundException(NumberingErrorCode.TemplateNotFound.Code);

        if (request.Format is not null)
        {
            if (!request.Format.Contains("{SEQ", StringComparison.OrdinalIgnoreCase))
                throw new BusinessException(NumberingErrorCode.FormatMissingSEQ.Code);
            entity.Format = request.Format.Trim();
        }

        if (request.ResetCycle is not null)
            entity.ResetCycle = ParseResetCycle(request.ResetCycle);

        if (request.Step is not null)
        {
            if (request.Step.Value <= 0) throw new BusinessException(NumberingErrorCode.StepInvalid.Code);
            entity.Step = request.Step.Value;
        }

        if (request.HistoryEnabled is not null)
            entity.HistoryEnabled = request.HistoryEnabled.Value;

        if (request.Description is not null)
            entity.Description = request.Description.Trim();

        await store.SaveChangesAsync(ct).ConfigureAwait(false);
        return Ok(ToResponse(entity));
    }

    /// <summary>PATCH/{id}/toggle — Vô hiệu hoá / kích hoạt.</summary>
    [HttpPatch("{id:guid}/toggle")]
    public async Task<ActionResult<TemplateResponse>> Toggle(Guid id, CancellationToken ct)
    {
        var entity = await store.GetTemplateByIdAsync(id, ct).ConfigureAwait(false)
            ?? throw new NotFoundException(NumberingErrorCode.TemplateNotFound.Code);

        entity.IsActive = !entity.IsActive;
        await store.SaveChangesAsync(ct).ConfigureAwait(false);

        return Ok(ToResponse(entity));
    }

    private static TemplateResponse ToResponse(NumberingTemplateEntity e) =>
        new(e.Id, e.Key, e.Format, e.ResetCycle.ToString().ToLowerInvariant(),
            e.Step, e.HistoryEnabled, e.Description, e.IsActive, e.CreatedAt);

    private static ResetCycle ParseResetCycle(string? value) =>
        value?.ToLowerInvariant() switch
        {
            "yearly" => Enums.ResetCycle.Yearly,
            "quarterly" => Enums.ResetCycle.Quarterly,
            "monthly" => Enums.ResetCycle.Monthly,
            _ => Enums.ResetCycle.None,
        };
}
