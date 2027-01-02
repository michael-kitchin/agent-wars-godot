using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Timelines;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Recording;

namespace AgentWars.Host.Replay;

/// <summary>Builds the steps of a replay from the records of a match file.</summary>
/// <remarks>
/// <para>Purpose: Turns a recorded turn or beat into what one viewer may see, so a client never gets more than its seat's fog allows.</para>
/// <para>When to use: On the writer's loop, through <see cref="MatchDatabase.ReadRecordsAsync"/>.</para>
/// <para>Expected outcome: Pure reads. Nothing is written and nothing is sent.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a record that does not read, and <see cref="TimelineStepMissingException"/> for a step that the viewer's timeline lacks. No message holds a path.</para>
/// </remarks>
public static class ReplaySteps
{
    /// <summary>Builds one step of the timeline for one viewer.</summary>
    /// <remarks>
    /// <para>Purpose: A turn's step shows the world map, and a beat's step the world map of the beat's own frame with the battle's board. The turn before is carried on the viewer's first step of a turn, and a battle's last beat on the step after it.</para>
    /// <para>When to use: For each step that a viewer opens.</para>
    /// <para>Expected outcome: The frame marks are read, the viewer's list is built, and only a step in it reads a frame. Reports are for a turn of every side, and births for the units shown.</para>
    /// <para>Exceptions: <see cref="TimelineStepMissingException"/> for a hidden or unknown step, and <see cref="MatchStorageException"/> for a record that does not read.</para>
    /// </remarks>
    /// <param name="reader">The reader.</param>
    /// <param name="map">The match's map.</param>
    /// <param name="step">The step to show.</param>
    /// <param name="viewer">Through whose eyes.</param>
    /// <param name="sights">Which seats saw each beat, or null for every side.</param>
    /// <param name="hasEnded">Whether the match has ended, after which every viewer reads every service record.</param>
    public static ReplayStep Build(MatchRecordReader reader, GameMap map, TimelineStep step, ReplayViewer viewer, BattleSightIndex? sights, bool hasEnded = false)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(viewer);
        ImmutableArray<TimelineMark> marks = reader.FrameMarks();
        ImmutableArray<TimelineStep> timeline = ReplayTimeline.For(marks, viewer, sights);
        int at = timeline.IndexOf(step);
        if (at < 0)
        {
            throw new TimelineStepMissingException();
        }

        GameLog.Debug("Building a step of turn {0}", step.Turn);
        bool playsTurn = !timeline.Take(at).Any(earlier => earlier.Turn == step.Turn) && marks.Any(mark => !mark.Step.IsBeat && mark.Step.Turn == step.Turn - 1);
        bool carriesTurn = !step.IsBeat || playsTurn;
        MatchState state = step.Battle is { } battle
            ? reader.FrameAt(new StepKey(step.Turn, new BattleId(battle), step.Beat), map)
            : reader.FrameAt(new StepKey(step.Turn, null, 0), map, TimelineOrder.TurnFrameLimit(marks, step.Turn) ?? long.MaxValue);
        MatchView view = ViewOf(map, state, viewer);
        var previous = new StepKey(step.Turn - 1, null, 0);
        bool hasPrevious = marks.Any(mark => !mark.Step.IsBeat && mark.Step.Turn == step.Turn - 1);
        MatchView? before = carriesTurn && hasPrevious ? ViewOf(map, reader.FrameAt(previous, map), viewer) : null;
        ImmutableArray<RecordRow> events = carriesTurn ? reader.EventsOf(previous) : [];
        StrategicResolutionFacts? resolution = viewer.IsEverySide ? ResolutionOf(reader, events) : null;
        return new ReplayStep
        {
            Step = step,
            View = view,
            ViewBefore = before,
            Playback = !carriesTurn ? null : viewer.Seat is { } seat ? PlaybackOf(reader, events, seat) : resolution?.Playback,
            Reports = step.IsBeat || resolution is null || resolution.Reports.IsDefault ? [] : resolution.Reports,
            Sights = viewer.IsEverySide && playsTurn ? SightsOf(reader, events) : [],
            Births = UnitBirths.Of(map, state, view, new Dictionary<UnitId, MatchUnit>(), viewer.Seat, hasEnded),
            PlaysTurn = playsTurn,
            Battle = step.IsBeat ? ReplayBattleParts.Beat(reader, map, state, step, viewer) : null,
            BattleEnd = ReplayBattleParts.End(reader, map, marks, at > 0 ? timeline[at - 1] : null, viewer),
            OwnBattleEnd = ReplayBattleParts.End(reader, map, marks, step, viewer),
        };
    }

    /// <summary>Projects a state for a viewer.</summary>
    /// <remarks>
    /// <para>Purpose: One place decides between a seat's fog and every side.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchView ViewOf(GameMap map, MatchState state, ReplayViewer viewer) =>
        viewer.Seat is { } seat ? MatchViewProjection.For(map, state, seat) : AllSidesView.For(map, state);

    /// <summary>Reads what the turn's resolution recorded for every seat.</summary>
    /// <remarks>
    /// <para>Purpose: A viewer of every side gets the full playback and every report from one row.</para>
    /// <para>When to use: By <see cref="Build"/>, for a viewer of every side only.</para>
    /// <para>Expected outcome: Null when the step has no such row.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a payload that does not read.</para>
    /// </remarks>
    private static StrategicResolutionFacts? ResolutionOf(MatchRecordReader reader, ImmutableArray<RecordRow> events)
    {
        RecordRow? full = events.FirstOrDefault(row => row.Type == RecordTypes.StrategicResolution);
        return full is null ? null : reader.Payload<StrategicResolutionFacts>(full);
    }

    /// <summary>Finds a seat's own playback in the events of a step.</summary>
    /// <remarks>
    /// <para>Purpose: A seat gets its own playback, while every side gets the full one.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Null when the step has no such row.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a payload that does not read.</para>
    /// </remarks>
    private static TurnPlayback? PlaybackOf(MatchRecordReader reader, ImmutableArray<RecordRow> events, SeatId seat)
    {
        RecordRow? own = events.FirstOrDefault(row => row.Type == RecordTypes.SeatPlayback && row.Seat == seat);
        return own is null ? null : reader.Payload<SeatPlaybackFacts>(own).Playback;
    }

    /// <summary>Collects the sight lines of a step.</summary>
    /// <remarks>
    /// <para>Purpose: Shows an observer who saw whom.</para>
    /// <para>When to use: By <see cref="Build"/>, for a viewer of every side.</para>
    /// <para>Expected outcome: The lines of every sight cue row.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a payload that does not read.</para>
    /// </remarks>
    private static ImmutableArray<SightBeam> SightsOf(MatchRecordReader reader, ImmutableArray<RecordRow> events) =>
        [.. events.Where(row => row.Type == RecordTypes.SightCues).SelectMany(row => reader.Payload<SightCuesFacts>(row).Beams)];
}
