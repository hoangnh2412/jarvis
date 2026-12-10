using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Numbering.Abstractions;
using Platform.Numbering.Hooks;
using Platform.Numbering.Persistence;

namespace Platform.Numbering.Services;

/// <summary>Core engine — resolve template → guard → atomic increment → format → history.</summary>
internal sealed class NumberingEngine(
    INumberingStore store,
    IServiceProvider serviceProvider,
    ILogger<NumberingEngine> logger) : INumberingService
{
    public async Task<NumberingResult> NextAsync(
        string templateKey,
        string? partition = null,
        Dictionary<string, string>? context = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(templateKey);

        // 1. Resolve template (tenantId/orgId from ambient EF query filter)
        var template = await store.GetTemplateByKeyAsync(Guid.Empty, Guid.Empty, templateKey, ct)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(NumberingErrorCode.TemplateNotFound.Code);

        if (!template.IsActive)
            throw new BusinessException(NumberingErrorCode.TemplateInactive.Code);

        // 2. Validate format placeholders
        NumberingFormatService.ValidatePlaceholders(template.Format, context);

        // 3. Compute period key (TODO: timezone from SET module)
        var periodKey = NumberingPeriodService.ComputePeriodKey(template.ResetCycle);
        var periodDate = NumberingPeriodService.GetLocalNow();
        var partitionKey = partition?.Trim() ?? string.Empty;

        // 4. Resolve policy (if registered)
        var policy = ResolvePolicy(templateKey);
        var guards = policy?.Guards ?? [];
        var writeStates = policy?.WriteStates ?? [];

        // 5. Guard validation (read current state → check)
        if (guards.Count > 0)
        {
            var currentSeq = await store.GetSequenceAsync(template.Id, periodKey, partitionKey, ct)
                .ConfigureAwait(false);
            var guardError = NumberingPolicyEvaluator.ValidateGuards(
                guards, currentSeq?.State ?? "{}", context);
            if (guardError is not null)
                throw new BusinessException(NumberingErrorCode.GuardFailed.Code, guardError);
        }

        // 6. Compute new state JSON (if write states declared)
        string? newStateJson = null;
        if (writeStates.Count > 0)
        {
            var currentSeq = await store.GetSequenceAsync(template.Id, periodKey, partitionKey, ct)
                .ConfigureAwait(false);
            newStateJson = NumberingPolicyEvaluator.ApplyWriteStates(
                writeStates, currentSeq?.State ?? "{}", context);
        }

        // 7. Atomic increment (INSERT ON CONFLICT — PostgreSQL)
        var counter = await store.IncrementAndGetAsync(
            template.Id, template.TenantId, template.OrgId,
            periodKey, partitionKey, template.Step,
            newStateJson, ct).ConfigureAwait(false);

        // 8. Format result
        var formatted = NumberingFormatService.Format(template.Format, counter, context, periodDate);

        // 9. Write history (if enabled)
        if (template.HistoryEnabled)
        {
            await store.AddHistoryAsync(new NumberingHistoryEntity
            {
                TemplateId = template.Id,
                TenantId = template.TenantId,
                OrgId = template.OrgId,
                PeriodKey = periodKey,
                PartitionKey = partitionKey,
                Counter = counter,
                FormattedValue = formatted,
                GeneratedAt = DateTime.UtcNow,
                ContextJson = context is not null ? JsonSerializer.Serialize(context) : "{}",
                IsDeleted = false,
                DeletedAt = null
            }, ct).ConfigureAwait(false);
        }

        logger.LogDebug("NUM Next: {Key} partition={Partition} period={Period} → {Counter} {Formatted}",
            templateKey, partitionKey, periodKey, counter, formatted);

        return new NumberingResult(counter, formatted, periodKey, partitionKey);
    }

    public async Task SetCounterAsync(
        string templateKey, long value,
        string? periodKey = null, string? partition = null,
        bool force = false, CancellationToken ct = default)
    {
        var template = await store.GetTemplateByKeyAsync(Guid.Empty, Guid.Empty, templateKey, ct)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(NumberingErrorCode.TemplateNotFound.Code);

        var pKey = periodKey ?? NumberingPeriodService.ComputePeriodKey(template.ResetCycle);
        var pPart = partition?.Trim() ?? string.Empty;

        var seq = await store.GetSequenceAsync(template.Id, pKey, pPart, ct).ConfigureAwait(false)
            ?? throw new NotFoundException(NumberingErrorCode.SequenceNotFound.Code);

        if (value < seq.Counter && !force)
            throw new BusinessException(NumberingErrorCode.CounterTooLow.Code,
                $"Giá trị {value} nhỏ hơn counter hiện tại {seq.Counter}. Dùng force=true để xác nhận.");

        await store.SetCounterAsync(seq.Id, value, ct).ConfigureAwait(false);
    }

    public async Task<long?> GetCurrentAsync(
        string templateKey, string? periodKey = null, string? partition = null,
        CancellationToken ct = default)
    {
        var template = await store.GetTemplateByKeyAsync(Guid.Empty, Guid.Empty, templateKey, ct)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(NumberingErrorCode.TemplateNotFound.Code);

        var pKey = periodKey ?? NumberingPeriodService.ComputePeriodKey(template.ResetCycle);
        var pPart = partition?.Trim() ?? string.Empty;

        var seq = await store.GetSequenceAsync(template.Id, pKey, pPart, ct).ConfigureAwait(false);
        return seq?.Counter;
    }

    public async Task<NumberingHistoryResult?> FindByContextAsync(
        string templateKey, string contextField, string contextValue,
        CancellationToken ct = default)
    {
        var template = await store.GetTemplateByKeyAsync(Guid.Empty, Guid.Empty, templateKey, ct)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(NumberingErrorCode.TemplateNotFound.Code);

        var rows = await store.FindByContextAsync(template.Id, contextField, contextValue, ct)
            .ConfigureAwait(false);

        var row = rows.FirstOrDefault();
        if (row is null) return null;

        return new NumberingHistoryResult(
            row.Id, row.Counter, row.FormattedValue, row.PeriodKey, row.PartitionKey,
            row.GeneratedAt,
            JsonSerializer.Deserialize<Dictionary<string, string>>(row.ContextJson) ?? [],
            row.IsDeleted, row.DeletedAt);
    }

    public async Task SoftDeleteHistoryAsync(long historyId, CancellationToken ct = default)
    {
        var row = await store.GetHistoryByIdAsync(historyId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException(NumberingErrorCode.HistoryNotFound.Code);

        if (row.IsDeleted)
            throw new BusinessException(NumberingErrorCode.HistoryAlreadyDeleted.Code);

        row.IsDeleted = true;
        row.DeletedAt = DateTime.UtcNow;
        await store.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private NumberingRuleBuilder? ResolvePolicy(string templateKey)
    {
        var policy = serviceProvider.GetKeyedService<INumberingPolicy>(templateKey);
        if (policy is null) return null;

        var builder = new NumberingRuleBuilder();
        policy.Configure(builder);
        return builder;
    }
}
