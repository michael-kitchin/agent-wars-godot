using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests the curves of a lost coin.</summary>
/// <remarks>
/// <para>Purpose: Each curve has its ends and moves one way only, and the burst fires once.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WreckMotionTests
{
    /// <summary>The ends of each curve.</summary>
    /// <remarks>
    /// <para>Purpose: The flash starts at 0.7 and is gone at 0.17, the coin shrinks to 0.15 and sinks 1.6 units, and the opacity holds until 0.64.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: As described.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEndsAreAsSpecified()
    {
        Assert.Equal(0.7, WreckMotion.FlashMix(0.0), 9);
        Assert.Equal(0.0, WreckMotion.FlashMix(0.17), 9);
        Assert.Equal(1.0, WreckMotion.Scale(0.0), 9);
        Assert.Equal(1.0, WreckMotion.Scale(0.17), 9);
        Assert.Equal(0.15, WreckMotion.Scale(1.0), 9);
        Assert.Equal(0.0, WreckMotion.Sink(0.17), 9);
        Assert.Equal(1.6, WreckMotion.Sink(1.0), 9);
        Assert.Equal(1.0, WreckMotion.Alpha(0.64), 9);
        Assert.Equal(0.0, WreckMotion.Alpha(1.0), 9);
    }

    /// <summary>Each curve moves one way only.</summary>
    /// <remarks>
    /// <para>Purpose: The flash, the scale and the opacity never rise, and the sink never falls.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Monotone over the whole progress.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachCurveMovesOneWayOnly()
    {
        double flash = double.MaxValue;
        double scale = double.MaxValue;
        double alpha = double.MaxValue;
        double sink = double.MinValue;
        for (int step = 0; step <= 1000; step++)
        {
            double progress = step / 1000.0;
            Assert.True(WreckMotion.FlashMix(progress) <= flash + 1e-12);
            Assert.True(WreckMotion.Scale(progress) <= scale + 1e-12);
            Assert.True(WreckMotion.Alpha(progress) <= alpha + 1e-12);
            Assert.True(WreckMotion.Sink(progress) >= sink - 1e-12);
            flash = WreckMotion.FlashMix(progress);
            scale = WreckMotion.Scale(progress);
            alpha = WreckMotion.Alpha(progress);
            sink = WreckMotion.Sink(progress);
        }
    }

    /// <summary>The burst fires once over uneven frame steps.</summary>
    /// <remarks>
    /// <para>Purpose: A wreck is first seen at some progress, which may be late, and the burst fires only then.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Exactly one start for each sweep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBurstFiresOnce()
    {
        double[][] sweeps = [[0.0, 0.1, 0.5, 0.9, 1.0], [0.3, 0.31, 0.8], [0.0, 0.001, 0.002, 0.9]];
        foreach (double[] sweep in sweeps)
        {
            double? previous = null;
            int starts = 0;
            foreach (double progress in sweep)
            {
                if (WreckMotion.BurstStarts(previous, progress))
                {
                    starts++;
                }

                previous = progress;
            }

            Assert.Equal(1, starts);
        }
    }
}
