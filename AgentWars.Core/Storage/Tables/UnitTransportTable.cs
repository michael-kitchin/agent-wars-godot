using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>unit_transport_assignments</c> table, which holds the units aboard a ship or an air unit.</summary>
/// <remarks>
/// <para>Purpose: Stores <see cref="MatchUnit.Carrier"/>. The reference's column is called <c>naval_unit_id</c>, and it also holds the carriers that are air units.</para>
/// <para>When to use: In <see cref="MatchTables.All"/> after <see cref="UnitsTable"/>, because it changes units that were read.</para>
/// <para>Expected outcome: One row for each unit aboard.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a value that cannot be read, or a row of a unit that is not in the file.</para>
/// </remarks>
internal sealed class UnitTransportTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>unit_transport_assignments</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "unit_transport_assignments";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS unit_transport_assignments (
          land_unit_id TEXT PRIMARY KEY,
          naval_unit_id TEXT NOT NULL
        )
        """;

    /// <summary>Writes a row for each unit aboard.</summary>
    /// <remarks>
    /// <para>Purpose: Stores which unit carries which.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each unit with a carrier.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO unit_transport_assignments (land_unit_id, naval_unit_id) VALUES ($1, $2)", 2);
        foreach (MatchUnit unit in state.Units)
        {
            if (unit.Carrier is { } carrier)
            {
                insert.Run(StoredText.Of(unit.Id), StoredText.Of(carrier));
            }
        }
    }

    /// <summary>Reads the carriers into the units.</summary>
    /// <remarks>
    /// <para>Purpose: Sets <see cref="MatchUnit.Carrier"/> without changing the order of the units.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its units aboard.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read, or a row names a unit that is not in the file.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        Dictionary<UnitId, UnitId> carriers = reader
            .Query(
                "SELECT land_unit_id, naval_unit_id FROM unit_transport_assignments",
                row => KeyValuePair.Create(StoredText.ParseUnit(RowReader.Text(row, 0)), StoredText.ParseUnit(RowReader.Text(row, 1))))
            .ToDictionary();
        HashSet<UnitId> units = [.. state.Units.Select(unit => unit.Id)];
        foreach ((UnitId cargo, UnitId carrier) in carriers)
        {
            if (!units.Contains(cargo) || !units.Contains(carrier))
            {
                throw new MatchStorageException($"The match file has {cargo} aboard {carrier}, and one of them is not in the file.");
            }
        }

        return state with { Units = [.. state.Units.Select(unit => carriers.TryGetValue(unit.Id, out UnitId carrier) ? unit with { Carrier = carrier } : unit)] };
    }
}
