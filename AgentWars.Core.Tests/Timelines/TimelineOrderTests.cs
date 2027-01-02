using System.Collections.Immutable;
using AgentWars.Core.Timelines;

namespace AgentWars.Core.Tests.Timelines;

/// <summary>Tests the order of the playback timeline and the runs that carry it.</summary>
/// <remarks>
/// <para>Purpose: Proves that battles stand where they came on screen, that every step counts once and that a list of runs gives the list back.</para>
/// <para>When to use: Run it after a change to the order or the runs.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TimelineOrderTests
{
    /// <summary>Makes the mark of a turn's frame.</summary>
    private static TimelineMark Turn(int turn, long sequence) => new(new TimelineStep(turn, null, 0), sequence);

    /// <summary>Makes the mark of a beat's frame.</summary>
    private static TimelineMark Beat(int turn, string battle, int beat, long sequence) => new(new TimelineStep(turn, battle, beat), sequence);

    /// <summary>A battle picked after Ready comes before the new turn, and a marker battle after its turn.</summary>
    [Fact]
    public void BattlesStandWhereTheyCameOnScreen()
    {
        // Turn 2 has a marker battle, and a battle picked after its Ready is written before turn 3's first frame.
        ImmutableArray<TimelineStep> steps = TimelineOrder.Of(
        [
            Turn(1, 1), Turn(2, 2), Beat(2, "a", 1, 3), Beat(2, "a", 2, 4), Turn(2, 5), Beat(3, "b", 1, 6), Turn(3, 7),
        ]);

        Assert.Equal(
            [new(1, null, 0), new(2, null, 0), new(2, "a", 1), new(2, "a", 2), new(3, "b", 1), new(3, null, 0)],
            steps);
    }

    /// <summary>Thirty turns with battles of 10 and 20 beats give 60 steps.</summary>
    [Fact]
    public void TurnsAndBeatsAddUp()
    {
        List<TimelineMark> marks = [];
        long sequence = 0;
        for (int turn = 1; turn <= 30; turn++)
        {
            marks.Add(Turn(turn, ++sequence));
            int beats = turn switch { 5 => 10, 9 => 20, _ => 0 };
            for (int beat = 1; beat <= beats; beat++)
            {
                marks.Add(Beat(turn, "b" + turn, beat, ++sequence));
            }
        }

        Assert.Equal(60, TimelineOrder.Of(marks).Length);
    }

    /// <summary>Two Ready battles in a row, two marker battles in one turn and a frame written twice each count every step once.</summary>
    [Fact]
    public void BattlesInARowKeepTheirOrderAndARewrittenFrameCountsOnce()
    {
        ImmutableArray<TimelineStep> steps = TimelineOrder.Of(
        [
            Turn(1, 1), Beat(2, "first", 1, 2), Beat(2, "second", 1, 3), Turn(2, 4),
            Beat(2, "third", 1, 5), Turn(2, 6), Beat(2, "fourth", 1, 7), Beat(2, "fourth", 1, 8), Turn(2, 9),
        ]);

        Assert.Equal([new(1, null, 0), new(2, "first", 1), new(2, "second", 1), new(2, null, 0), new(2, "third", 1), new(2, "fourth", 1)], steps);
    }

    /// <summary>A battle with a beat that has no frame keeps the other beats.</summary>
    [Fact]
    public void AMissingBeatLeavesAGap()
    {
        ImmutableArray<TimelineStep> steps = TimelineOrder.Of([Turn(1, 1), Beat(1, "a", 1, 2), Beat(1, "a", 3, 3)]);

        Assert.Equal([new(1, null, 0), new(1, "a", 1), new(1, "a", 3)], steps);
    }

    /// <summary>Runs unpack to the list that was packed, also across gaps.</summary>
    [Fact]
    public void RunsGiveTheListBack()
    {
        ImmutableArray<TimelineStep> steps =
        [
            new(1, null, 0), new(2, null, 0), new(2, "a", 1), new(2, "a", 2), new(2, "a", 4), new(3, null, 0), new(5, null, 0), new(5, "b", 1), new(5, "c", 2),
        ];

        ImmutableArray<TimelineRun> runs = TimelineRuns.Pack(steps);

        Assert.Equal(
            [new(1, null, 0, 2), new(2, "a", 1, 2), new(2, "a", 4, 1), new(3, null, 0, 1), new(5, null, 0, 1), new(5, "b", 1, 1), new(5, "c", 2, 1)],
            runs);
        Assert.Equal(steps, TimelineRuns.Unpack(runs));
    }

    /// <summary>A turn's step takes the frame from before a marker battle and the last frame without one.</summary>
    [Fact]
    public void ATurnsStepStopsBeforeItsMarkerBattle()
    {
        TimelineMark[] marks = [Beat(2, "ready", 1, 1), Turn(2, 2), Beat(2, "marker", 1, 3), Beat(2, "marker", 2, 4), Turn(2, 5), Turn(3, 6)];

        Assert.Equal(3, TimelineOrder.TurnFrameLimit(marks, 2));
        Assert.Null(TimelineOrder.TurnFrameLimit(marks, 3));
    }
}
