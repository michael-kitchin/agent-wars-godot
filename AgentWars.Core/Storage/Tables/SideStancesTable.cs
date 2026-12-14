using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The table of stances.</summary>
/// <remarks>
/// <para>Purpose: Stores <see cref="MatchDiplomacy.Stances"/> in the reference's <c>side_stances</c> table, with its checks on the stance word and on the two scores.</para>
/// <para>When to use: Listed in <see cref="MatchTables.All"/>.</para>
/// <para>Expected outcome: The stances come back sorted by side and then by the side they are toward.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SideStancesTable : IMatchTable
{
    /// <summary>The table name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table for the writer and the reader.</para>
    /// <para>When to use: By the base interface.</para>
    /// <para>Expected outcome: The text <c>side_stances</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "side_stances";

    /// <summary>The statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's columns and checks.</para>
    /// <para>When to use: When a match file is created.</para>
    /// <para>Expected outcome: A table keyed by the two sides, with scores from 0 to 4 or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => $"""
        CREATE TABLE IF NOT EXISTS side_stances (
          seat_id TEXT NOT NULL,
          toward_seat_id TEXT NOT NULL,
          stance TEXT NOT NULL CHECK (stance IN ('hostile', 'wary', 'neutral', 'cordial', 'friendly')),
          reason TEXT NOT NULL,
          updated_turn INTEGER NOT NULL,
          trust INTEGER CHECK (trust IS NULL OR trust BETWEEN 0 AND {RelationshipScores.Max}),
          threat INTEGER CHECK (threat IS NULL OR threat BETWEEN 0 AND {RelationshipScores.Max}),
          PRIMARY KEY (seat_id, toward_seat_id),
          CHECK (seat_id <> toward_seat_id)
        )
        """;

    /// <summary>Writes the stances.</summary>
    /// <remarks>
    /// <para>Purpose: Stores one row for each stance.</para>
    /// <para>When to use: When a turn is written.</para>
    /// <para>Expected outcome: One row for each stance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="writer">The row writer.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to write.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO side_stances (seat_id, toward_seat_id, stance, reason, updated_turn, trust, threat) VALUES ($1, $2, $3, $4, $5, $6, $7)", 7);
        foreach (SideStance stance in state.Diplomacy.Stances)
        {
            insert.Run(StoredText.Of(stance.Seat), StoredText.Of(stance.Toward), StanceNames.Of(stance.Stance), stance.Reason, stance.TurnNumber, stance.Trust, stance.Threat);
        }
    }

    /// <summary>Reads the stances.</summary>
    /// <remarks>
    /// <para>Purpose: Restores them sorted by side and then by the side they are toward.</para>
    /// <para>When to use: When a match file is read.</para>
    /// <para>Expected outcome: The state with its stances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reader">The row reader.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    /// <exception cref="MatchStorageException">A stance word is unknown.</exception>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        ImmutableArray<SideStance> stances = [.. reader.Query(
            "SELECT seat_id, toward_seat_id, stance, reason, updated_turn, trust, threat FROM side_stances",
            row => new SideStance(
                StoredText.ParseSeat(RowReader.Text(row, 0)),
                StoredText.ParseSeat(RowReader.Text(row, 1)),
                StanceNames.TryParse(RowReader.Text(row, 2)) ?? throw new MatchStorageException($"The match file holds an unknown stance '{RowReader.Text(row, 2)}'."),
                RowReader.Text(row, 3),
                row.GetInt32(4))
            {
                Trust = RowReader.OptionalInt(row, 5),
                Threat = RowReader.OptionalInt(row, 6),
            })
            .OrderBy(stance => stance.Seat.Number)
            .ThenBy(stance => stance.Toward.Number)];
        return state with { Diplomacy = state.Diplomacy with { Stances = stances } };
    }
}
