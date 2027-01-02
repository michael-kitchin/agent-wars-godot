using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Timelines;
using AgentWars.Core.Views;

namespace AgentWars.Core.Recordings;

/// <summary>An Electron recording that is open for replay.</summary>
/// <remarks>
/// <para>Purpose: Holds the packed rows of every recorded turn in memory, after the file is closed, and unpacks a turn only when it is asked for. The map ID and the turn numbers are known at once, so the client can check the map before it loads it.</para>
/// <para>When to use: Open it on a worker, check the map, then read turns on any thread.</para>
/// <para>Expected outcome: Immutable. <see cref="WithBattles"/> gives a new recording with the battles in its steps, and <see cref="ReadStep"/> and <see cref="ReadTurn"/> may run on any thread at the same time as another.</para>
/// <para>Exceptions: <see cref="RecordingException"/> for every refusal, with a sentence that never holds a text of the file.</para>
/// </remarks>
public sealed class MatchRecording
{
    /// <summary>The rows of the file, still packed.</summary>
    /// <remarks>
    /// <para>Purpose: The source of every turn.</para>
    /// <para>When to use: By <see cref="ReadTurn"/>.</para>
    /// <para>Expected outcome: Never changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly PackedRecording _rows;

    /// <summary>The newest snapshot of the last turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the map ID and checks the map without a second unpacking.</para>
    /// <para>When to use: By <see cref="CheckMap"/>.</para>
    /// <para>Expected outcome: Never changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SnapshotJson _lastSnapshot;

    /// <summary>Wraps the rows and the last snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what <see cref="Open"/> found.</para>
    /// <para>When to use: By <see cref="Open"/>.</para>
    /// <para>Expected outcome: A ready recording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The packed rows.</param>
    /// <param name="lastSnapshot">The newest snapshot of the last turn.</param>
    /// <param name="mapId">The ID of the map, which the catalog knows.</param>
    /// <param name="charts">The statistics and relations of the recording.</param>
    /// <param name="commanders">The commanders of the AI seats.</param>
    private MatchRecording(PackedRecording rows, SnapshotJson lastSnapshot, string mapId, RecordingCharts charts, ImmutableArray<RecordedCommander> commanders)
    {
        _rows = rows;
        _lastSnapshot = lastSnapshot;
        Charts = charts;
        Commanders = commanders;
        MapId = mapId;
        Turns = [.. rows.Turns.Select(turn => turn.TurnNumber)];
        Steps = [.. Turns.Select(turn => new TimelineStep(turn, null, 0))];
    }

    /// <summary>Gets the battles that passed their checks.</summary>
    /// <remarks>
    /// <para>Purpose: The boards of the beat steps.</para>
    /// <para>When to use: By <see cref="ReadStep"/>.</para>
    /// <para>Expected outcome: Empty before <see cref="WithBattles"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableArray<RecordedBattle> Battles { get; init; } = [];

    /// <summary>Gets every step in order: the turns, and after <see cref="WithBattles"/> the beats of the battles among them.</summary>
    /// <remarks>
    /// <para>Purpose: The playback timeline.</para>
    /// <para>When to use: After <see cref="WithBattles"/>.</para>
    /// <para>Expected outcome: One entry for each turn and beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TimelineStep> Steps { get; private init; }

    /// <summary>Gets the ID of the map that the match was played on.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client find out whether the map is installed.</para>
    /// <para>When to use: After <see cref="Open"/>, before any map is loaded.</para>
    /// <para>Expected outcome: An ID of the map catalog. A recording without a map ID is <c>global</c>, as in the Electron game.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string MapId { get; }

    /// <summary>Gets the statistics and relations that the recording holds.</summary>
    /// <remarks>
    /// <para>Purpose: The charts dialog draws a recording from them. They are facts only: no agreement term, reason, message, prompt or reply is read.</para>
    /// <para>When to use: After <see cref="Open"/>, when the replay builds a charts snapshot.</para>
    /// <para>Expected outcome: Empty histories when the recording has no chart rows or all of them are damaged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordingCharts Charts { get; }

    /// <summary>Gets the commanders of the AI seats of the last turn.</summary>
    /// <remarks>
    /// <para>Purpose: The replay's standings print each AI seat's model, effort, consultations, thinking time and cost. Only these facts are read, never a key flag, prompt, reply, message or path.</para>
    /// <para>When to use: After <see cref="Open"/>, when the replay shows the result of a finished match.</para>
    /// <para>Expected outcome: One entry for each AI seat that has a commander object, and none for a recording that holds no such fields. A bad number counts as 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RecordedCommander> Commanders { get; }

    /// <summary>Gets the turn numbers of the recorded steps, oldest first.</summary>
    /// <remarks>
    /// <para>Purpose: One step for each recorded strategic turn.</para>
    /// <para>When to use: To size the slider and the step rules.</para>
    /// <para>Expected outcome: At least one number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<int> Turns { get; }

    /// <summary>Opens a recording and reads its rows into memory.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the rows with <see cref="RecordingRows.Read"/>, which closes the file, and unpacks only the newest snapshot of the last turn.</para>
    /// <para>When to use: On a worker thread.</para>
    /// <para>Expected outcome: An open recording whose map the port knows.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The file is refused, or the map is not one that the port knows.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    /// <param name="path">The path of the recording, which is never logged.</param>
    /// <param name="token">Ends the read.</param>
    public static MatchRecording Open(string path, CancellationToken token)
    {
        PackedRecording rows = RecordingRows.Read(path, token);
        PackedTurn last = rows.Turns[^1];
        SnapshotJson snapshot = RecordingRows.Unpack<SnapshotRowJson>(last.Newest).Snapshot ?? throw RecordingNames.Damaged();
        if (snapshot.TurnNumber != last.TurnNumber)
        {
            throw RecordingNames.Damaged();
        }

        string mapId = snapshot.GameMap?.Id ?? MapCatalog.GlobalId;
        if (!MapCatalog.Exists(mapId))
        {
            GameLog.Info("A recording needs a map that the port does not know");
            throw new RecordingException(RecordingProblem.MapNotInstalled);
        }

        GameLog.Info("Opened a recording of {0} turns on the map {1}", rows.Turns.Length, mapId);
        RecordingNames names = RecordingNames.From(snapshot.Seats);
        RecordingCharts charts = RecordingCharts.Read(rows.ChartRows, names);
        return new MatchRecording(rows with { ChartRows = [] }, snapshot, mapId, charts, RecordedCommanders.Read(names));
    }

    /// <summary>Checks that the loaded map fits the recording.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the view of the last turn against the map, which refuses a controlled hex, a unit or a home that the map lacks.</para>
    /// <para>When to use: Once, after the map is loaded.</para>
    /// <para>Expected outcome: Returns when the map fits.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The map differs, or the last turn is damaged.</exception>
    /// <param name="map">The loaded map.</param>
    public void CheckMap(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        SnapshotViews.Build(_lastSnapshot, _rows.Turns[^1].TurnNumber, map);
    }

    /// <summary>Builds the newest view of the match, which holds the result of a finished one.</summary>
    /// <remarks>
    /// <para>Purpose: The last step can be a beat of a battle, and the view around a beat was written before the match ended.</para>
    /// <para>When to use: On a worker, after <see cref="CheckMap"/>, for the result panel.</para>
    /// <para>Expected outcome: The view of the last snapshot, with its result when the match ended.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <exception cref="RecordingException">The snapshot does not fit the map or cannot be read.</exception>
    public MatchView FinalView(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return SnapshotViews.Build(_lastSnapshot, _rows.Turns[^1].TurnNumber, map).View;
    }

    /// <summary>Checks the recording's battles against the map and puts them among the turns.</summary>
    /// <remarks>
    /// <para>Purpose: A battle can only be checked once the map is loaded.</para>
    /// <para>When to use: On the loading worker, after <see cref="CheckMap"/>.</para>
    /// <para>Expected outcome: A new recording whose <see cref="Steps"/> hold every sound battle. A battle that fails a check is left out, and nothing else changes.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="map">The recording's map.</param>
    /// <param name="token">Cancels the check.</param>
    public MatchRecording WithBattles(GameMap map, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(map);
        ImmutableArray<RecordedBattle> battles = RecordedBattles.Check(_rows, RecordingNames.From(_lastSnapshot.Seats), map, token);
        var whole = new MatchRecording(_rows, _lastSnapshot, MapId, Charts, Commanders) { Battles = battles, Steps = RecordedBattles.Steps(_rows, battles) };
        GameLog.Info("A recording has {0} battles and {1} steps", battles.Length, whole.Steps.Length);
        return whole;
    }

    /// <summary>Reads one step of <see cref="Steps"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the world map and, for a beat, the battle's board and what led to it.</para>
    /// <para>When to use: On a worker, for the step that is shown.</para>
    /// <para>Expected outcome: The step. The turn before is read with the first step of a turn, and a fought-out battle's end with the step after it.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a step that the recording lacks, and <see cref="RecordingException"/> when the step cannot be read.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <param name="map">The recording's map.</param>
    public RecordingStep ReadStep(TimelineStep step, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        int at = Steps.IndexOf(step);
        ArgumentOutOfRangeException.ThrowIfNegative(at, nameof(step));
        int index = Turns.IndexOf(step.Turn);
        bool playsTurn = index > 0 && !Steps.Take(at).Any(earlier => earlier.Turn == step.Turn);
        RecordedBattle? battle = Battles.FirstOrDefault(row => string.Equals(row.Packed.Id, step.Battle, StringComparison.Ordinal));
        PackedTurn turn = _rows.Turns[index];
        PackedRow shown = battle is not null
            ? battle.Packed.Snapshots[step.Beat]
            : RecordedBattles.ShownRow(turn, index == 0 ? null : _rows.Turns[index - 1], Battles) ?? (index == _rows.Turns.Length - 1 ? turn.Newest : turn.First);
        TimelineStep? earlier = at > 0 ? Steps[at - 1] : null;
        RecordedBattle? ended = Battles.FirstOrDefault(row => string.Equals(row.Packed.Id, earlier?.Battle, StringComparison.Ordinal));
        return new RecordingStep(step, TurnAt(index, shown, battle is null || playsTurn, map))
        {
            PlaysTurn = playsTurn,
            Battle = battle?.Part(step.Beat),
            BattleEnd = ended is not null && ended.Packed.Id != step.Battle && earlier?.Beat == ended.Beats ? ended.End : null,
            OwnBattleEnd = battle is not null && step.Beat == battle.Beats ? battle.End : null,
        };
    }

    /// <summary>Reads one step.</summary>
    /// <remarks>
    /// <para>Purpose: Unpacks the snapshot that the step shows, which is the first of its turn and for the last turn the newest, and the newest snapshot of the turn before, from which an animation starts. When the newest of the turn before cannot be read, its first is used, and when that fails too, there is no view before.</para>
    /// <para>When to use: On any thread, for a step that is shown or previewed.</para>
    /// <para>Expected outcome: The turn.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The index is not a step of the recording.</exception>
    /// <exception cref="RecordingException">The turn is damaged or does not fit the map.</exception>
    /// <param name="index">The step, counted from 0.</param>
    /// <param name="map">The loaded map.</param>
    public RecordingTurn ReadTurn(int index, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _rows.Turns.Length);
        PackedTurn turn = _rows.Turns[index];
        return TurnAt(index, index == _rows.Turns.Length - 1 ? turn.Newest : turn.First, true, map);
    }

    /// <summary>Shows one snapshot of a turn, and leads into it from the turn before when asked to.</summary>
    /// <remarks>
    /// <para>Purpose: A turn that a battle follows shows an earlier snapshot than its newest, and only the step that plays the turn has a way in.</para>
    /// <para>When to use: By <see cref="ReadTurn"/> and <see cref="ReadStep"/>.</para>
    /// <para>Expected outcome: The turn, with no view before, playback or sight lines for the first turn or when no way in is asked for.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when the shown snapshot is damaged or does not fit the map.</para>
    /// </remarks>
    private RecordingTurn TurnAt(int index, PackedRow shown, bool leadsIn, GameMap map)
    {
        PackedTurn turn = _rows.Turns[index];
        BuiltSnapshot built = Build(shown, turn.TurnNumber, map);
        if (index == 0 || !leadsIn)
        {
            return new RecordingTurn(turn.TurnNumber, built.View, null, null, []) { Mercenaries = built.Mercenaries };
        }

        PackedTurn previous = _rows.Turns[index - 1];
        BuiltSnapshot? before = Before(previous, map);
        PlaybackBundle? bundle = before is null ? null : ResolutionPlaybacks.Read(previous.Results, before, built, map);
        return new RecordingTurn(turn.TurnNumber, built.View, before?.View, bundle?.Playback, bundle?.Sights ?? [])
        {
            LostHexes = bundle?.LostHexes ?? [],
            Mercenaries = before is null ? built.Mercenaries : built.Mercenaries.Union(before.Mercenaries),
        };
    }

    /// <summary>Unpacks and builds one snapshot row.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the unpacking and the view.</para>
    /// <para>When to use: By <see cref="ReadTurn"/>.</para>
    /// <para>Expected outcome: The built snapshot.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The row is damaged or does not fit the map.</exception>
    /// <param name="row">The packed row.</param>
    /// <param name="turn">The turn number of the row.</param>
    /// <param name="map">The loaded map.</param>
    private static BuiltSnapshot Build(PackedRow row, int turn, GameMap map) =>
        SnapshotViews.Build(RecordingRows.Unpack<SnapshotRowJson>(row).Snapshot ?? throw RecordingNames.Damaged(), turn, map);

    /// <summary>Builds the view that an animation starts from.</summary>
    /// <remarks>
    /// <para>Purpose: Units lost in a battle are gone from the newest snapshot of the turn before, so the animation starts without them. A snapshot that cannot be read gives way to the first one, and then to nothing.</para>
    /// <para>When to use: By <see cref="ReadTurn"/> for every step after the first.</para>
    /// <para>Expected outcome: The built snapshot, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The rows of the turn before.</param>
    /// <param name="map">The loaded map.</param>
    private static BuiltSnapshot? Before(PackedTurn before, GameMap map)
    {
        foreach (PackedRow row in before.Newest.RecordId == before.First.RecordId ? [before.Newest] : (PackedRow[])[before.Newest, before.First])
        {
            try
            {
                return Build(row, before.TurnNumber, map);
            }
            catch (RecordingException exception)
            {
                GameLog.Info("The turn before cannot be read: {0}", exception.Problem);
            }
        }

        return null;
    }
}
