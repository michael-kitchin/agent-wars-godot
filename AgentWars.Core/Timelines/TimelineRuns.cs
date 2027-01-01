using System.Collections.Immutable;

namespace AgentWars.Core.Timelines;

/// <summary>Packs a list of steps into runs and unpacks it again.</summary>
/// <remarks>
/// <para>Purpose: Keeps a long history small on the wire.</para>
/// <para>When to use: The host packs its list and the client unpacks it.</para>
/// <para>Expected outcome: Unpacking what was packed gives the same list.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TimelineRuns
{
    /// <summary>Packs steps into runs.</summary>
    /// <remarks>
    /// <para>Purpose: A gap in the turns or in the beats starts a new run.</para>
    /// <para>When to use: By the host, before it sends a list.</para>
    /// <para>Expected outcome: The fewest runs that keep the order of the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The steps, in order.</param>
    public static ImmutableArray<TimelineRun> Pack(ImmutableArray<TimelineStep> steps)
    {
        ImmutableArray<TimelineRun>.Builder runs = ImmutableArray.CreateBuilder<TimelineRun>();
        foreach (TimelineStep step in steps)
        {
            if (runs.Count > 0 && Follows(runs[^1], step))
            {
                runs[^1] = runs[^1] with { Count = runs[^1].Count + 1 };
            }
            else
            {
                runs.Add(new TimelineRun(step.Turn, step.Battle, step.Beat, 1));
            }
        }

        return runs.ToImmutable();
    }

    /// <summary>Unpacks runs into steps.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the client the list that the host packed.</para>
    /// <para>When to use: By a client, after it has checked the counts against its limits, because a run can name any count.</para>
    /// <para>Expected outcome: Every step of every run, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="runs">The runs.</param>
    public static ImmutableArray<TimelineStep> Unpack(ImmutableArray<TimelineRun> runs)
    {
        ImmutableArray<TimelineStep>.Builder steps = ImmutableArray.CreateBuilder<TimelineStep>();
        foreach (TimelineRun run in runs)
        {
            for (int at = 0; at < run.Count; at++)
            {
                steps.Add(run.Battle is null ? new TimelineStep(run.Turn + at, null, 0) : new TimelineStep(run.Turn, run.Battle, run.Beat + at));
            }
        }

        return steps.ToImmutable();
    }

    /// <summary>Whether a step continues a run.</summary>
    /// <remarks>
    /// <para>Purpose: The one rule of where a run ends.</para>
    /// <para>When to use: By <see cref="Pack"/>.</para>
    /// <para>Expected outcome: True for the next turn after a run of turns, or the next beat of the same battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool Follows(TimelineRun run, TimelineStep step) =>
        run.Battle is null
            ? step.Battle is null && step.Beat == 0 && step.Turn == run.Turn + run.Count
            : step.Turn == run.Turn && string.Equals(step.Battle, run.Battle, StringComparison.Ordinal) && step.Beat == run.Beat + run.Count;
}
