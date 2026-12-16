using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the selection's pulse and lift.</summary>
/// <remarks>
/// <para>Purpose: The pulse stays in its range with its period, and the lift runs from 0 to 0.6 in 0.15 seconds without overshoot or a jump.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SelectionMotionTests
{
    /// <summary>The pulse's range and period.</summary>
    /// <remarks>
    /// <para>Purpose: Alpha from 0.55 to 1.0, scale from 1.00 to 1.08, and the same value one period later.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: As described.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePulseKeepsItsRangeAndPeriod()
    {
        double minAlpha = double.MaxValue;
        double maxAlpha = double.MinValue;
        double minScale = double.MaxValue;
        double maxScale = double.MinValue;
        for (int step = 0; step <= 1600; step++)
        {
            double seconds = step / 1000.0;
            minAlpha = Math.Min(minAlpha, SelectionMotion.RingAlpha(seconds));
            maxAlpha = Math.Max(maxAlpha, SelectionMotion.RingAlpha(seconds));
            minScale = Math.Min(minScale, SelectionMotion.RingScale(seconds));
            maxScale = Math.Max(maxScale, SelectionMotion.RingScale(seconds));
            Assert.Equal(SelectionMotion.RingAlpha(seconds), SelectionMotion.RingAlpha(seconds + SelectionMotion.PulseSeconds), 9);
        }

        Assert.Equal(0.55, minAlpha, 3);
        Assert.Equal(1.0, maxAlpha, 3);
        Assert.Equal(1.00, minScale, 3);
        Assert.Equal(1.08, maxScale, 3);
    }

    /// <summary>The lift's ends.</summary>
    /// <remarks>
    /// <para>Purpose: It starts at the height of the change and ends at 0.6 or 0, and holds there.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: As described.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLiftRunsBetweenItsEnds()
    {
        Assert.Equal(0.0, SelectionMotion.LiftHeight(0.0, true, 0.0), 9);
        Assert.Equal(SelectionMotion.Lift, SelectionMotion.LiftHeight(0.0, true, SelectionMotion.LiftSeconds), 9);
        Assert.Equal(SelectionMotion.Lift, SelectionMotion.LiftHeight(0.0, true, 5.0), 9);
        Assert.Equal(0.0, SelectionMotion.LiftHeight(SelectionMotion.Lift, false, SelectionMotion.LiftSeconds), 9);
        Assert.Equal(SelectionMotion.Lift, SelectionMotion.LiftHeight(SelectionMotion.Lift, false, 0.0), 9);
        double rising = 0.0;
        for (int step = 0; step <= 150; step++)
        {
            double height = SelectionMotion.LiftHeight(0.0, true, step / 1000.0);
            Assert.InRange(height, 0.0, SelectionMotion.Lift + 1e-12);
            Assert.True(height >= rising - 1e-12);
            rising = height;
        }
    }

    /// <summary>A reversal in the middle starts from the current height.</summary>
    /// <remarks>
    /// <para>Purpose: Deselecting halfway up must not jump or overshoot.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The new curve starts at the old one's height and falls monotonically.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReversalStartsFromTheCurrentHeight()
    {
        double middle = SelectionMotion.LiftHeight(0.0, true, 0.05);
        Assert.InRange(middle, 0.01, SelectionMotion.Lift - 0.01);
        Assert.Equal(middle, SelectionMotion.LiftHeight(middle, false, 0.0), 9);
        double falling = middle;
        for (int step = 0; step <= 150; step++)
        {
            double height = SelectionMotion.LiftHeight(middle, false, step / 1000.0);
            Assert.InRange(height, -1e-12, middle + 1e-12);
            Assert.True(height <= falling + 1e-12);
            falling = height;
        }

        Assert.Equal(0.0, falling, 9);
    }
}
