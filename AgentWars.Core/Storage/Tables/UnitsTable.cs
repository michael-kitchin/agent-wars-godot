using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>units</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores every unit with its owner, cell, birth place and flags, in the order of <see cref="MatchState.Units"/>, which matters.</para>
/// <para>When to use: In <see cref="MatchTables.All"/> after the settings, because it also reads the <c>unit_origin_details</c> key, which holds what the <c>birth_*</c> columns cannot undo.</para>
/// <para>Expected outcome: Rows in unit order, read back with <c>ORDER BY rowid</c>.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a value that cannot be read.</para>
/// </remarks>
internal sealed class UnitsTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>units</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "units";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS units (
          id TEXT PRIMARY KEY,
          player TEXT NOT NULL,
          unit_type TEXT NOT NULL CHECK (unit_type IN ('infantry', 'armor', 'naval', 'air', 'missile')),
          display_order INTEGER,
          h3_index TEXT NOT NULL,
          birth_h3_index TEXT,
          birth_res_t_h3_index TEXT,
          birth_terrain_kind TEXT,
          birth_is_urban INTEGER,
          birth_country_name TEXT,
          birth_country_code TEXT,
          birth_area_id TEXT,
          birth_area_name TEXT,
          formed_turn INTEGER NOT NULL DEFAULT 1,
          is_mercenary INTEGER NOT NULL DEFAULT 0,
          steps_lost INTEGER NOT NULL DEFAULT 0 CHECK (steps_lost >= 0),
          CHECK (is_mercenary IN (0, 1) AND (is_mercenary = 0 OR (player <> 'neutral' AND unit_type <> 'missile'))),
          FOREIGN KEY (h3_index) REFERENCES hexes(h3_index)
        )
        """;

    /// <summary>Writes a row for each unit.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the units in their order.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each unit.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">A cell is not on the map.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert(
            "INSERT INTO units (id, player, unit_type, display_order, h3_index, birth_h3_index, birth_res_t_h3_index, birth_terrain_kind, birth_is_urban, "
            + "birth_country_name, birth_country_code, birth_area_id, birth_area_name, formed_turn, is_mercenary, steps_lost) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16)", 16);
        foreach (MatchUnit unit in state.Units)
        {
            UnitOrigin origin = unit.Origin;
            insert.Run(
                StoredText.Of(unit.Id), StoredText.Of(unit.Owner), StoredText.Of(unit.Type), unit.DisplayOrder, StoredText.Of(unit.Cell),
                StoredText.Of(origin.StrategicCell), origin.TacticalCell is { } tactical ? StoredText.Of(tactical) : null, StoredText.Of(origin.Terrain), origin.IsUrban ? 1 : 0,
                origin.CountryName, origin.CountryCode, origin.AreaId, origin.AreaName, unit.FormedTurn, unit.IsMercenary ? 1 : 0, unit.StepsLost);
        }
    }

    /// <summary>Reads the units into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds each unit, with its country and area from the details key.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its units, in their order.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        IReadOnlyDictionary<string, OriginDetail> details = OriginDetailConfig.ReadDetails(reader);
        List<MatchUnit> units = reader.Query(
            "SELECT id, player, display_order, h3_index, birth_h3_index, birth_res_t_h3_index, birth_terrain_kind, birth_is_urban, formed_turn, is_mercenary, steps_lost FROM units ORDER BY rowid",
            row =>
            {
                UnitId id = StoredText.ParseUnit(RowReader.Text(row, 0));
                details.TryGetValue(RowReader.Text(row, 0), out OriginDetail? detail);
                var origin = new UnitOrigin(
                    StoredText.ParseCell(RowReader.Text(row, 4)), RowReader.OptionalText(row, 5) is { } tactical ? StoredText.ParseCell(tactical) : null,
                    StoredText.ParseTerrain(RowReader.Text(row, 6)), row.GetInt32(7) == 1) { Country = detail?.Country, Area = detail?.Area };
                return new MatchUnit(id, StoredText.ParseOwner(RowReader.Text(row, 1)), StoredText.ParseCell(RowReader.Text(row, 3)), origin, row.GetInt32(2))
                {
                    FormedTurn = row.GetInt32(8),
                    IsMercenary = row.GetInt32(9) == 1,
                    StepsLost = row.GetInt32(10),
                };
            });
        return state with { Units = [.. units] };
    }
}
