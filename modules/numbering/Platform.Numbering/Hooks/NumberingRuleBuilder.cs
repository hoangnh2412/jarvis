using Platform.Numbering.Enums;

namespace Platform.Numbering.Hooks;

/// <summary>Builder declarative — Guard thành SQL WHERE, WriteState thành SQL SET JSON.</summary>
public sealed class NumberingRuleBuilder
{
    private readonly List<GuardRule> _guards = [];
    private readonly List<WriteStateRule> _writeStates = [];

    public NumberingRuleBuilder Guard(string stateField, CompareOp op, string contextField)
    {
        _guards.Add(new GuardRule(stateField, op, contextField));
        return this;
    }

    public NumberingRuleBuilder WriteState(string stateField, string contextField)
    {
        _writeStates.Add(new WriteStateRule(stateField, contextField));
        return this;
    }

    public IReadOnlyList<GuardRule> Guards => _guards;
    public IReadOnlyList<WriteStateRule> WriteStates => _writeStates;
}

public sealed record GuardRule(string StateField, CompareOp Op, string ContextField);
public sealed record WriteStateRule(string StateField, string ContextField);
