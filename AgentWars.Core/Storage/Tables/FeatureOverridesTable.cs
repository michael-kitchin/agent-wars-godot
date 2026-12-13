using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>res_t_feature_overrides</c> table, which holds the tactical cells that have, or had, a city, airport or seaport.</summary>
/// <remarks>
/// <para>Purpose: Writes one row for each such cell of the map, as the reference seeds it, with <c>is_fortified</c> from <see cref="MatchState.FortifiedCells"/>. A damaged cell has <c>is_rubble</c> and only the features it still has, from <see cref="MatchState.Rubble"/>. A map has up to about 8,000 such cells, and finding them takes a few milliseconds. Only the fortified and the damaged cells are read back.</para>
/// <para>When to use: In <see cref="MatchTables.All"/>.</para>
/// <para>Expected outcome: A fortified cell is urban and not rubble, which the table's check demands.</para>
/// <para>Exceptions: <see cref="Microsoft.Data.Sqlite.SqliteException"/> for a fortified cell that is not urban.</para>
/// </remarks>
internal sealed class FeatureOverridesTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>res_t_feature_overrides</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "res_t_feature_overrides";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS res_t_feature_overrides (
          h3_index TEXT PRIMARY KEY,
          parent_h3_index TEXT NOT NULL,
          terrain_kind TEXT NOT NULL,
          is_urban INTEGER NOT NULL DEFAULT 0,
          is_airport INTEGER NOT NULL DEFAULT 0,
          is_seaport INTEGER NOT NULL DEFAULT 0,
          is_rubble INTEGER NOT NULL DEFAULT 0,
          is_fortified INTEGER NOT NULL DEFAULT 0,
          CHECK (is_fortified IN (0, 1) AND (is_fortified = 0 OR (is_urban = 1 AND is_rubble = 0)))
        )
        """;

    /// <summary>Writes a row for each tactical cell with a feature.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the features each cell still has, and which cells are damaged or fortified.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each cell.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        HashSet<HexCell> fortified = [.. state.FortifiedCells.Values.SelectMany(cells => cells)];
        using RowInsert insert = writer.Insert(
            "INSERT INTO res_t_feature_overrides (h3_index, parent_h3_index, terrain_kind, is_urban, is_airport, is_seaport, is_rubble, is_fortified) VALUES ($1, $2, $3, $4, $5, $6, $7, $8)", 8);
        foreach (KeyValuePair<HexCell, TacticalCell> pair in map.TacticalCells.Where(pair => pair.Value.IsUrban || pair.Value.IsAirport || pair.Value.IsSeaport).OrderBy(pair => pair.Key))
        {
            TacticalFeatures features = CellFeatures.Now(map, state, pair.Key);
            insert.Run(
                StoredText.Of(pair.Key), StoredText.Of(map.Profile.Resolutions.StrategicParentOf(pair.Key)), StoredText.Of(pair.Value.Terrain),
                features.IsUrban ? 1 : 0, features.IsAirport ? 1 : 0, features.IsSeaport ? 1 : 0, state.Rubble.ContainsKey(pair.Key) ? 1 : 0, fortified.Contains(pair.Key) ? 1 : 0);
        }
    }

    /// <summary>Reads the fortified and the damaged cells into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds <see cref="MatchState.FortifiedCells"/> and <see cref="MatchState.Rubble"/>.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its fortified and damaged cells.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        List<(HexCell Parent, HexCell Cell)> rows = reader.Query(
            "SELECT parent_h3_index, h3_index FROM res_t_feature_overrides WHERE is_fortified = 1",
            row => (StoredText.ParseCell(RowReader.Text(row, 0)), StoredText.ParseCell(RowReader.Text(row, 1))));
        ImmutableSortedDictionary<HexCell, ImmutableSortedSet<HexCell>> fortified = rows
            .GroupBy(row => row.Parent)
            .ToImmutableSortedDictionary(group => group.Key, group => group.Select(row => row.Cell).ToImmutableSortedSet());
        ImmutableSortedDictionary<HexCell, TacticalFeatures> rubble = reader
            .Query(
                "SELECT h3_index, is_urban, is_airport, is_seaport FROM res_t_feature_overrides WHERE is_rubble = 1",
                row => KeyValuePair.Create(StoredText.ParseCell(RowReader.Text(row, 0)), new TacticalFeatures(row.GetInt32(1) == 1, row.GetInt32(2) == 1, row.GetInt32(3) == 1)))
            .ToImmutableSortedDictionary();
        return state with { FortifiedCells = fortified, Rubble = rubble };
    }
}
