using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the summary of frame times.</summary>
/// <remarks>
/// <para>Purpose: Pins the nearest-rank percentile, the average, the worst time and the empty case.</para>
/// <para>When to use: Run after a change to <see cref="FrameTimeSummary"/>.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FrameTimeSummaryTests
{
    /// <summary>One slow frame in a hundred is the 99th percentile's limit.</summary>
    /// <remarks>
    /// <para>Purpose: With 100 frames the 99th percentile is the 99th sorted value, so a single spike is the worst but not the percentile.</para>
    /// <para>When to use: Run after a change to the rank rule.</para>
    /// <para>Expected outcome: 16 ms, worst 50 ms.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneSpikeInAHundredIsOnlyTheWorst()
    {
        List<double> times = [.. Enumerable.Repeat(16.0, 99), 50.0];
        FrameTimeSummary summary = FrameTimeSummary.Of(times);
        Assert.Equal(100, summary.Count);
        Assert.Equal(16.0, summary.Percentile99Milliseconds);
        Assert.Equal(50.0, summary.WorstMilliseconds);
        Assert.Equal(16.34, summary.AverageMilliseconds, 6);
    }

    /// <summary>Two spikes in a hundred raise the percentile and an empty list gives zeros.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the other side of the rank and the empty case.</para>
    /// <para>When to use: Run after a change to the rank rule.</para>
    /// <para>Expected outcome: The percentile is the spike, and the rate is 1000 over the average.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoSpikesRaiseThePercentileAndEmptyIsZero()
    {
        FrameTimeSummary summary = FrameTimeSummary.Of([.. Enumerable.Repeat(10.0, 98), 40.0, 40.0]);
        Assert.Equal(40.0, summary.Percentile99Milliseconds);
        Assert.Equal(1000.0 / 10.6, summary.FramesPerSecond, 6);
        Assert.Equal(default, FrameTimeSummary.Of([]));
        Assert.Equal(0.0, FrameTimeSummary.Of([]).FramesPerSecond);
    }
}
