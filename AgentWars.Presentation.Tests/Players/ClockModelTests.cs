using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks the clock pill.</summary>
/// <remarks>
/// <para>Purpose: Checks the clock pill.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ClockModelTests
{
    /// <summary>No clock, no pill.</summary>
    /// <remarks>
    /// <para>Purpose: No clock, no pill.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoClockGivesNoPill()
    {
        Assert.Null(ClockModel.Of(null));
    }

    /// <summary>The pill reads minutes and seconds, rounded up.</summary>
    /// <remarks>
    /// <para>Purpose: The pill reads minutes and seconds, rounded up.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTimeIsRoundedUpToWholeSecondsAndShownAsMinutes()
    {
        ClockView view = ClockModel.Of(new(ClockKindInput.Turn, 180_000, 150_001, true))!;
        Assert.Equal("2:31", view.Text);
        Assert.Equal("Turn", view.Label);
        Assert.Equal(150_001d / 180_000d, view.Fraction, 6);
        Assert.False(view.Urgent);
        Assert.False(view.Paused);
    }

    /// <summary>Urgent from 15 seconds on, and never while stopped.</summary>
    /// <remarks>
    /// <para>Purpose: Urgent from 15 seconds on, and never while stopped.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastFifteenSecondsAreUrgentOnlyWhileTheClockRuns()
    {
        Assert.False(ClockModel.Of(new(ClockKindInput.Turn, 60_000, 15_001, true))!.Urgent);
        Assert.True(ClockModel.Of(new(ClockKindInput.Turn, 60_000, 15_000, true))!.Urgent);
        ClockView stopped = ClockModel.Of(new(ClockKindInput.Turn, 60_000, 5_000, false))!;
        Assert.False(stopped.Urgent);
        Assert.True(stopped.Paused);
        Assert.Contains("stopped", stopped.Tip, StringComparison.Ordinal);
    }

    /// <summary>Beat and offer clocks are named and explained.</summary>
    /// <remarks>
    /// <para>Purpose: Beat and offer clocks are named and explained.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachKindHasItsLabelAndItsTip()
    {
        Assert.Equal("Beat", ClockModel.Of(new(ClockKindInput.Beat, 30_000, 30_000, true))!.Label);
        Assert.Contains("beat orders", ClockModel.Of(new(ClockKindInput.Beat, 30_000, 30_000, true))!.Tip, StringComparison.Ordinal);
        Assert.Equal("Offer", ClockModel.Of(new(ClockKindInput.Offer, 30_000, 30_000, true))!.Label);
        Assert.Contains("Ignore", ClockModel.Of(new(ClockKindInput.Offer, 30_000, 30_000, true))!.Tip, StringComparison.Ordinal);
    }

    /// <summary>Remaining time outside the total is clamped.</summary>
    /// <remarks>
    /// <para>Purpose: Remaining time outside the total is clamped.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OutOfRangeValuesAreClamped()
    {
        ClockView over = ClockModel.Of(new(ClockKindInput.Turn, 10_000, 99_000, true))!;
        Assert.Equal("0:10", over.Text);
        Assert.Equal(1d, over.Fraction);
        ClockView negative = ClockModel.Of(new(ClockKindInput.Turn, 10_000, -5, true))!;
        Assert.Equal("0:00", negative.Text);
        Assert.Equal(0d, ClockModel.Of(new(ClockKindInput.Turn, 0, 0, true))!.Fraction);
    }
}
