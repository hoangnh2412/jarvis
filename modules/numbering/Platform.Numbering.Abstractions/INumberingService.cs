namespace Platform.Numbering.Abstractions;

/// <summary>DI interface cho module in-process — module nghiệp vụ inject để cấp số.</summary>
public interface INumberingService
{
    Task<NumberingResult> NextAsync(
        string templateKey,
        string? partition = null,
        Dictionary<string, string>? context = null,
        CancellationToken ct = default);

    Task SetCounterAsync(
        string templateKey,
        long value,
        string? periodKey = null,
        string? partition = null,
        bool force = false,
        CancellationToken ct = default);

    Task<long?> GetCurrentAsync(
        string templateKey,
        string? periodKey = null,
        string? partition = null,
        CancellationToken ct = default);

    Task<NumberingHistoryResult?> FindByContextAsync(
        string templateKey,
        string contextField,
        string contextValue,
        CancellationToken ct = default);

    Task SoftDeleteHistoryAsync(
        long historyId,
        CancellationToken ct = default);
}
