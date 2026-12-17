using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the small text formats of the standings.</summary>
/// <remarks>
/// <para>Purpose: The formats follow <c>thinkTimeLabel.test.ts</c> and <c>formatMatchCost</c> of the reference.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StandingTextsTests
{
    /// <summary>The think time uses m:ss under an hour and h:mm:ss from an hour.</summary>
    /// <remarks>
    /// <para>Purpose: Ports every case of the reference's test, and a very long time.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The reference's labels, with no overflow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThinkTimeUsesMinutesUnderAnHourAndHoursAfter()
    {
        Assert.Equal("0:00 thinking", StandingTexts.ThinkTime(TimeSpan.Zero));
        Assert.Equal("1:30 thinking", StandingTexts.ThinkTime(TimeSpan.FromMilliseconds(90_000)));
        Assert.Equal("1:01:00 thinking", StandingTexts.ThinkTime(TimeSpan.FromMilliseconds(3_660_000)));
        Assert.Equal("0:00 thinking", StandingTexts.ThinkTime(TimeSpan.FromMilliseconds(-5)));
        Assert.Equal("59:59 thinking", StandingTexts.ThinkTime(TimeSpan.FromMilliseconds(3_599_999)));
        Assert.Equal("100:00:00 thinking", StandingTexts.ThinkTime(TimeSpan.FromHours(100)));
        Assert.EndsWith(" thinking", StandingTexts.ThinkTime(TimeSpan.MaxValue), StringComparison.Ordinal);
    }

    /// <summary>The counts use a singular for one.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's phrases.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One and many read as the reference's do.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CountsHaveASingular()
    {
        Assert.Equal("1 city hex", StandingTexts.CityHexes(1));
        Assert.Equal("0 city hexes", StandingTexts.CityHexes(0));
        Assert.Equal("1 consultation", StandingTexts.Consultations(1));
        Assert.Equal("12 consultations", StandingTexts.Consultations(12));
    }

    /// <summary>The cost rounds halves away from zero and never throws.</summary>
    /// <remarks>
    /// <para>Purpose: The reference rounds half up for a cost that is not negative.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two decimals, a zero for a value that is not finite, and no overflow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DollarsRoundToCents()
    {
        Assert.Equal("$0.13", StandingTexts.Dollars(0.125));
        Assert.Equal("$0.00", StandingTexts.Dollars(double.NaN));
        Assert.Equal("$0.00", StandingTexts.Dollars(double.PositiveInfinity));
        Assert.Equal("$1.92", StandingTexts.Dollars(1.92));
        Assert.Equal("$0.00", StandingTexts.Dollars(0));
        Assert.Equal("$1000000000000000.00", StandingTexts.Dollars(1e15));
        Assert.Equal("-$1.50", StandingTexts.Dollars(-1.5));
    }
}
