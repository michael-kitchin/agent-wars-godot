using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Storage.Tables;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>The list of tables, and the writing and reading of all of them.</summary>
/// <remarks>
/// <para>Purpose: Registers each table by one line. The list order is the read order, because a table may need the part an earlier table read. Writing deletes rows in reverse list order and inserts in list order.</para>
/// <para>When to use: By the background writer and the state reader.</para>
/// <para>Expected outcome: A replace leaves exactly the rows of the given state.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for any failure.</para>
/// </remarks>
internal static class MatchTables
{
    /// <summary>Gets the tables, in read order.</summary>
    /// <remarks>
    /// <para>Purpose: One line for each table.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: The same list each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<IMatchTable> All { get; } =
    [
        new SeatsTable(),
        new TurnStateTable(),
        new GameConfigTable(),
        new UnitsTable(),
        new UnitTransportTable(),
        new TreasuryTable(),
        new ControlTable(),
        new BuildQueueTable(),
        new BuildProgressTable(),
        new StandingOrdersTable(),
        new HexIntelTable(),
        new UnitIntelTable(),
        new HireOrdersTable(),
        new InfrastructureTable(),
        new FeatureOverridesTable(),
        new AiMemoryTable(),
        new AiCallbackTable(),
        new AiCombatTable(),
        new AiLossEventTable(),
        new TurnNotesTable(),
        new CommanderPropagandaTable(),
        new SideMessagesTable(),
        new SideStancesTable(),
        new SideAgreementsTable(),
        new RelationsHistoryTable(),
        new StatisticsHistoryTable(),
    ];

    /// <summary>Creates every table, the map's hexes and the fixed keys, in one transaction.</summary>
    /// <remarks>
    /// <para>Purpose: Sets up a new file.</para>
    /// <para>When to use: Once, right after the file is created.</para>
    /// <para>Expected outcome: Empty tables, the <c>hexes</c> rows and the fixed config keys.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The database refused a statement.</exception>
    /// <param name="file">The new file.</param>
    /// <param name="map">The loaded map.</param>
    public static void Initialize(MatchFile file, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(file);
        GameLog.Debug("Creating the tables of {0}", file.FilePath);
        file.InTransaction(transaction =>
        {
            var writer = new RowWriter(file.Connection, transaction);
            writer.Execute(HexesTable.CreateSql);
            foreach (IMatchTable table in All)
            {
                writer.Execute(table.CreateSql);
            }

            foreach (string sql in MatchRecordsTable.CreateSql)
            {
                writer.Execute(sql);
            }

            HexesTable.Write(writer, map);
            GameConfigTable.WriteFixed(writer, file.MatchId);
        });
    }

    /// <summary>Replaces the rows of every table with the state, in one transaction.</summary>
    /// <remarks>
    /// <para>Purpose: A failed write rolls back, so the file always holds one complete turn.</para>
    /// <para>When to use: After each turn.</para>
    /// <para>Expected outcome: The file holds the state and nothing of an older one.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The database refused a row, or the disk failed.</exception>
    /// <param name="file">The open file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public static void Replace(MatchFile file, GameMap map, MatchState state, MatchStep? step = null)
    {
        ArgumentNullException.ThrowIfNull(file);
        GameLog.Debug("Writing turn {0} to {1}", state.TurnNumber, file.FilePath);
        file.InTransaction(transaction =>
        {
            var writer = new RowWriter(file.Connection, transaction);
            foreach (IMatchTable table in All.Reverse())
            {
                writer.Execute(table.DeleteSql);
            }

            foreach (IMatchTable table in All)
            {
                table.Write(writer, map, state);
            }

            if (step is not null)
            {
                MatchRecordsTable.Append(file.Connection, transaction, step);
                file.BeforeCommit?.Invoke(step);
            }
        });
    }

    /// <summary>Reads every table into a state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the state, one table after another.</para>
    /// <para>When to use: By <see cref="MatchStateReader"/>.</para>
    /// <para>Expected outcome: The stored state.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="file">The open file.</param>
    /// <param name="map">The loaded map.</param>
    public static MatchState ReadAll(MatchFile file, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(file);
        return ReadAll(file.Connection, map);
    }

    /// <summary>Reads every table of a connection into a state.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a frame be read from an in-memory copy with the same readers.</para>
    /// <para>When to use: By <see cref="StateFrames"/> and by the file overload.</para>
    /// <para>Expected outcome: The stored state.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when a stored value cannot be read.</para>
    /// </remarks>
    /// <param name="connection">The open connection.</param>
    /// <param name="map">The loaded map.</param>
    public static MatchState ReadAll(SqliteConnection connection, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(connection);
        var reader = new RowReader(connection);
        try
        {
            return All.Aggregate(MatchStateReader.Blank, (state, table) => table.Read(reader, map, state));
        }
        catch (Exception exception) when (exception is not MatchStorageException and not OutOfMemoryException)
        {
            // A damaged value can also surface as a null, cast or lookup error, and each means that the file cannot be read.
            // The file's path is left out: a load must not put a path that it was given into a log or a message.
            GameLog.Error(exception, "Could not read a match file");
            throw MatchFileChecks.Failure(MatchFileProblem.Damaged, exception.Message, exception);
        }
    }
}
