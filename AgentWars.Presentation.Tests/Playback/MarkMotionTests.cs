using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests the motion of the combat and loss marks.</summary>
/// <remarks>
/// <para>Purpose: The pop-in peaks at 0.12 s, the flash ends at 0.25 s, and the pulse keeps its range. Every value is finite and never negative.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarkMotionTests
{
    /// <summary>The ends and the peak of the scale.</summary>
    /// <remarks>
    /// <para>Purpose: 0 at the start, 1.18 at 0.12 s, 1.0 at 0.24 s.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: As described.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheScalePopsInAndSettles()
    {
        Assert.Equal(0.0, MarkMotion.Scale(0.0), 9);
        Assert.Equal(1.18, MarkMotion.Scale(0.12), 9);
        Assert.Equal(1.0, MarkMotion.Scale(0.24), 9);
        double peak = Enumerable.Range(0, 240).Max(step => MarkMotion.Scale(step / 1000.0));
        Assert.Equal(1.18, peak, 3);
    }

    /// <summary>The pulse keeps its range and the flash ends.</summary>
    /// <remarks>
    /// <para>Purpose: After the settle the scale stays within 5 percent of 1, and the flash is 0.9 at the start and 0 from 0.25 s.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: As described, with finite non-negative values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePulseKeepsItsRangeAndTheFlashEnds()
    {
        for (int step = 0; step < 10_000; step++)
        {
            double seconds = step / 1000.0;
            double scale = MarkMotion.Scale(seconds);
            double flash = MarkMotion.FlashAlpha(seconds);
            Assert.True(double.IsFinite(scale) && scale >= 0.0);
            Assert.True(double.IsFinite(flash) && flash >= 0.0);
            if (seconds >= MarkMotion.SettleSeconds)
            {
                Assert.InRange(scale, 0.95 - 1e-9, 1.05 + 1e-9);
            }
        }

        Assert.Equal(0.9, MarkMotion.FlashAlpha(0.0), 9);
        Assert.Equal(0.0, MarkMotion.FlashAlpha(0.25), 9);
        Assert.Equal(0.0, MarkMotion.FlashAlpha(3.0), 9);
        Assert.Equal(0.0, MarkMotion.Scale(-1.0), 9);
    }
}
