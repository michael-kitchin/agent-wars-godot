using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Timelines;
using AgentWars.Core.Views;
using AgentWars.Host.Recording;

namespace AgentWars.Host.Replay;

/// <summary>Builds the battle facts of the steps of a timeline.</summary>
/// <remarks>
/// <para>Purpose: Keeps what a beat and a battle's end read from the records apart from the steps' world maps.</para>
/// <para>When to use: By <see cref="ReplaySteps"/>, only for a step that is in the viewer's timeline.</para>
/// <para>Expected outcome: Every view and playback is cut with the battle's own sight rule, <see cref="BattleViews"/>.</para>
/// <para>Exceptions: <see cref="Core.Storage.MatchStorageException"/> for a record that does not read.</para>
/// </remarks>
internal static class ReplayBattleParts
{
    /// <summary>Builds the facts of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: The beat, the beat before when the viewer saw that one too, and the playback of the beat before.</para>
    /// <para>When to use: For a beat's step.</para>
    /// <para>Expected outcome: The part.</para>
    /// <para>Exceptions: <see cref="TimelineStepMissingException"/> when the viewer does not see the frame's battle.</para>
    /// </remarks>
    /// <param name="reader">The reader.</param>
    /// <param name="map">The map.</param>
    /// <param name="frame">The beat's frame.</param>
    /// <param name="step">The beat.</param>
    /// <param name="viewer">Through whose eyes.</param>
    public static BattlePart Beat(MatchRecordReader reader, GameMap map, MatchState frame, TimelineStep step, ReplayViewer viewer)
    {
        BattleView view = BattleViews.For(map, frame, viewer.Seat)?.View ?? throw new TimelineStepMissingException();
        var before = new StepKey(step.Turn, new BattleId(step.Battle!), step.Beat - 1);
        BattleView? earlier = reader.PackedFrameAt(before) is { } packed ? BattleViews.For(map, packed.Restore(map), viewer.Seat)?.View : null;
        return new BattlePart(view, earlier, Playback(reader, map, frame, before, viewer));
    }

    /// <summary>Builds the end of the battle whose last beat is a given step, if that beat ended it.</summary>
    /// <remarks>
    /// <para>Purpose: No frame shows the board after a battle's last beat, so the step that follows it carries its playback, and so does the beat itself for a timeline that stops there.</para>
    /// <para>When to use: For any step, once with the step before it in the viewer's own timeline and once with the step itself.</para>
    /// <para>Expected outcome: Null unless that step is the battle's last recorded beat, the battle has ended and that beat was resolved.</para>
    /// <para>Exceptions: <see cref="Core.Storage.MatchStorageException"/> for a record that does not read.</para>
    /// </remarks>
    /// <param name="reader">The reader.</param>
    /// <param name="map">The map.</param>
    /// <param name="marks">The marks of all frames.</param>
    /// <param name="beat">The step that may be a battle's last beat, or null.</param>
    /// <param name="viewer">Through whose eyes.</param>
    public static BattleEndPart? End(MatchRecordReader reader, GameMap map, IReadOnlyCollection<TimelineMark> marks, TimelineStep? beat, ReplayViewer viewer)
    {
        if (beat is not { Battle: { } battle } last || marks.Any(mark => mark.Step.Battle == battle && mark.Step.Beat > last.Beat))
        {
            return null;
        }

        var key = new StepKey(last.Turn, new BattleId(battle), last.Beat);
        ImmutableArray<RecordRow> events = reader.EventsOf(key);
        RecordRow? resolved = events.FirstOrDefault(row => row.Type == RecordTypes.TacticalResolution);
        // A battle that its last beat did not end is recorded as ended at the same step, once it ended.
        RecordRow? ended = events.FirstOrDefault(row => row.Type == RecordTypes.BattleEnded);
        if (resolved is null || ended is null)
        {
            return null;
        }

        MatchState frame = reader.FrameAt(key, map);
        if (frame.Battle is not { } open || BattleViews.For(map, frame, viewer.Seat)?.View is not { } view)
        {
            return null;
        }

        BeatPlayback? playback = BattleViews.PlaybackFor(map, frame, open, viewer.Seat, reader.Payload<BeatPlayback>(resolved));
        return playback is null ? null : new BattleEndPart(view, playback, reader.Payload<BattleEndedFacts>(ended).Reason);
    }

    /// <summary>Finds the playback of a beat that a viewer may see.</summary>
    /// <remarks>
    /// <para>Purpose: The live host cuts a playback with the state after the beat, and so does the replay.</para>
    /// <para>When to use: By <see cref="Beat"/>.</para>
    /// <para>Expected outcome: Null when the beat before left no resolution.</para>
    /// <para>Exceptions: <see cref="Core.Storage.MatchStorageException"/> for a payload that does not read.</para>
    /// </remarks>
    private static BeatPlayback? Playback(MatchRecordReader reader, GameMap map, MatchState after, StepKey resolved, ReplayViewer viewer)
    {
        RecordRow? row = reader.EventsOf(resolved).FirstOrDefault(record => record.Type == RecordTypes.TacticalResolution);
        return row is null || after.Battle is not { } open ? null : BattleViews.PlaybackFor(map, after, open, viewer.Seat, reader.Payload<BeatPlayback>(row));
    }
}
