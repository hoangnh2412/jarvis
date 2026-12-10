using System.Text.Json;
using Platform.Numbering.Enums;
using Platform.Numbering.Hooks;

namespace Platform.Numbering.Services;

/// <summary>Đọc policy rules → validate guard + compute state JSON.</summary>
internal static class NumberingPolicyEvaluator
{
    /// <summary>Validate guard conditions.</summary>
    /// <returns>null nếu pass, error message nếu fail.</returns>
    public static string? ValidateGuards(
        IReadOnlyList<GuardRule> guards,
        string currentStateJson,
        Dictionary<string, string>? context)
    {
        if (guards.Count == 0) return null;

        var state = ParseState(currentStateJson);

        foreach (var guard in guards)
        {
            var stateVal = state.TryGetValue(guard.StateField, out var sv) ? sv : null;
            var ctxVal = context?.TryGetValue(guard.ContextField, out var cv) == true ? cv : null;

            if (ctxVal is null)
                return $"Guard: thiếu giá trị context \"{guard.ContextField}\"";

            // First time (no state yet) → pass
            if (string.IsNullOrEmpty(stateVal)) continue;

            var pass = guard.Op switch
            {
                CompareOp.LessThan => string.Compare(stateVal, ctxVal, StringComparison.Ordinal) < 0,
                CompareOp.LessThanOrEqual => string.Compare(stateVal, ctxVal, StringComparison.Ordinal) <= 0,
                CompareOp.Equal => string.Equals(stateVal, ctxVal, StringComparison.Ordinal),
                CompareOp.NotEqual => !string.Equals(stateVal, ctxVal, StringComparison.Ordinal),
                _ => true
            };

            if (!pass)
                return $"Guard \"{guard.ContextField}\": giá trị \"{ctxVal}\" không thoả điều kiện (state \"{guard.StateField}\" = \"{stateVal}\")";
        }

        return null;
    }

    /// <summary>Apply write state rules → merge vào state JSON hiện tại.</summary>
    public static string ApplyWriteStates(
        IReadOnlyList<WriteStateRule> writeStates,
        string currentStateJson,
        Dictionary<string, string>? context)
    {
        if (writeStates.Count == 0) return currentStateJson;

        var state = ParseState(currentStateJson);

        foreach (var ws in writeStates)
        {
            if (context?.TryGetValue(ws.ContextField, out var val) == true)
                state[ws.StateField] = val;
        }

        return JsonSerializer.Serialize(state);
    }

    /// <summary>Build initial state JSON cho INSERT (new sequence row).</summary>
    public static string BuildInitialState(
        IReadOnlyList<WriteStateRule> writeStates,
        Dictionary<string, string>? context)
    {
        if (writeStates.Count == 0) return "{}";

        var state = new Dictionary<string, string>();
        foreach (var ws in writeStates)
        {
            if (context?.TryGetValue(ws.ContextField, out var val) == true)
                state[ws.StateField] = val;
        }

        return state.Count > 0 ? JsonSerializer.Serialize(state) : "{}";
    }

    private static Dictionary<string, string> ParseState(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json == "{}")
            return new Dictionary<string, string>();

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                ?? new Dictionary<string, string>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>();
        }
    }
}
