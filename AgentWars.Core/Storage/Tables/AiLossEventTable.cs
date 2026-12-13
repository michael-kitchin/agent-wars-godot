using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>ai_loss_events_since_consultation</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores the units that each seat lost since its last consultation with the columns and the name of the reference.</para>
/// <para>When to use: By the list of match tables.</para>
/// <para>Expected outcome: Rows for the seats that have any, written and read in a stable order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class AiLossEventTable : IMatchTable
{
    /// <summary>The table name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table in the match file.</para>
    /// <para>When to use: By the match file code.</para>
    /// <para>Expected outcome: <c>ai_loss_events_since_consultation</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "ai_loss_events_since_consultation";

    /// <summary>The statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the columns of the reference.</para>
    /// <para>When to use: When a match file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE IF NOT EXISTS</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS ai_loss_events_since_consultation (
          player_id TEXT NOT NULL,
          turn_number INTEGER NOT NULL,
          victim_unit_id TEXT NOT NULL,
          victim_player TEXT NOT NULL,
          cause TEXT NOT NULL,
          killer_ids_json TEXT NOT NULL,
          PRIMARY KEY (player_id, turn_number, victim_unit_id)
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
        using RowInsert insert = writer.Insert("INSERT OR REPLACE INTO ai_loss_events_since_consultation (player_id, turn_number, victim_unit_id, victim_player, cause, killer_ids_json) VALUES ($1, $2, $3, $4, $5, $6)", 6);
        foreach (MatchSeat seat in state.Seats)
        {
            foreach (LossEvent loss in seat.Memory.LossEvents)
            {
                insert.Run(StoredText.Of(seat.Id), loss.TurnNumber, StoredText.Of(loss.Victim), StoredText.Of(loss.VictimOwner), MemoryText.Of(loss.Cause), StoredJson.Write(loss.Killers.Select(StoredText.Of).ToArray()));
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
        foreach (IGrouping<SeatId, (SeatId Seat, LossEvent Loss)> group in reader.Query(
            "SELECT player_id, turn_number, victim_unit_id, victim_player, cause, killer_ids_json FROM ai_loss_events_since_consultation ORDER BY rowid",
            row => (StoredText.ParseSeat(RowReader.Text(row, 0)), new LossEvent(row.GetInt32(1), StoredText.ParseUnit(RowReader.Text(row, 2)), StoredText.ParseOwner(RowReader.Text(row, 3)), MemoryText.ParseCause(RowReader.Text(row, 4)), [.. StoredJson.Read<string[]>(RowReader.Text(row, 5)).Select(StoredText.ParseUnit)]))).GroupBy(row => row.Item1))
        {
            ImmutableArray<LossEvent> losses = [.. group.Select(row => row.Loss)];
            state = state.WithSeat(group.Key, own => own with { Memory = own.Memory with { LossEvents = losses } });
        }

        return state;
    }
}
