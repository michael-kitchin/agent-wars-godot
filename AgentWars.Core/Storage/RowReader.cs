using AgentWars.Core.Logging;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>Reads rows from a connection.</summary>
/// <remarks>
/// <para>Purpose: Runs a query and maps each row, so a table does not handle commands and readers itself.</para>
/// <para>When to use: By the tables while the reader rebuilds a state.</para>
/// <para>Expected outcome: A list of mapped rows, in the order the query gives.</para>
/// <para>Exceptions: <see cref="SqliteException"/>, which the caller turns into a <see cref="MatchStorageException"/>.</para>
/// </remarks>
/// <param name="connection">The open connection.</param>
internal sealed class RowReader(SqliteConnection connection)
{
    /// <summary>Runs a query and maps every row.</summary>
    /// <remarks>
    /// <para>Purpose: Reads a whole table into memory.</para>
    /// <para>When to use: By the tables on read.</para>
    /// <para>Expected outcome: One item for each row.</para>
    /// </remarks>
    /// <exception cref="SqliteException">The query failed.</exception>
    /// <typeparam name="T">The type of one mapped row.</typeparam>
    /// <param name="sql">The query.</param>
    /// <param name="map">Maps the current row.</param>
    public List<T> Query<T>(string sql, Func<SqliteDataReader, T> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Trace("Reading {0}", sql);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        using SqliteDataReader reader = command.ExecuteReader();
        List<T> rows = [];
        while (reader.Read())
        {
            rows.Add(map(reader));
        }

        return rows;
    }

    /// <summary>Reads the text of a column that cannot be null.</summary>
    /// <remarks>
    /// <para>Purpose: Names the column type once.</para>
    /// <para>When to use: In a row map.</para>
    /// <para>Expected outcome: The text.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The column is null.</exception>
    /// <param name="reader">The reader on a row.</param>
    /// <param name="column">The column number.</param>
    public static string Text(SqliteDataReader reader, int column)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.GetString(column);
    }

    /// <summary>Reads the text of a column that may be null.</summary>
    /// <remarks>
    /// <para>Purpose: Maps a null column to null.</para>
    /// <para>When to use: In a row map.</para>
    /// <para>Expected outcome: The text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reader">The reader on a row.</param>
    /// <param name="column">The column number.</param>
    public static string? OptionalText(SqliteDataReader reader, int column)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.IsDBNull(column) ? null : reader.GetString(column);
    }

    /// <summary>Reads a number from a column that may be null.</summary>
    /// <remarks>
    /// <para>Purpose: Maps a null column to null.</para>
    /// <para>When to use: In a row map.</para>
    /// <para>Expected outcome: The number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reader">The reader on a row.</param>
    /// <param name="column">The column number.</param>
    public static int? OptionalInt(SqliteDataReader reader, int column)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.IsDBNull(column) ? null : reader.GetInt32(column);
    }
}
