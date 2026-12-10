using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Numbering;
using Platform.Numbering.Services;

namespace UnitTest.Numbering;

public class NumberingFormatTests
{
    private static readonly DateTime TestDate = new(2026, 12, 5, 10, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void SEQ5_Counter42_Returns00042()
    {
        var result = NumberingFormatService.Format("HD-{SEQ:5}", 42, null, TestDate);
        Assert.Equal("HD-00042", result);
    }

    [Fact]
    public void SEQ3_Counter1234_NoPadding()
    {
        var result = NumberingFormatService.Format("{SEQ:3}", 1234, null, TestDate);
        Assert.Equal("1234", result);
    }

    [Fact]
    public void SEQ_NoPad_CounterAsIs()
    {
        var result = NumberingFormatService.Format("X-{SEQ}", 42, null, TestDate);
        Assert.Equal("X-42", result);
    }

    [Fact]
    public void DatePlaceholders_ReplacedCorrectly()
    {
        var result = NumberingFormatService.Format(
            "RC-{YYYY}{MM}{DD}-{SEQ:3}", 1, null, TestDate);
        Assert.Equal("RC-20261205-001", result);
    }

    [Fact]
    public void YY_And_QQ_Placeholders()
    {
        var result = NumberingFormatService.Format(
            "{YY}-{QQ}-{SEQ}", 7, null, TestDate);
        Assert.Equal("26-04-7", result);
    }

    [Fact]
    public void ContextPlaceholder_Replaced()
    {
        var ctx = new Dictionary<string, string> { ["BRANCH"] = "HN" };
        var result = NumberingFormatService.Format("{BRANCH}-{YYYY}-{SEQ:5}", 1, ctx, TestDate);
        Assert.Equal("HN-2026-00001", result);
    }

    [Fact]
    public void MultipleContextPlaceholders()
    {
        var ctx = new Dictionary<string, string>
        {
            ["BRANCH"] = "SG",
            ["DEPT"] = "KT"
        };
        var result = NumberingFormatService.Format("{BRANCH}-{DEPT}-{SEQ:3}", 99, ctx, TestDate);
        Assert.Equal("SG-KT-099", result);
    }

    [Fact]
    public void MissingPlaceholder_ThrowsBusinessException()
    {
        var ex = Assert.Throws<BusinessException>(
            () => NumberingFormatService.Format("{BRANCH}-{SEQ:3}", 1, null, TestDate));
        Assert.Equal(NumberingErrorCode.PlaceholderMissing.Code, ex.Code);
        Assert.Contains("BRANCH", ex.SystemMessage!);
    }

    [Fact]
    public void NullContext_BuiltInOnly_Works()
    {
        var result = NumberingFormatService.Format("HD-{YYYY}-{SEQ:5}", 1, null, TestDate);
        Assert.Equal("HD-2026-00001", result);
    }

    [Fact]
    public void ValidatePlaceholders_MissingContext_Throws()
    {
        var ex = Assert.Throws<BusinessException>(
            () => NumberingFormatService.ValidatePlaceholders("{BRANCH}-{YYYY}-{SEQ:5}", null));
        Assert.Equal(NumberingErrorCode.PlaceholderMissing.Code, ex.Code);
        Assert.Contains("BRANCH", ex.SystemMessage!);
    }

    [Fact]
    public void ValidatePlaceholders_ContextProvided_NoThrow()
    {
        var ctx = new Dictionary<string, string> { ["BRANCH"] = "HN" };
        NumberingFormatService.ValidatePlaceholders("{BRANCH}-{YYYY}-{SEQ:5}", ctx);
        // No exception = pass
    }

    [Fact]
    public void ValidatePlaceholders_BuiltInOnly_NoThrow()
    {
        NumberingFormatService.ValidatePlaceholders("HD-{YYYY}-{MM}-{SEQ:5}", null);
    }
}
