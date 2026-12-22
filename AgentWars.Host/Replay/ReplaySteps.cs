using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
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
    public static ReplayStep Build(MatchRecordReader reader, GameMap map, int turn, ReplayViewer viewer)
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
        return new ReplayStep
        {
            Turn = turn,
            View = view,
            ViewBefore = before,
            Playback = PlaybackOf(reader, events, viewer),
            Sights = viewer.IsEverySide ? SightsOf(reader, events) : [],
            Births = UnitBirths.Of(map, state, view, new Dictionary<UnitId, MatchUnit>(), viewer.Seat),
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

    /// <summary>Finds the playback that a viewer may see in the events of a step.</summary>
    /// <remarks>
    /// <para>Purpose: A seat gets its own playback, and every side gets the full one.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Null when the step has no such row.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a payload that does not read.</para>
    /// </remarks>
    private static TurnPlayback? PlaybackOf(MatchRecordReader reader, ImmutableArray<RecordRow> events, ReplayViewer viewer)
    {
        if (viewer.Seat is { } seat)
        {
            RecordRow? own = events.FirstOrDefault(row => row.Type == RecordTypes.SeatPlayback && row.Seat == seat);
            return own is null ? null : reader.Payload<SeatPlaybackFacts>(own).Playback;
        }

        RecordRow? full = events.FirstOrDefault(row => row.Type == RecordTypes.StrategicResolution);
        return full is null ? null : reader.Payload<StrategicResolutionFacts>(full).Playback;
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
