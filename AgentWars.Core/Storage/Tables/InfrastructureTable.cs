using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>res_s_infrastructure</c> table, which holds the city, airport and seaport counts of each hex.</summary>
/// <remarks>
/// <para>Purpose: Stores <see cref="MatchState.Infrastructure"/>. <c>fortified_count</c> comes from <see cref="MatchState.FortifiedCells"/> and <c>fortifiable_count</c> from <see cref="Fortifications.FortifiableCells"/> with no rubble, because nothing can be destroyed yet. Those two are never read back.</para>
/// <para>When to use: In <see cref="MatchTables.All"/>.</para>
/// <para>Expected outcome: One row for each hex that has an entry.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a value that cannot be read.</para>
/// </remarks>
internal sealed class InfrastructureTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>res_s_infrastructure</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "res_s_infrastructure";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS res_s_infrastructure (
          h3_index TEXT PRIMARY KEY,
          urban_hex_count INTEGER NOT NULL DEFAULT 0,
          airport_count INTEGER NOT NULL DEFAULT 0,
          seaport_count INTEGER NOT NULL DEFAULT 0,
          fortified_count INTEGER NOT NULL DEFAULT 0,
          fortifiable_count INTEGER NOT NULL DEFAULT 0
        )
        """;

    /// <summary>Writes a row for each hex with infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the counts.</para>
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
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert(
            "INSERT INTO res_s_infrastructure (h3_index, urban_hex_count, airport_count, seaport_count, fortified_count, fortifiable_count) VALUES ($1, $2, $3, $4, $5, $6)", 6);
        IReadOnlySet<HexCell> noRubble = new HashSet<HexCell>();
        foreach (KeyValuePair<HexCell, HexInfrastructure> pair in state.Infrastructure)
        {
            insert.Run(
                StoredText.Of(pair.Key), pair.Value.UrbanCells, pair.Value.Airports, pair.Value.Seaports,
                Fortifications.FortifiedCount(state, pair.Key), Fortifications.FortifiableCells(map, state, pair.Key, noRubble).Length);
        }
    }

    /// <summary>Reads the counts into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds <see cref="MatchState.Infrastructure"/>.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its infrastructure.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ImmutableSortedDictionary<HexCell, HexInfrastructure> infrastructure = reader
            .Query(
                "SELECT h3_index, urban_hex_count, airport_count, seaport_count FROM res_s_infrastructure",
                row => KeyValuePair.Create(StoredText.ParseCell(RowReader.Text(row, 0)), new HexInfrastructure(row.GetInt32(1), row.GetInt32(2), row.GetInt32(3))))
            .ToImmutableSortedDictionary();
        return state with { Infrastructure = infrastructure };
    }
}
