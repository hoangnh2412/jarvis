using System.Text.RegularExpressions;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Numbering.Services;

/// <summary>Thay placeholder trong format string → chuỗi kết quả.</summary>
internal static partial class NumberingFormatService
{
    [GeneratedRegex(@"\{SEQ(?::(\d+))?\}")]
    private static partial Regex SeqRegex();

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex PlaceholderRegex();

    private static readonly HashSet<string> BuiltInKeys = ["SEQ", "YYYY", "YY", "MM", "DD", "QQ"];

    /// <summary>Format chuỗi kết quả từ template format, counter, và context.</summary>
    public static string Format(string format, long counter, Dictionary<string, string>? context, DateTime periodDate)
    {
        // 1. Replace {SEQ:N} → padded counter
        var result = SeqRegex().Replace(format, match =>
        {
            var pad = match.Groups[1].Success ? int.Parse(match.Groups[1].Value) : 1;
            return counter.ToString().PadLeft(pad, '0');
        });

        // 2. Replace built-in date placeholders
        var builtIn = new Dictionary<string, string>
        {
            ["YYYY"] = periodDate.Year.ToString("D4"),
            ["YY"] = (periodDate.Year % 100).ToString("D2"),
            ["MM"] = periodDate.Month.ToString("D2"),
            ["DD"] = periodDate.Day.ToString("D2"),
            ["QQ"] = ((periodDate.Month - 1) / 3 + 1).ToString("D2"),
        };

        foreach (var (key, value) in builtIn)
        {
            result = result.Replace($"{{{key}}}", value, StringComparison.Ordinal);
        }

        // 3. Replace context placeholders
        if (context is not null)
        {
            foreach (var (key, value) in context)
            {
                result = result.Replace($"{{{key}}}", value, StringComparison.Ordinal);
            }
        }

        // 4. Check for remaining unknown placeholders
        var remaining = PlaceholderRegex().Match(result);
        if (remaining.Success)
        {
            var name = remaining.Groups[1].Value;
            if (!BuiltInKeys.Contains(name))
            {
                throw new BusinessException(
                    NumberingErrorCode.PlaceholderMissing.Code,
                    $"Thiếu giá trị cho placeholder {{{name}}}");
            }
        }

        return result;
    }

    /// <summary>Kiểm tra format có chứa placeholder không có giá trị không (trước khi increment).</summary>
    public static void ValidatePlaceholders(string format, Dictionary<string, string>? context)
    {
        foreach (Match match in PlaceholderRegex().Matches(format))
        {
            var name = match.Groups[1].Value;
            if (BuiltInKeys.Contains(name)) continue;
            if (name.StartsWith("SEQ", StringComparison.Ordinal)) continue; // {SEQ:N}
            if (context is not null && context.ContainsKey(name)) continue;
            throw new BusinessException(
                NumberingErrorCode.PlaceholderMissing.Code,
                $"Thiếu giá trị cho placeholder {{{name}}}");
        }
    }
}
