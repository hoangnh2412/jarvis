using Platform.Numbering.Enums;
using Platform.Numbering.Services;

namespace UnitTest.Numbering;

public class NumberingPeriodTests
{
    [Fact]
    public void None_ReturnsEmpty()
    {
        var result = NumberingPeriodService.ComputePeriodKey(ResetCycle.None);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void Yearly_ReturnsYYYY()
    {
        var result = NumberingPeriodService.ComputePeriodKey(ResetCycle.Yearly);
        Assert.Matches(@"^\d{4}$", result);
        Assert.Equal(DateTime.UtcNow.Year.ToString("D4"), result);
    }

    [Fact]
    public void Quarterly_ReturnsYYYY_QN()
    {
        var result = NumberingPeriodService.ComputePeriodKey(ResetCycle.Quarterly);
        Assert.Matches(@"^\d{4}-Q[1-4]$", result);
    }

    [Fact]
    public void Monthly_ReturnsYYYY_MM()
    {
        var result = NumberingPeriodService.ComputePeriodKey(ResetCycle.Monthly);
        Assert.Matches(@"^\d{4}-\d{2}$", result);
        var now = DateTime.UtcNow;
        Assert.Equal($"{now.Year:D4}-{now.Month:D2}", result);
    }

    [Fact]
    public void NullTimezone_FallbackUTC()
    {
        var local = NumberingPeriodService.GetLocalNow(null);
        var utc = DateTime.UtcNow;
        Assert.True(Math.Abs((local - utc).TotalSeconds) < 2);
    }

    [Fact]
    public void EmptyTimezone_FallbackUTC()
    {
        var local = NumberingPeriodService.GetLocalNow("");
        var utc = DateTime.UtcNow;
        Assert.True(Math.Abs((local - utc).TotalSeconds) < 2);
    }

    [Fact]
    public void InvalidTimezone_FallbackUTC()
    {
        var local = NumberingPeriodService.GetLocalNow("Not/A/Timezone");
        var utc = DateTime.UtcNow;
        Assert.True(Math.Abs((local - utc).TotalSeconds) < 2);
    }

    [Fact]
    public void ValidTimezone_ReturnsLocalTime()
    {
        // Asia/Ho_Chi_Minh = UTC+7
        var local = NumberingPeriodService.GetLocalNow("Asia/Ho_Chi_Minh");
        var expected = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
        Assert.True(Math.Abs((local - expected).TotalSeconds) < 2);
    }
}
