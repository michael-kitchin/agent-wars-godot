using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>hexes</c> table, which holds the strategic hexes of the map.</summary>
/// <remarks>
/// <para>Purpose: Gives every unit's cell a row to point at. It is written once, when the file is created, because a map does not change.</para>
/// <para>When to use: By <see cref="MatchTables.Initialize"/>.</para>
/// <para>Expected outcome: One row for each hex of <see cref="GameMap.Hexes"/>.</para>
/// <para>Exceptions: <see cref="Microsoft.Data.Sqlite.SqliteException"/> for a database failure.</para>
/// </remarks>
internal static class HexesTable
{
    /// <summary>Gets the statement that creates the table, as the reference has it.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CreateSql = """
        CREATE TABLE IF NOT EXISTS hexes (
          h3_index TEXT PRIMARY KEY,
          terrain TEXT NOT NULL CHECK (terrain IN ('land', 'water', 'coastal', 'wetlands')),
          terrain_kind TEXT NOT NULL CHECK (terrain_kind IN ('water', 'coastal', 'wetlands', 'plains', 'forest', 'mountain', 'desert', 'arctic')),
          map_role TEXT CHECK (map_role IS NULL OR map_role IN ('member_land', 'sea', 'neutral_border'))
        )
        """;

    /// <summary>Writes a row for every hex of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Seeds the table. The passability text is <c>land</c> for every kind that is not water, coastal or wetlands, as the reference stores it.</para>
    /// <para>When to use: Once, when the file is created.</para>
    /// <para>Expected outcome: The rows.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    public static void Write(RowWriter writer, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(map);
        using RowInsert insert = writer.Insert("INSERT INTO hexes (h3_index, terrain, terrain_kind, map_role) VALUES ($1, $2, $3, $4)", 4);
        foreach (StrategicHex hex in map.Hexes.Values)
        {
            insert.Run(StoredText.Of(hex.Cell), Passability(hex.Terrain), StoredText.Of(hex.Terrain), StoredText.Of(hex.Role));
        }
    }

    /// <summary>Gives the passability text of a terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's mapping from a kind to <c>land</c>, <c>water</c>, <c>coastal</c> or <c>wetlands</c>.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: One of the four texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The terrain kind.</param>
    private static string Passability(TerrainKind kind) => kind switch
    {
        TerrainKind.Water => "water",
        TerrainKind.Coastal => "coastal",
        TerrainKind.Wetlands => "wetlands",
        _ => "land",
    };
}
