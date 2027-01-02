using System.Collections.Immutable;

namespace AgentWars.Core.Timelines;

/// <summary>Puts the turns and battles of a match in the order in which they came on screen.</summary>
/// <remarks>
/// <para>Purpose: One rule for the host and for a recording. A turn takes the place of its first frame and a battle the place of its first frame, so a battle picked after Ready comes before the new turn and a battle started from a map marker after its turn.</para>
/// <para>When to use: When a timeline is listed, and to find the map that a turn's step shows.</para>
/// <para>Expected outcome: Pure functions of the marks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TimelineOrder
{
    /// <summary>Lists each distinct step once, in the order of the timeline.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's beats stay together, in rising order, at the place where the battle started.</para>
    /// <para>When to use: When playback lists its steps.</para>
    /// <para>Expected outcome: The turns and battles sorted by the lowest sequence of their marks. Two with one place are sorted by turn, then battle ID (ordinal), then beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="marks">The marks of all frames, in any order.</param>
    public static ImmutableArray<TimelineStep> Of(IEnumerable<TimelineMark> marks)
    {
        ArgumentNullException.ThrowIfNull(marks);
        return
        [
            .. marks
                .GroupBy(mark => (mark.Step.Turn, mark.Step.Battle))
                .Select(group => (Place: group.Min(mark => mark.Sequence), group.Key.Turn, group.Key.Battle, Steps: group.Select(mark => mark.Step).Distinct().OrderBy(step => step.Beat)))
                .OrderBy(entry => entry.Place)
                .ThenBy(entry => entry.Turn)
                .ThenBy(entry => entry.Battle, StringComparer.Ordinal)
                .SelectMany(entry => entry.Steps),
        ];
    }

    /// <summary>Finds the place before which the frame of a turn's step lies.</summary>
    /// <remarks>
    /// <para>Purpose: A battle started from a map marker writes another frame of its turn when it ends, and the turn's step shows the map from before the battle.</para>
    /// <para>When to use: Before the frame of a turn's step is read.</para>
    /// <para>Expected outcome: The sequence of the first battle frame of the turn that comes after the turn's first frame, or null when there is none, and the turn's last frame shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="marks">The marks of all frames, in any order.</param>
    /// <param name="turn">The turn.</param>
    public static long? TurnFrameLimit(IReadOnlyCollection<TimelineMark> marks, int turn)
    {
        ArgumentNullException.ThrowIfNull(marks);
        long? first = null;
        foreach (TimelineMark mark in marks)
        {
            if (mark.Step.Turn == turn && !mark.Step.IsBeat && (first is null || mark.Sequence < first))
            {
                first = mark.Sequence;
            }
        }

        long? limit = null;
        foreach (TimelineMark mark in marks)
        {
            if (mark.Step.Turn == turn && mark.Step.IsBeat && mark.Sequence > first && (limit is null || mark.Sequence < limit))
            {
                limit = mark.Sequence;
            }
        }

        return limit;
    }
}
