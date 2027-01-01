using System.Collections.Immutable;
using AgentWars.Core.Timelines;

namespace AgentWars.Host.Replay;

/// <summary>Lists the steps of a match's playback that one viewer may see.</summary>
/// <remarks>
/// <para>Purpose: The one place that cuts the timeline to a viewer, for the list and for each step.</para>
/// <para>When to use: On every request for the list or for a step of it.</para>
/// <para>Expected outcome: A pure function of the marks and the index. It never says how many steps were left out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplayTimeline
{
    /// <summary>Lists the steps that a viewer may see, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Every side sees every turn and beat. A seat sees every turn and the beats that it saw.</para>
    /// <para>When to use: With the marks of all frames.</para>
    /// <para>Expected outcome: The viewer's timeline.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a seat's viewer with no index.</para>
    /// </remarks>
    /// <param name="marks">The marks of all frames.</param>
    /// <param name="viewer">Through whose eyes.</param>
    /// <param name="sights">Which seats saw each beat, or null for every side.</param>
    public static ImmutableArray<TimelineStep> For(IEnumerable<TimelineMark> marks, ReplayViewer viewer, BattleSightIndex? sights)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        ImmutableArray<TimelineStep> steps = TimelineOrder.Of(marks);
        if (viewer.Seat is not { } seat)
        {
            return steps;
        }

        ArgumentNullException.ThrowIfNull(sights);
        return [.. steps.Where(step => !step.IsBeat || sights.SawBeat(seat, step))];
    }
}
