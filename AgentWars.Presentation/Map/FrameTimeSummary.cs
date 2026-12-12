using System.Collections.Immutable;

namespace AgentWars.Presentation.Map;

/// <summary>The average, 99th percentile and worst of a list of frame times.</summary>
/// <remarks>
/// <para>Purpose: The test panel shows the average and the worst of the last second, and the measurement of a view judges its 99th percentile against the target.</para>
/// <para>When to use: Make one with <see cref="Of"/> from the times in milliseconds that the engine clock gave. Godot caps <c>delta</c>, so it cannot be used for this.</para>
/// <para>Expected outcome: Zeros for an empty list.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Count">The number of frames.</param>
/// <param name="AverageMilliseconds">The mean time.</param>
/// <param name="Percentile99Milliseconds">The time that 99 percent of the frames did not exceed, by the nearest rank.</param>
/// <param name="WorstMilliseconds">The longest time.</param>
public readonly record struct FrameTimeSummary(int Count, double AverageMilliseconds, double Percentile99Milliseconds, double WorstMilliseconds)
{
    /// <summary>The frames each second at the average time.</summary>
    /// <remarks>
    /// <para>Purpose: Shows a rate for the panel.</para>
    /// <para>When to use: After <see cref="Of"/>.</para>
    /// <para>Expected outcome: 1000 divided by the average, or 0 for an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double FramesPerSecond => AverageMilliseconds > 0.0 ? 1000.0 / AverageMilliseconds : 0.0;

    /// <summary>Sums up a list of times.</summary>
    /// <remarks>
    /// <para>Purpose: The 99th percentile uses the nearest rank: the time at index ceil(0.99 n) minus 1 of the sorted list.</para>
    /// <para>When to use: Once a second for the panel, and once for each measured view.</para>
    /// <para>Expected outcome: The summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="milliseconds">The frame times in milliseconds.</param>
    public static FrameTimeSummary Of(IReadOnlyCollection<double> milliseconds)
    {
        if (milliseconds.Count == 0)
        {
            return default;
        }

        ImmutableArray<double> sorted = [.. milliseconds.Order()];
        int rank = (int)Math.Ceiling(sorted.Length * 0.99);
        return new FrameTimeSummary(sorted.Length, sorted.Average(), sorted[Math.Max(rank - 1, 0)], sorted[^1]);
    }
}
