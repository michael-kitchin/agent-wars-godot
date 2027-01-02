using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>commander_propaganda</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores the broadcasts of each commander on its strategic turns, and its broadcast on each beat of a battle as a tactical row, with the columns and the name of the reference.</para>
/// <para>When to use: By the list of match tables.</para>
/// <para>Expected outcome: Rows for the seats that have any, written and read in a stable order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CommanderPropagandaTable : IMatchTable
{
    /// <summary>The table name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table in the match file.</para>
    /// <para>When to use: By the match file code.</para>
    /// <para>Expected outcome: <c>commander_propaganda</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "commander_propaganda";

    /// <summary>The statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the columns of the reference.</para>
    /// <para>When to use: When a match file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE IF NOT EXISTS</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS commander_propaganda (
          propaganda_id INTEGER PRIMARY KEY AUTOINCREMENT,
          seat_id TEXT NOT NULL,
          scope TEXT NOT NULL CHECK (scope IN ('strategic', 'tactical')),
          turn_number INTEGER NOT NULL,
          battle_id TEXT NOT NULL DEFAULT '',
          beat_number INTEGER NOT NULL DEFAULT 0,
          body TEXT NOT NULL,
          UNIQUE (seat_id, scope, turn_number, battle_id, beat_number)
        )
        """;

    /// <summary>Writes the rows of every seat.</summary>
    /// <remarks>
    /// <para>Purpose: Saves the memory that the seats hold.</para>
    /// <para>When to use: When a turn is written.</para>
    /// <para>Expected outcome: One row for each stored item of each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="writer">The writer of the open transaction.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to write.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT OR REPLACE INTO commander_propaganda (seat_id, scope, turn_number, battle_id, beat_number, body) VALUES ($1, 'strategic', $2, '', 0, $3)", 3);
        using RowInsert beats = writer.Insert("INSERT OR REPLACE INTO commander_propaganda (seat_id, scope, turn_number, battle_id, beat_number, body) VALUES ($1, 'tactical', $2, $3, $4, $5)", 5);
        foreach (MatchSeat seat in state.Seats)
        {
            foreach (Broadcast broadcast in seat.Memory.Broadcasts)
            {
                insert.Run(StoredText.Of(seat.Id), broadcast.TurnNumber, broadcast.Body);
            }

            foreach (BattleBeatEntry entry in seat.Memory.BattleBeats)
            {
                beats.Run(StoredText.Of(seat.Id), entry.StrategicTurn, entry.Battle.Value, entry.Beat, entry.Propaganda);
            }
        }
    }

    /// <summary>Reads the rows back into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Restores the memory that the seats held.</para>
    /// <para>When to use: When a match file is read, after the seats.</para>
    /// <para>Expected outcome: The state with the seats' memory filled in. Filler that an earlier version stored as a broadcast is left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reader">The reader of the open file.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state read so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        foreach (IGrouping<SeatId, (SeatId Seat, Broadcast Broadcast)> group in reader.Query(
            "SELECT seat_id, turn_number, body FROM commander_propaganda WHERE scope = 'strategic' AND battle_id = '' ORDER BY propaganda_id",
            row => (StoredText.ParseSeat(RowReader.Text(row, 0)), new Broadcast(row.GetInt32(1), RowReader.Text(row, 2)))).GroupBy(row => row.Item1))
        {
            ImmutableArray<Broadcast> broadcasts = [.. group.Select(row => row.Broadcast).Where(broadcast => !BroadcastFiller.IsFiller(broadcast.Body))];
            state = state.WithSeat(group.Key, own => own with { Memory = own.Memory with { Broadcasts = broadcasts } });
        }

        Dictionary<(SeatId Seat, string Battle, int Beat), string> strategies = reader.Query(
            "SELECT seat_id, battle_id, turn_number, strategy_text FROM turn_notes_history WHERE scope = 'tactical' AND strategy_text IS NOT NULL",
            row => (Seat: StoredText.ParseSeat(RowReader.Text(row, 0)), Battle: RowReader.Text(row, 1), Beat: row.GetInt32(2), Strategy: RowReader.Text(row, 3)))
            .ToDictionary(row => (row.Seat, row.Battle, row.Beat), row => row.Strategy);
        foreach (IGrouping<SeatId, BattleBeatEntry> group in reader.Query(
            "SELECT seat_id, turn_number, battle_id, beat_number, body FROM commander_propaganda WHERE scope = 'tactical' ORDER BY propaganda_id",
            row => (Seat: StoredText.ParseSeat(RowReader.Text(row, 0)), Entry: ReadBeat(row, strategies))).GroupBy(row => row.Seat, row => row.Entry))
        {
            ImmutableArray<BattleBeatEntry> entries = [.. group];
            state = state.WithSeat(group.Key, own => own with { Memory = own.Memory with { BattleBeats = entries } });
        }

        return state;
    }

    /// <summary>Reads one tactical row as a beat entry, with the strategy of the same beat.</summary>
    /// <remarks>
    /// <para>Purpose: A beat's broadcast is here, and its strategy is in the tactical row of the turn notes.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The entry, with a null strategy when the notes have none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row of the query.</param>
    /// <param name="strategies">The stored strategies, by seat, battle and beat.</param>
    private static BattleBeatEntry ReadBeat(Microsoft.Data.Sqlite.SqliteDataReader row, Dictionary<(SeatId Seat, string Battle, int Beat), string> strategies)
    {
        SeatId seat = StoredText.ParseSeat(RowReader.Text(row, 0));
        string battle = RowReader.Text(row, 2);
        int beat = row.GetInt32(3);
        string body = RowReader.Text(row, 4);
        return new BattleBeatEntry(new BattleId(battle), beat, strategies.GetValueOrDefault((seat, battle, beat)), BroadcastFiller.IsFiller(body) ? string.Empty : body) { StrategicTurn = row.GetInt32(1) };
    }
}
