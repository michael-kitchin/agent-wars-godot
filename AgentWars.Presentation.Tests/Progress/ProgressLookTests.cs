using AgentWars.Presentation.Progress;

namespace AgentWars.Presentation.Tests.Progress;

/// <summary>Tests the rule of what the bar and the spinner show.</summary>
/// <remarks>
/// <para>Purpose: Proves the 2 second, 5 second stall and short and long rules with a clock that is passed in.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ProgressLookTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    private static readonly TimeSpan Two = TimeSpan.FromSeconds(2);

    private static ProgressLook At(WorkProgress progress, double seconds) =>
        ProgressLook.Of(progress, Start.AddSeconds(seconds), TimeSpan.FromSeconds(seconds), Two);

    /// <summary>Quick work shows nothing until the delay has passed.</summary>
    [Fact]
    public void WorkShowsNothingUnderTheDelay()
    {
        Assert.Equal(ProgressKind.Hidden, At(new WorkProgress(WorkLength.Lengthy, 0.5, "x", Start), 1.9).Kind);
        Assert.Equal(ProgressKind.Hidden, At(new WorkProgress(WorkLength.Brief, null, "x", Start), 1.9).Kind);
        Assert.Equal(ProgressKind.Spinner, At(new WorkProgress(WorkLength.Brief, null, "x", Start), 2.0).Kind);
    }

    /// <summary>A loading screen passes no delay and shows at once.</summary>
    [Fact]
    public void ANoDelayShowsAtOnce() =>
        Assert.Equal(ProgressKind.Bar, ProgressLook.Of(new WorkProgress(WorkLength.Lengthy, 0.0, "x", Start), Start, TimeSpan.Zero, TimeSpan.Zero).Kind);

    /// <summary>Short work is a spinner and never a bar, even with a fraction.</summary>
    [Fact]
    public void ShortWorkIsASpinnerEvenWithAFraction() =>
        Assert.Equal(ProgressKind.Spinner, At(new WorkProgress(WorkLength.Brief, 0.4, "x", Start), 3).Kind);

    /// <summary>Long work with a fraction that moved lately is a bar at that fraction.</summary>
    [Fact]
    public void LongWorkWithAFractionIsABar()
    {
        ProgressLook look = At(new WorkProgress(WorkLength.Lengthy, 0.4, "x", Start.AddSeconds(3)), 6);
        Assert.Equal(ProgressKind.Bar, look.Kind);
        Assert.Equal(0.4, look.Fraction);
    }

    /// <summary>Long work with no fraction flows.</summary>
    [Fact]
    public void LongWorkWithNoFractionIsIndeterminate() =>
        Assert.Equal(ProgressKind.Indeterminate, At(new WorkProgress(WorkLength.Lengthy, null, "x", Start), 3).Kind);

    /// <summary>A bar that has not advanced for 5 seconds flows, and is a bar again when it advances.</summary>
    [Fact]
    public void AStalledBarFlowsAndReturnsWhenItAdvances()
    {
        Assert.Equal(ProgressKind.Bar, At(new WorkProgress(WorkLength.Lengthy, 0.3, "x", Start), 4.9).Kind);
        Assert.Equal(ProgressKind.Indeterminate, At(new WorkProgress(WorkLength.Lengthy, 0.3, "x", Start), 5.0).Kind);
        Assert.Equal(ProgressKind.Bar, At(new WorkProgress(WorkLength.Lengthy, 0.35, "x", Start.AddSeconds(5)), 5.5).Kind);
    }

    /// <summary>A fraction that is not a number cannot be drawn, so the work flows.</summary>
    [Fact]
    public void ANotANumberFractionFlows() =>
        Assert.Equal(ProgressKind.Indeterminate, At(new WorkProgress(WorkLength.Lengthy, double.NaN, "x", Start), 3).Kind);
}
