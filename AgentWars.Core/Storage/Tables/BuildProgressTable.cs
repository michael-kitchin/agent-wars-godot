using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>res_s_build_progress</c> table, which holds the stored points and kept item of each hex.</summary>
/// <remarks>
/// <para>Purpose: Stores what is not in the queue. A row is written only when a hex has stored points or a kept item.</para>
/// <para>When to use: In <see cref="MatchTables.All"/> after <see cref="BuildQueueTable"/>, which it adds to.</para>
/// <para>Expected outcome: A hex with only a queue, or only progress, comes back whole.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a value that cannot be read.</para>
/// </remarks>
internal sealed class BuildProgressTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>res_s_build_progress</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "res_s_build_progress";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS res_s_build_progress (
          h3_index TEXT PRIMARY KEY,
          stored_points INTEGER NOT NULL DEFAULT 0,
          keep_building INTEGER NOT NULL DEFAULT 0 CHECK (keep_building IN (0, 1)),
          keep_building_unit_type TEXT CHECK (
            keep_building_unit_type IS NULL
            OR keep_building_unit_type IN ('infantry', 'armor', 'naval', 'air', 'missile', 'fortification', 'credits')
          )
        )
        """;

    /// <summary>Writes the progress rows.</summary>
    /// <remarks>
    /// <para>Purpose: Stores stored points and kept items.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: A row for each hex that has either.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO res_s_build_progress (h3_index, stored_points, keep_building, keep_building_unit_type) VALUES ($1, $2, $3, $4)", 4);
        foreach (KeyValuePair<HexCell, HexProduction> pair in state.Production.Where(pair => pair.Value.StoredPoints != 0 || pair.Value.KeepBuilding is not null))
        {
            QueueItem? kept = pair.Value.KeepBuilding;
            insert.Run(StoredText.Of(pair.Key), pair.Value.StoredPoints, kept is null ? 0 : 1, kept is { } item ? StoredText.Of(item) : null);
        }
    }

    /// <summary>Adds the progress to the production of the state.</summary>
    /// <remarks>
    /// <para>Purpose: Completes <see cref="HexProduction"/> from the rows.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with stored points and kept items.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        List<(HexCell Cell, int Points, QueueItem? Kept)> rows = reader.Query(
            "SELECT h3_index, stored_points, keep_building, keep_building_unit_type FROM res_s_build_progress",
            row => (StoredText.ParseCell(RowReader.Text(row, 0)), row.GetInt32(1),
                row.GetInt32(2) == 1 ? StoredText.ParseQueueItem(RowReader.OptionalText(row, 3) ?? throw new MatchStorageException("A kept build has no item.")) : (QueueItem?)null));
        foreach ((HexCell cell, int points, QueueItem? kept) in rows)
        {
            HexProduction existing = state.Production.GetValueOrDefault(cell) ?? new HexProduction([], 0, null);
            state = state.WithProduction(cell, existing with { StoredPoints = points, KeepBuilding = kept });
        }

        return state;
    }
}
