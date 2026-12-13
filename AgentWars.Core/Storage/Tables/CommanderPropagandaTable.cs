using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>commander_propaganda</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores the broadcasts of each commander on its strategic turns with the columns and the name of the reference.</para>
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
        foreach (MatchSeat seat in state.Seats)
        {
            foreach (Broadcast broadcast in seat.Memory.Broadcasts)
            {
                insert.Run(StoredText.Of(seat.Id), broadcast.TurnNumber, broadcast.Body);
            }
        }
    }

    /// <summary>Reads the rows back into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Restores the memory that the seats held.</para>
    /// <para>When to use: When a match file is read, after the seats.</para>
    /// <para>Expected outcome: The state with the seats' memory filled in.</para>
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
            "SELECT seat_id, turn_number, body FROM commander_propaganda WHERE scope = 'strategic' ORDER BY propaganda_id",
            row => (StoredText.ParseSeat(RowReader.Text(row, 0)), new Broadcast(row.GetInt32(1), RowReader.Text(row, 2)))).GroupBy(row => row.Item1))
        {
            ImmutableArray<Broadcast> broadcasts = [.. group.Select(row => row.Broadcast)];
            state = state.WithSeat(group.Key, own => own with { Memory = own.Memory with { Broadcasts = broadcasts } });
        }

        return state;
    }
}
