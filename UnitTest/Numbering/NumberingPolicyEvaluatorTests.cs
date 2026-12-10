using Platform.Numbering.Enums;
using Platform.Numbering.Hooks;
using Platform.Numbering.Services;

namespace UnitTest.Numbering;

public class NumberingPolicyEvaluatorTests
{
    // ─── ValidateGuards ──────────────────────────────────────

    [Fact]
    public void NoGuards_ReturnsNull()
    {
        var result = NumberingPolicyEvaluator.ValidateGuards(
            [], "{}", new Dictionary<string, string>());
        Assert.Null(result);
    }

    [Fact]
    public void Guard_LessThan_Pass()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date")
        };
        var state = """{"lastDate":"2026-12-03"}""";
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };

        var result = NumberingPolicyEvaluator.ValidateGuards(guards, state, ctx);
        Assert.Null(result); // pass
    }

    [Fact]
    public void Guard_LessThan_Fail()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date")
        };
        var state = """{"lastDate":"2026-12-05"}""";
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-03" };

        var result = NumberingPolicyEvaluator.ValidateGuards(guards, state, ctx);
        Assert.NotNull(result);
        Assert.Contains("date", result);
    }

    [Fact]
    public void Guard_Equal_State()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date")
        };
        var state = """{"lastDate":"2026-12-05"}""";
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };

        var result = NumberingPolicyEvaluator.ValidateGuards(guards, state, ctx);
        Assert.NotNull(result); // LessThan, not LessThanOrEqual
    }

    [Fact]
    public void Guard_LessThanOrEqual_Pass_WhenEqual()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThanOrEqual, "date")
        };
        var state = """{"lastDate":"2026-12-05"}""";
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };

        var result = NumberingPolicyEvaluator.ValidateGuards(guards, state, ctx);
        Assert.Null(result);
    }

    [Fact]
    public void Guard_FirstTime_EmptyState_Pass()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date")
        };
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };

        var result = NumberingPolicyEvaluator.ValidateGuards(guards, "{}", ctx);
        Assert.Null(result); // first time, no state → pass
    }

    [Fact]
    public void Guard_MissingContextField_ReturnsError()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date")
        };

        var result = NumberingPolicyEvaluator.ValidateGuards(guards, "{}", null);
        Assert.NotNull(result);
        Assert.Contains("date", result);
    }

    [Fact]
    public void Guard_MissingContextField_EmptyDict_ReturnsError()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date")
        };

        var result = NumberingPolicyEvaluator.ValidateGuards(
            guards, "{}", new Dictionary<string, string>());
        Assert.NotNull(result);
        Assert.Contains("date", result);
    }

    [Fact]
    public void MultipleGuards_AllMustPass()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date"),
            new("lastAmount", CompareOp.LessThanOrEqual, "amount")
        };
        var state = """{"lastDate":"2026-12-03","lastAmount":"100"}""";
        var ctx = new Dictionary<string, string>
        {
            ["date"] = "2026-12-05",
            ["amount"] = "200"
        };

        var result = NumberingPolicyEvaluator.ValidateGuards(guards, state, ctx);
        Assert.Null(result); // both pass
    }

    [Fact]
    public void MultipleGuards_SecondFails()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date"),
            new("lastAmount", CompareOp.LessThan, "amount")
        };
        var state = """{"lastDate":"2026-12-03","lastAmount":"200"}""";
        var ctx = new Dictionary<string, string>
        {
            ["date"] = "2026-12-05",
            ["amount"] = "100" // fail: 200 not < 100
        };

        var result = NumberingPolicyEvaluator.ValidateGuards(guards, state, ctx);
        Assert.NotNull(result);
        Assert.Contains("amount", result);
    }

    // ─── ApplyWriteStates ────────────────────────────────────

    [Fact]
    public void WriteStates_Empty_ReturnsUnchanged()
    {
        var state = """{"lastDate":"2026-12-03"}""";
        var result = NumberingPolicyEvaluator.ApplyWriteStates([], state, null);
        Assert.Equal(state, result);
    }

    [Fact]
    public void WriteStates_MergesValue()
    {
        var writes = new List<WriteStateRule> { new("lastDate", "date") };
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };

        var result = NumberingPolicyEvaluator.ApplyWriteStates(writes, "{}", ctx);
        Assert.Contains("lastDate", result);
        Assert.Contains("2026-12-05", result);
    }

    [Fact]
    public void WriteStates_OverwritesExisting()
    {
        var writes = new List<WriteStateRule> { new("lastDate", "date") };
        var state = """{"lastDate":"2026-12-01"}""";
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };

        var result = NumberingPolicyEvaluator.ApplyWriteStates(writes, state, ctx);
        Assert.Contains("2026-12-05", result);
        Assert.DoesNotContain("2026-12-01", result);
    }

    [Fact]
    public void WriteStates_MissingContextField_Skipped()
    {
        var writes = new List<WriteStateRule> { new("lastDate", "date") };
        var state = """{"existing":"value"}""";

        var result = NumberingPolicyEvaluator.ApplyWriteStates(writes, state, null);
        Assert.Contains("existing", result);
        Assert.DoesNotContain("lastDate", result);
    }

    // ─── BuildInitialState ───────────────────────────────────

    [Fact]
    public void BuildInitialState_EmptyWriteStates_ReturnsEmptyJson()
    {
        var result = NumberingPolicyEvaluator.BuildInitialState([], null);
        Assert.Equal("{}", result);
    }

    [Fact]
    public void BuildInitialState_CreatesFromContext()
    {
        var writes = new List<WriteStateRule> { new("lastDate", "date") };
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };

        var result = NumberingPolicyEvaluator.BuildInitialState(writes, ctx);
        Assert.Contains("lastDate", result);
        Assert.Contains("2026-12-05", result);
    }

    [Fact]
    public void BuildInitialState_MissingContext_ReturnsEmptyJson()
    {
        var writes = new List<WriteStateRule> { new("lastDate", "date") };
        var result = NumberingPolicyEvaluator.BuildInitialState(writes, null);
        Assert.Equal("{}", result);
    }

    // ─── ParseState edge cases ───────────────────────────────

    [Fact]
    public void Guard_MalformedJson_TreatedAsEmpty()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date")
        };
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };

        // Malformed JSON → ParseState returns empty → first time → pass
        var result = NumberingPolicyEvaluator.ValidateGuards(guards, "not json", ctx);
        Assert.Null(result);
    }

    [Fact]
    public void Guard_NullState_TreatedAsEmpty()
    {
        var guards = new List<GuardRule>
        {
            new("lastDate", CompareOp.LessThan, "date")
        };
        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };

        var result = NumberingPolicyEvaluator.ValidateGuards(guards, null!, ctx);
        Assert.Null(result);
    }
}
