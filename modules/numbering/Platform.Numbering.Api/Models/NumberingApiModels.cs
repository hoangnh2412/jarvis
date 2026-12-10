using Platform.Numbering.Enums;

namespace Platform.Numbering.Api.Models;

// ─── Template ─────────────────────────────────────────

public sealed record CreateTemplateRequest
{
    public required string Key { get; init; }
    public required string Format { get; init; }
    public string ResetCycle { get; init; } = "none";
    public int Step { get; init; } = 1;
    public bool HistoryEnabled { get; init; }
    public string? Description { get; init; }
}

public sealed record UpdateTemplateRequest
{
    public string? Format { get; init; }
    public string? ResetCycle { get; init; }
    public int? Step { get; init; }
    public bool? HistoryEnabled { get; init; }
    public string? Description { get; init; }
}

public sealed record TemplateResponse(
    Guid Id, string Key, string Format, string ResetCycle,
    int Step, bool HistoryEnabled, string Description,
    bool IsActive, DateTime CreatedAt);

public sealed record SequenceResponse(
    Guid Id, string PeriodKey, string PartitionKey,
    long Counter, string State, DateTime? LastGeneratedAt);

public sealed record TemplateDetailResponse(
    Guid Id, string Key, string Format, string ResetCycle,
    int Step, bool HistoryEnabled, string Description,
    bool IsActive, DateTime CreatedAt,
    IReadOnlyList<SequenceResponse> Sequences);

// ─── Core ─────────────────────────────────────────────

public sealed record NextRequest
{
    public required string TemplateKey { get; init; }
    public string? Partition { get; init; }
    public Dictionary<string, string>? Context { get; init; }
}

public sealed record SetCounterRequest
{
    public required string TemplateKey { get; init; }
    public string? PeriodKey { get; init; }
    public string? Partition { get; init; }
    public required long Value { get; init; }
    public bool Force { get; init; }
}

public sealed record CounterResponse(long Counter, string PeriodKey, string Partition, DateTime? LastGeneratedAt);

// ─── History ──────────────────────────────────────────

public sealed record HistoryResponse(
    long Id, long Counter, string FormattedValue,
    string PeriodKey, string PartitionKey,
    DateTime GeneratedAt, Dictionary<string, string> ContextJson,
    bool IsDeleted, DateTime? DeletedAt);
