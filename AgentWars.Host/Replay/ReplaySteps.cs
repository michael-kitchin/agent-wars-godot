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
/// <para>Purpose: Turns a recorded turn into what one viewer may see, so a client never gets more than its seat's fog allows.</para>
/// <para>When to use: On the writer's loop, through <see cref="MatchDatabase.ReadRecordsAsync"/>.</para>
/// <para>Expected outcome: Pure reads. Nothing is written and nothing is sent.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a turn that is not recorded or a record that does not read. No message holds a path.</para>
/// </remarks>
public static class ReplaySteps
{
    /// <summary>Lists the turns that a replay can show.</summary>
    /// <remarks>
    /// <para>Purpose: The turns of the slider.</para>
    /// <para>When to use: When a replay opens.</para>
    /// <para>Expected outcome: The strategic turns that have a frame, oldest first.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a key that does not read.</para>
    /// </remarks>
    /// <param name="reader">The reader.</param>
    public static ImmutableArray<int> Turns(MatchRecordReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.StrategicTurns();
    }

    /// <summary>Builds the step of one turn for one viewer.</summary>
    /// <remarks>
    /// <para>Purpose: Projects the frames of the turn and the one before through the viewer's eyes, with the playback that led to the turn.</para>
    /// <para>When to use: For each step a viewer opens.</para>
    /// <para>Expected outcome: The views from the frames <c>s{turn}</c> and <c>s{turn-1}</c>, the playback from the events of <c>s{turn-1}</c>, the sight lines for a viewer of every side only, and the births of the units shown.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when the turn is not one of <see cref="Turns"/>, or a record does not read.</para>
    /// </remarks>
    /// <param name="reader">The reader.</param>
    /// <param name="map">The match's map.</param>
    /// <param name="turn">The turn to show.</param>
    /// <param name="viewer">Through whose eyes.</param>
    /// <param name="hasEnded">Whether the match has ended, after which every viewer reads every service record.</param>
    public static ReplayStep Build(MatchRecordReader reader, GameMap map, int turn, ReplayViewer viewer, bool hasEnded = false)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(viewer);
        GameLog.Debug("Building the replay step of turn {0}", turn);
        ImmutableArray<int> turns = reader.StrategicTurns();
        if (!turns.Contains(turn))
        {
            throw new MatchStorageException("The match file holds no replay step for that turn.");
        }

        MatchState state = reader.FrameAt(new StepKey(turn, null, 0), map);
        MatchView view = ViewOf(map, state, viewer);
        MatchView? before = turns.Contains(turn - 1) ? ViewOf(map, reader.FrameAt(new StepKey(turn - 1, null, 0), map), viewer) : null;
        var previous = new StepKey(turn - 1, null, 0);
        ImmutableArray<RecordRow> events = reader.EventsOf(previous);
        StrategicResolutionFacts? resolution = viewer.IsEverySide ? ResolutionOf(reader, events) : null;
        return new ReplayStep
        {
            Step = new TimelineStep(turn, null, 0),
            PlaysTurn = before is not null,
            View = view,
            ViewBefore = before,
            Playback = viewer.Seat is { } seat ? PlaybackOf(reader, events, seat) : resolution?.Playback,
            Reports = resolution is null || resolution.Reports.IsDefault ? [] : resolution.Reports,
            Sights = viewer.IsEverySide ? SightsOf(reader, events) : [],
            Births = UnitBirths.Of(map, state, view, new Dictionary<UnitId, MatchUnit>(), viewer.Seat, hasEnded),
        };
    }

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
        };
    }

    /// <summary>Lists the beats of a battle that a replay can show.</summary>
    /// <remarks>
    /// <para>Purpose: The beats of the beat replay's slider.</para>
    /// <para>When to use: When a beat replay opens.</para>
    /// <para>Expected outcome: The beat of each recorded frame, lowest first. Beats are numbered from 1, so a battle that played two beats lists 1, 2 and 3, and the last is the beat on screen. A beat played while a planning base was held left no frame of its own, so the list can have gaps, stop short or be empty.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a key that does not read.</para>
    /// </remarks>
    /// <param name="reader">The reader.</param>
    /// <param name="battle">The battle.</param>
    public static ImmutableArray<int> Beats(MatchRecordReader reader, BattleId battle)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return [.. reader.BattleSteps(battle).Select(key => key.Beat)];
    }

    /// <summary>Builds the step of one beat of a battle for one viewer.</summary>
    /// <remarks>
    /// <para>Purpose: Projects the frames of the beat and the one before through the battle's own sight rule, with the playback that led to the beat.</para>
    /// <para>When to use: For each beat step a viewer opens.</para>
    /// <para>Expected outcome: The view from the frame <c>t{beat}</c>, the view before from the frame <c>t{beat-1}</c> when it is recorded, and the playback from the <c>tactical_resolution</c> of <c>t{beat-1}</c>, projected with the state after the beat as the live host does. The view is null for a viewer who sees only the battle's notice.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when the beat is not one of <see cref="Beats"/>, or a record does not read.</para>
    /// </remarks>
    /// <param name="reader">The reader.</param>
    /// <param name="map">The match's map.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="beat">The beat to show.</param>
    /// <param name="viewer">Through whose eyes.</param>
    public static ReplayBeat BuildBeat(MatchRecordReader reader, GameMap map, BattleId battle, int beat, ReplayViewer viewer)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(viewer);
        GameLog.Debug("Building the replay step of beat {0}", beat);
        ImmutableArray<StepKey> keys = reader.BattleSteps(battle);
        int at = keys.Select((candidate, index) => (candidate, index)).Where(pair => pair.candidate.Beat == beat).Select(pair => pair.index).DefaultIfEmpty(-1).First();
        if (at < 0)
        {
            throw new MatchStorageException("The match file holds no replay step for that beat.");
        }

        StepKey key = keys[at];
        MatchState after = reader.FrameAt(key, map);
        BattleView? view = BattleViews.For(map, after, viewer.Seat)?.View;
        BattleView? before = null;
        if (at > 0 && keys[at - 1].Beat == beat - 1)
        {
            before = BattleViews.For(map, reader.FrameAt(keys[at - 1], map), viewer.Seat)?.View;
        }

        return new ReplayBeat { Beat = beat, View = view, ViewBefore = before, Playback = BeatPlaybackOf(reader, map, after, new StepKey(key.Turn, battle, beat - 1), viewer) };
    }

    /// <summary>Finds the playback of the beat before a frame that a viewer may see.</summary>
    /// <remarks>
    /// <para>Purpose: The live host cuts a playback with the state after the beat, and so does the replay.</para>
    /// <para>When to use: By <see cref="BuildBeat"/>.</para>
    /// <para>Expected outcome: Null when the step has no such row, or when no battle is open in the state.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a payload that does not read.</para>
    /// </remarks>
    private static BeatPlayback? BeatPlaybackOf(MatchRecordReader reader, GameMap map, MatchState after, StepKey resolved, ReplayViewer viewer)
    {
        RecordRow? row = reader.EventsOf(resolved).FirstOrDefault(record => record.Type == RecordTypes.TacticalResolution);
        return row is null || after.Battle is not { } open ? null : BattleViews.PlaybackFor(map, after, open, viewer.Seat, reader.Payload<BeatPlayback>(row));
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
