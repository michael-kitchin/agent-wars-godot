using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>player_hex_intel</c> table, which holds what each seat has seen of each hex.</summary>
/// <remarks>
/// <para>Purpose: Stores <see cref="SeatIntel.Hexes"/>. The state is <c>visible</c> or <c>stale</c>. A hex that has no entry has no row.</para>
/// <para>When to use: In <see cref="MatchTables.All"/> after the seats.</para>
/// <para>Expected outcome: One row for each entry of each seat.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown state.</para>
/// </remarks>
internal sealed class HexIntelTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>player_hex_intel</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "player_hex_intel";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS player_hex_intel (
          player_id TEXT NOT NULL,
          h3_index TEXT NOT NULL,
          seen_state TEXT NOT NULL CHECK (seen_state IN ('visible', 'stale', 'unexplored')),
          last_seen_turn INTEGER,
          PRIMARY KEY (player_id, h3_index)
        )
        """;

    /// <summary>Writes a row for each hex a seat has seen.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the fog of war.</para>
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
        using RowInsert insert = writer.Insert("INSERT INTO player_hex_intel (player_id, h3_index, seen_state, last_seen_turn) VALUES ($1, $2, $3, $4)", 4);
        foreach (MatchSeat seat in state.Seats)
        {
            foreach (KeyValuePair<HexCell, HexIntel> pair in seat.Intel.Hexes)
            {
                insert.Run(StoredText.Of(seat.Id), StoredText.Of(pair.Key), pair.Value.IsVisible ? "visible" : "stale", pair.Value.LastSeenTurn);
            }
        }
    }

    /// <summary>Reads the hex intel into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds <see cref="SeatIntel.Hexes"/>.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its hex intel.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        List<(SeatId Seat, HexCell Cell, HexIntel Intel)> rows = reader.Query(
            "SELECT player_id, h3_index, seen_state, last_seen_turn FROM player_hex_intel",
            row => (StoredText.ParseSeat(RowReader.Text(row, 0)), StoredText.ParseCell(RowReader.Text(row, 1)), new HexIntel(Visible(RowReader.Text(row, 2)), row.GetInt32(3))));
        foreach (IGrouping<SeatId, (SeatId Seat, HexCell Cell, HexIntel Intel)> group in rows.GroupBy(row => row.Seat))
        {
            ImmutableSortedDictionary<HexCell, HexIntel> hexes = group.ToImmutableSortedDictionary(row => row.Cell, row => row.Intel);
            state = state.WithSeat(group.Key, own => own with { Intel = own.Intel with { Hexes = hexes } });
        }

        return state;
    }

    /// <summary>Reads the seen state of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the text into a flag.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: True for <c>visible</c>, false for <c>stale</c>.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is another one.</exception>
    /// <param name="text">The stored text.</param>
    private static bool Visible(string text) => text switch
    {
        "visible" => true,
        "stale" => false,
        _ => throw new MatchStorageException($"The match file holds an unknown seen state value '{text}'."),
    };
}
