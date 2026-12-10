using Platform.Numbering.Enums;

namespace Platform.Numbering.Services;

/// <summary>Tính PeriodKey dựa trên ResetCycle và timezone.</summary>
internal static class NumberingPeriodService
{
    /// <summary>Tính period key cho thời điểm hiện tại.</summary>
    /// <param name="cycle">Chu kỳ reset</param>
    /// <param name="timeZoneId">IANA timezone ID (vd. "Asia/Ho_Chi_Minh"). Null = UTC.</param>
    /// <returns>"" (none), "2026" (yearly), "2026-Q4" (quarterly), "2026-12" (monthly)</returns>
    public static string ComputePeriodKey(ResetCycle cycle, string? timeZoneId = null)
    {
        if (cycle == ResetCycle.None) return string.Empty;

        var now = GetLocalNow(timeZoneId);
        return cycle switch
        {
            ResetCycle.Yearly => now.Year.ToString("D4"),
            ResetCycle.Quarterly => $"{now.Year:D4}-Q{(now.Month - 1) / 3 + 1}",
            ResetCycle.Monthly => $"{now.Year:D4}-{now.Month:D2}",
            _ => string.Empty
        };
    }

    /// <summary>Lấy ngày hiện tại theo timezone (cho format placeholder).</summary>
    public static DateTime GetLocalNow(string? timeZoneId = null)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return DateTime.UtcNow;

        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
        }
        catch (TimeZoneNotFoundException)
        {
            return DateTime.UtcNow;
        }
    }
}
