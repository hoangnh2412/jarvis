namespace Platform.Numbering.Abstractions;

/// <summary>Kết quả tra cứu lịch sử.</summary>
public sealed record NumberingHistoryResult(
    long Id,
    long Counter,
    string FormattedValue,
    string PeriodKey,
    string PartitionKey,
    DateTime GeneratedAt,
    Dictionary<string, string> ContextJson,
    bool IsDeleted,
    DateTime? DeletedAt);
