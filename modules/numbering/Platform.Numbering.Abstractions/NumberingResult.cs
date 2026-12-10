namespace Platform.Numbering.Abstractions;

/// <summary>Kết quả cấp số — trả bởi <see cref="INumberingService.NextAsync"/>.</summary>
public sealed record NumberingResult(
    long Counter,
    string FormattedValue,
    string PeriodKey,
    string Partition);
