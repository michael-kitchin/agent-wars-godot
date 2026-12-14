using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>ai_memory</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores the notes of each commander with the columns and the name of the reference.</para>
/// <para>When to use: By the list of match tables.</para>
/// <para>Expected outcome: Rows for the seats that have any, written and read in a stable order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class AiMemoryTable : IMatchTable
{
    /// <summary>The table name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table in the match file.</para>
    /// <para>When to use: By the match file code.</para>
    /// <para>Expected outcome: <c>ai_memory</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "ai_memory";

    /// <summary>The statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the columns of the reference.</para>
    /// <para>When to use: When a match file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE IF NOT EXISTS</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS ai_memory (
          player_id TEXT NOT NULL,
          key TEXT NOT NULL,
          content TEXT NOT NULL,
          tier TEXT NOT NULL DEFAULT 'stored',
          created_turn INTEGER NOT NULL,
          expires_turn INTEGER,
          recurring_interval INTEGER,
          next_trigger_turn INTEGER,
          last_triggered_turn INTEGER,
          tags TEXT NOT NULL DEFAULT '[]',
          PRIMARY KEY (player_id, key)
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
        using RowInsert insert = writer.Insert("INSERT INTO ai_memory (player_id, key, content, tier, created_turn, expires_turn, recurring_interval, next_trigger_turn, last_triggered_turn, tags) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)", 10);
        foreach (MatchSeat seat in state.Seats)
        {
            foreach (MemoryEntry entry in seat.Memory.Entries)
            {
                insert.Run(StoredText.Of(seat.Id), entry.Key, entry.Content, MemoryText.Of(entry.Tier), entry.CreatedTurn, entry.ExpiresTurn, entry.RecurringInterval, entry.NextTriggerTurn, entry.LastTriggeredTurn, StoredJson.Write(entry.Tags.IsDefault ? [] : entry.Tags));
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
        foreach (IGrouping<SeatId, (SeatId Seat, MemoryEntry Entry)> group in reader.Query(
            "SELECT player_id, key, content, tier, created_turn, expires_turn, recurring_interval, next_trigger_turn, last_triggered_turn, tags FROM ai_memory ORDER BY rowid",
            row => (StoredText.ParseSeat(RowReader.Text(row, 0)), new MemoryEntry(RowReader.Text(row, 1), RowReader.Text(row, 2), MemoryText.ParseTier(RowReader.Text(row, 3)), row.GetInt32(4))
            {
                ExpiresTurn = RowReader.OptionalInt(row, 5),
                RecurringInterval = RowReader.OptionalInt(row, 6),
                NextTriggerTurn = RowReader.OptionalInt(row, 7),
                LastTriggeredTurn = RowReader.OptionalInt(row, 8),
                Tags = StoredJson.Read<ImmutableArray<string>>(RowReader.Text(row, 9)),
            })).GroupBy(row => row.Item1))
        {
            ImmutableArray<MemoryEntry> entries = [.. group.Select(row => row.Entry)];
            state = state.WithSeat(group.Key, own => own with { Memory = own.Memory with { Entries = entries } });
        }

        return state;
    }
}
