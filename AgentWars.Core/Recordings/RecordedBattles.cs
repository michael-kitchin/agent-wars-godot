using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Timelines;
using AgentWars.Core.Views;

namespace AgentWars.Core.Recordings;

/// <summary>One battle of a recording that passed every check.</summary>
/// <remarks>
/// <para>Purpose: Holds the boards and playbacks of a battle, and the packed world maps of its beats.</para>
/// <para>When to use: In <see cref="RecordedBattles"/>.</para>
/// <para>Expected outcome: At least one beat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Packed">The battle's rows.</param>
/// <param name="Boards">The board of each beat, and after them the board of a fought-out battle's end.</param>
/// <param name="Playbacks">The playback that led from each board to the next, or null where none was recorded.</param>
/// <param name="Beats">How many beats the battle has.</param>
internal sealed record RecordedBattle(PackedBattle Packed, ImmutableArray<BattleView> Boards, ImmutableArray<BeatPlayback?> Playbacks, int Beats)
{
    /// <summary>Gets the end of the battle, or null when it was left or still open.</summary>
    /// <remarks>
    /// <para>Purpose: A fought-out battle shows the result of its last beat.</para>
    /// <para>When to use: For the step after the battle.</para>
    /// <para>Expected outcome: Null when no board follows the last beat, or no playback led to it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordedBattleEnd? End =>
        Boards.Length > Beats && Playbacks[Beats - 1] is { } playback ? new RecordedBattleEnd(Boards[Beats], playback, Boards[Beats].EndReason) : null;

    /// <summary>Gives the battle's part of one beat.</summary>
    /// <remarks>
    /// <para>Purpose: The board and what led to it.</para>
    /// <para>When to use: For a beat step.</para>
    /// <para>Expected outcome: Nothing before the first beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat, from 1.</param>
    public RecordedBattlePart Part(int beat) =>
        beat == 1 ? new RecordedBattlePart(Boards[0], null, null) : new RecordedBattlePart(Boards[beat - 1], Boards[beat - 2], Playbacks[beat - 2]);
}

/// <summary>Checks a recording's battles and puts them in order with its turns.</summary>
/// <remarks>
/// <para>Purpose: A recording is never refused because of a battle. A battle that fails any check is left out whole, and its turn shows as it did before battles were read.</para>
/// <para>When to use: Once the map of a recording is loaded.</para>
/// <para>Expected outcome: The sound battles and the order of every step.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
/// </remarks>
internal static class RecordedBattles
{
    /// <summary>Checks every battle, in parallel.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each beat once, so that a fault is found before playback.</para>
    /// <para>When to use: While the recording loads.</para>
    /// <para>Expected outcome: The battles that passed, in file order. A battle of a turn that the recording lacks is left out too.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="rows">The recording's rows.</param>
    /// <param name="names">The recording's seats.</param>
    /// <param name="map">The map.</param>
    /// <param name="token">Cancels the check.</param>
    public static ImmutableArray<RecordedBattle> Check(PackedRecording rows, RecordingNames names, GameMap map, CancellationToken token)
    {
        var turns = rows.Turns.Select(turn => turn.TurnNumber).ToHashSet();
        var checkedBattles = new RecordedBattle?[rows.Battles.Length];
        Parallel.For(0, rows.Battles.Length, new ParallelOptions { CancellationToken = token }, index =>
        {
            PackedBattle packed = rows.Battles[index];
            if (!turns.Contains(packed.Turn))
            {
                return;
            }

            try
            {
                checkedBattles[index] = Read(packed, names, map);
            }
            catch (RecordingException exception)
            {
                GameLog.Info("A battle of turn {0} of a recording was left out: {1}", packed.Turn, exception.Problem);
            }
        });
        return [.. checkedBattles.OfType<RecordedBattle>().OrderBy(battle => battle.Packed.FirstRecordId)];
    }

    /// <summary>Gives every step of a recording in the order that it was on screen.</summary>
    /// <remarks>
    /// <para>Purpose: The same rules as for a match file, with the file's row order as the place.</para>
    /// <para>When to use: After <see cref="Check"/>.</para>
    /// <para>Expected outcome: One step for each turn and each beat. A battle that was picked after Ready comes before its turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The recording's rows.</param>
    /// <param name="battles">The checked battles.</param>
    public static ImmutableArray<TimelineStep> Steps(PackedRecording rows, ImmutableArray<RecordedBattle> battles) =>
        TimelineOrder.Of(rows.Turns.SelectMany((turn, index) => Marks(turn, index == 0 ? null : rows.Turns[index - 1], battles)));

    /// <summary>Gives the snapshot that a turn's step shows when a battle follows it.</summary>
    /// <remarks>
    /// <para>Purpose: The step before a battle from a map marker shows the map that the player clicked on.</para>
    /// <para>When to use: While a turn step is read.</para>
    /// <para>Expected outcome: Null for a turn with no battle, which shows as it did before. A turn whose only battles came before it shows its newest snapshot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <param name="previous">The turn before, or null.</param>
    /// <param name="battles">The checked battles.</param>
    public static PackedRow? ShownRow(PackedTurn turn, PackedTurn? previous, ImmutableArray<RecordedBattle> battles)
    {
        ImmutableArray<RecordedBattle> own = [.. battles.Where(battle => battle.Packed.Turn == turn.TurnNumber)];
        if (own.IsEmpty)
        {
            return null;
        }

        RecordedBattle? before = PickedAfterReady(previous, own);
        RecordedBattle? next = own.FirstOrDefault(battle => battle != before && battle.Packed.FirstRecordId > turn.First.RecordId);
        if (next is null)
        {
            return turn.Newest;
        }

        return turn.BeforeBattles.Append(turn.First).Append(turn.Newest)
            .Where(row => row.RecordId < next.Packed.FirstRecordId)
            .MaxBy(row => row.RecordId) ?? turn.First;
    }

    private static IEnumerable<TimelineMark> Marks(PackedTurn turn, PackedTurn? previous, ImmutableArray<RecordedBattle> battles)
    {
        // Places are doubled, so that a battle picked after Ready fits just before its turn's first snapshot.
        yield return new TimelineMark(new TimelineStep(turn.TurnNumber, null, 0), turn.First.RecordId * 2);
        ImmutableArray<RecordedBattle> own = [.. battles.Where(battle => battle.Packed.Turn == turn.TurnNumber)];
        RecordedBattle? before = PickedAfterReady(previous, own);
        foreach (RecordedBattle battle in own)
        {
            long place = battle == before ? (turn.First.RecordId * 2) - 1 : battle.Packed.FirstRecordId * 2;
            for (int beat = 1; beat <= battle.Beats; beat++)
            {
                yield return new TimelineMark(new TimelineStep(turn.TurnNumber, battle.Packed.Id, beat), place);
            }
        }
    }

    // The result that led to a turn names the hex of the battle that was picked after Ready, which is then the turn's first battle.
    private static RecordedBattle? PickedAfterReady(PackedTurn? previous, ImmutableArray<RecordedBattle> own)
    {
        if (previous is null || own.IsEmpty)
        {
            return null;
        }

        foreach (PackedRow row in previous.Results.Reverse())
        {
            try
            {
                ResolutionRowJson result = RecordingRows.Unpack<ResolutionRowJson>(row);
                if (string.Equals(result.Kind, "strategic", StringComparison.Ordinal) && HexCell.TryParse(result.Result?.TacticalAutoStartH3Index) is { } hex)
                {
                    return own[0].Boards[0].Hex == hex ? own[0] : null;
                }
            }
            catch (RecordingException exception)
            {
                GameLog.Info("A recorded result cannot be read: {0}", exception.Problem);
            }
        }

        return null;
    }

    private static RecordedBattle Read(PackedBattle packed, RecordingNames names, GameMap map)
    {
        int frames = packed.Snapshots.Count;
        if (packed.Snapshots.Keys.Last() != frames)
        {
            // A gap, or a battle that was loaded half-way and so does not start at its first beat.
            throw RecordingNames.Damaged();
        }

        ImmutableArray<BattleView> boards = [.. packed.Snapshots.Select(pair => Board(packed, pair.Key, pair.Value, names, map))];
        ImmutableArray<BeatPlayback?> playbacks =
        [
            .. Enumerable.Range(1, frames - 1).Select(beat => packed.Results.TryGetValue(beat, out PackedRow? row) ? Playback(row, boards[beat - 1], names, map) : null),
        ];
        BattleView last = boards[^1];
        bool ended = frames > 1 && (last.EndReason is not null || last.Units.All(unit => unit.Owner != last.Lead) || last.Units.All(unit => unit.Owner == last.Lead));
        return new RecordedBattle(packed, boards, playbacks, ended ? frames - 1 : frames);
    }

    private static BattleView Board(PackedBattle packed, int beat, PackedRow row, RecordingNames names, GameMap map)
    {
        BattleSessionJson session = RecordingRows.Unpack<BattleSnapshotRowJson>(row).Snapshot?.TacticalBattleSession ?? throw RecordingNames.Damaged();
        if (!string.Equals(session.BattleId, packed.Id, StringComparison.Ordinal) || session.TacticalTurnNumber != beat || session.StrategicTurnNumber != packed.Turn)
        {
            throw RecordingNames.Damaged();
        }

        // The world map of the beat is built once here, so that a fault in it is found now and not during playback.
        SnapshotViews.Build(RecordingRows.Unpack<SnapshotRowJson>(row).Snapshot ?? throw RecordingNames.Damaged(), packed.Turn, map);
        return RecordedBattleViews.Build(session, names, map);
    }

    private static BeatPlayback Playback(PackedRow row, BattleView before, RecordingNames names, GameMap map)
    {
        BeatRowJson result = RecordingRows.Unpack<BeatRowJson>(row);
        BeatPlaybackJson playback = (string.Equals(result.Kind, "tactical", StringComparison.Ordinal) ? result.Result?.TacticalResolutionPlayback : null)
            ?? throw RecordingNames.Damaged();
        return RecordedBeatPlaybacks.Build(playback, before, names, map);
    }
}
