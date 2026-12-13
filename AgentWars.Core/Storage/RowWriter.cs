using AgentWars.Core.Logging;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>Writes rows inside one transaction.</summary>
/// <remarks>
/// <para>Purpose: Wraps a connection and transaction so a table prepares one insert and reuses its parameters for every row.</para>
/// <para>When to use: By the tables while the writer replaces the state.</para>
/// <para>Expected outcome: Every statement runs inside the transaction. A null becomes <see cref="DBNull"/>.</para>
/// <para>Exceptions: <see cref="SqliteException"/>, which the transaction turns into a <see cref="MatchStorageException"/>.</para>
/// </remarks>
/// <param name="connection">The open connection.</param>
/// <param name="transaction">The running transaction.</param>
internal sealed class RowWriter(SqliteConnection connection, SqliteTransaction transaction)
{
    /// <summary>Runs one statement that has no parameters.</summary>
    /// <remarks>
    /// <para>Purpose: Deletes the rows of a table.</para>
    /// <para>When to use: Before a table inserts the new state.</para>
    /// <para>Expected outcome: The statement has run.</para>
    /// </remarks>
    /// <exception cref="SqliteException">The statement failed.</exception>
    /// <param name="sql">The statement.</param>
    public void Execute(string sql)
    {
        GameLog.Trace("Running {0}", sql);
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Prepares an insert whose parameters are named <c>$1</c>, <c>$2</c> and so on.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a table insert many rows with one prepared statement.</para>
    /// <para>When to use: Once for each table, before its rows.</para>
    /// <para>Expected outcome: A statement to run once for each row and then dispose.</para>
    /// </remarks>
    /// <exception cref="SqliteException">The statement cannot be prepared.</exception>
    /// <param name="sql">The insert, with <c>$n</c> markers.</param>
    /// <param name="parameterCount">How many markers it has.</param>
    public RowInsert Insert(string sql, int parameterCount)
    {
        GameLog.Trace("Preparing {0}", sql);
        SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        for (int index = 1; index <= parameterCount; index++)
        {
            command.Parameters.Add(new SqliteParameter("$" + index.ToString(System.Globalization.CultureInfo.InvariantCulture), null));
        }

        command.Prepare();
        return new RowInsert(command);
    }
}

/// <summary>A prepared insert that writes one row at a time.</summary>
/// <remarks>
/// <para>Purpose: Reuses the parameters of one statement for every row of a table.</para>
/// <para>When to use: Inside a <c>using</c>, from <see cref="RowWriter.Insert"/>.</para>
/// <para>Expected outcome: One row for each call to <see cref="Run"/>.</para>
/// <para>Exceptions: <see cref="SqliteException"/>.</para>
/// </remarks>
/// <param name="command">The prepared command.</param>
internal sealed class RowInsert(SqliteCommand command) : IDisposable
{
    /// <summary>Writes one row.</summary>
    /// <remarks>
    /// <para>Purpose: Sets each parameter and runs the statement.</para>
    /// <para>When to use: Once for each row.</para>
    /// <para>Expected outcome: The row is inserted. A null value becomes <see cref="DBNull"/>.</para>
    /// </remarks>
    /// <exception cref="SqliteException">A check of the table failed.</exception>
    /// <param name="values">The values, in the order of the markers.</param>
    public void Run(params object?[] values)
    {
        for (int index = 0; index < values.Length; index++)
        {
            command.Parameters[index].Value = values[index] ?? DBNull.Value;
        }

        command.ExecuteNonQuery();
    }

    /// <summary>Releases the command.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the prepared statement.</para>
    /// <para>When to use: When the table has written its rows.</para>
    /// <para>Expected outcome: The statement is released.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => command.Dispose();
}
