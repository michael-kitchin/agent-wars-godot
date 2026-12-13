using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>res_s_build_queue</c> table, which holds the queue of each hex.</summary>
/// <remarks>
/// <para>Purpose: Stores each hex's queue entries in order. <see cref="HexProduction"/> is rebuilt from this table and <see cref="BuildProgressTable"/>, and either may lack a row.</para>
/// <para>When to use: In <see cref="MatchTables.All"/> before <see cref="BuildProgressTable"/>.</para>
/// <para>Expected outcome: One row for each queue entry, with its place in <c>queue_index</c>.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a value that cannot be read.</para>
/// </remarks>
internal sealed class BuildQueueTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>res_s_build_queue</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "res_s_build_queue";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS res_s_build_queue (
          id INTEGER PRIMARY KEY AUTOINCREMENT,
          h3_index TEXT NOT NULL,
          queue_index INTEGER NOT NULL,
          unit_type TEXT NOT NULL CHECK (unit_type IN ('infantry', 'armor', 'naval', 'air', 'missile', 'fortification', 'credits')),
          remaining_count INTEGER NOT NULL CHECK (remaining_count > 0),
          UNIQUE (h3_index, queue_index)
        )
        """;

    /// <summary>Writes the queue entries.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the queues.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each entry.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">A count is below one.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO res_s_build_queue (h3_index, queue_index, unit_type, remaining_count) VALUES ($1, $2, $3, $4)", 4);
        foreach (KeyValuePair<HexCell, HexProduction> pair in state.Production)
        {
            ImmutableArray<QueueEntry> queue = pair.Value.Queue.IsDefault ? [] : pair.Value.Queue;
            for (int index = 0; index < queue.Length; index++)
            {
                insert.Run(StoredText.Of(pair.Key), index, StoredText.Of(queue[index].Item), queue[index].Count);
            }
        }
    }

    /// <summary>Reads the queues into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds each hex's queue. The stored points and the kept item follow from <see cref="BuildProgressTable"/>.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its queues.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        List<(HexCell Cell, QueueEntry Entry)> rows = reader.Query(
            "SELECT h3_index, unit_type, remaining_count FROM res_s_build_queue ORDER BY h3_index, queue_index",
            row => (StoredText.ParseCell(RowReader.Text(row, 0)), new QueueEntry(StoredText.ParseQueueItem(RowReader.Text(row, 1)), row.GetInt32(2))));
        foreach (IGrouping<HexCell, (HexCell Cell, QueueEntry Entry)> group in rows.GroupBy(row => row.Cell))
        {
            state = state.WithProduction(group.Key, new HexProduction([.. group.Select(row => row.Entry)], 0, null));
        }

        return state;
    }
}
