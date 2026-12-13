using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>player_unit_intel</c> table, which holds what each seat knows of other units.</summary>
/// <remarks>
/// <para>Purpose: Stores <see cref="SeatIntel.Units"/>. The state is <c>current</c> or <c>stale</c>.</para>
/// <para>When to use: In <see cref="MatchTables.All"/> after the seats.</para>
/// <para>Expected outcome: One row for each entry of each seat.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown state.</para>
/// </remarks>
internal sealed class UnitIntelTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>player_unit_intel</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "player_unit_intel";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS player_unit_intel (
          player_id TEXT NOT NULL,
          enemy_unit_id TEXT NOT NULL,
          last_known_h3_index TEXT NOT NULL,
          intel_state TEXT NOT NULL CHECK (intel_state IN ('current', 'stale')),
          last_seen_turn INTEGER NOT NULL,
          stale_until_turn INTEGER,
          enemy_player TEXT,
          PRIMARY KEY (player_id, enemy_unit_id)
        )
        """;

    /// <summary>Writes a row for each unit a seat knows of.</summary>
    /// <remarks>
    /// <para>Purpose: Stores what each seat last saw of other units.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each entry.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert(
            "INSERT INTO player_unit_intel (player_id, enemy_unit_id, last_known_h3_index, intel_state, last_seen_turn, stale_until_turn, enemy_player) VALUES ($1, $2, $3, $4, $5, $6, $7)", 7);
        foreach (MatchSeat seat in state.Seats)
        {
            foreach (KeyValuePair<UnitId, UnitIntel> pair in seat.Intel.Units)
            {
                UnitIntel intel = pair.Value;
                insert.Run(
                    StoredText.Of(seat.Id), StoredText.Of(pair.Key), StoredText.Of(intel.Cell), intel.IsCurrent ? "current" : "stale",
                    intel.LastSeenTurn, intel.StaleUntilTurn, StoredText.Of(intel.Owner));
            }
        }
    }

    /// <summary>Reads the unit intel into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds <see cref="SeatIntel.Units"/>.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its unit intel.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        List<(SeatId Seat, UnitIntel Intel)> rows = reader.Query(
            "SELECT player_id, enemy_unit_id, last_known_h3_index, intel_state, last_seen_turn, stale_until_turn, enemy_player FROM player_unit_intel",
            row => (StoredText.ParseSeat(RowReader.Text(row, 0)), new UnitIntel(
                StoredText.ParseUnit(RowReader.Text(row, 1)), StoredText.ParseOwner(RowReader.OptionalText(row, 6) ?? throw new MatchStorageException("A unit intel row has no owner.")),
                StoredText.ParseCell(RowReader.Text(row, 2)), Current(RowReader.Text(row, 3)), row.GetInt32(4), row.GetInt32(5))));
        foreach (IGrouping<SeatId, (SeatId Seat, UnitIntel Intel)> group in rows.GroupBy(row => row.Seat))
        {
            ImmutableSortedDictionary<UnitId, UnitIntel> units = group.ToImmutableSortedDictionary(row => row.Intel.Unit, row => row.Intel);
            state = state.WithSeat(group.Key, own => own with { Intel = own.Intel with { Units = units } });
        }

        return state;
    }

    /// <summary>Reads the intel state of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the text into a flag.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: True for <c>current</c>, false for <c>stale</c>.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is another one.</exception>
    /// <param name="text">The stored text.</param>
    private static bool Current(string text) => text switch
    {
        "current" => true,
        "stale" => false,
        _ => throw new MatchStorageException($"The match file holds an unknown intel state value '{text}'."),
    };
}
