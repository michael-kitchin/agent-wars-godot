using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage.Tables;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage.Records;

/// <summary>Takes a frame: every row of the state tables, as the file holds them, and puts one back.</summary>
/// <remarks>
/// <para>Purpose: A frame shows the state at one step, so a viewer can read it without the later turns that overwrote the tables.</para>
/// <para>When to use: By the records table when it writes a frame, and by the record reader when it opens one.</para>
/// <para>Expected outcome: A frame holds each frame table's columns and rows in <c>rowid</c> order. The five histories that the file keeps whole, and the hexes, are not part of it.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a frame that does not read.</para>
/// </remarks>
internal static class StateFrames
{
    /// <summary>The tables that the file already keeps for the whole match, so a frame leaves them out.</summary>
    private static readonly HashSet<string> Kept = new(StringComparer.Ordinal)
    {
        "turn_notes_history", "side_messages", "commander_propaganda", "relations_history", "statistics_history",
    };

    /// <summary>The columns that a later format added to a frame table, which a frame of an earlier format lacks.</summary>
    /// <remarks>
    /// <para>Purpose: A frame names its columns, so one that was written before a column existed still restores, and the column gets its default.</para>
    /// <para>When to use: By <see cref="Fill"/>.</para>
    /// <para>Expected outcome: The stand-in mark of a seat and the steps that a unit has lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, string[]> AddedColumns = new(StringComparer.Ordinal)
    {
        ["seats"] = ["stand_in"],
        ["units"] = ["steps_lost"],
    };

    /// <summary>The tables that a frame holds.</summary>
    /// <remarks>
    /// <para>Purpose: Names what a frame copies.</para>
    /// <para>When to use: By the frame reader and writer.</para>
    /// <para>Expected outcome: Every state table except the five histories that the file keeps whole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IEnumerable<IMatchTable> Tables => MatchTables.All.Where(table => !Kept.Contains(table.Name));

    /// <summary>Reads the frame tables inside the open transaction.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the JSON of a frame from what the state write just put in the file.</para>
    /// <para>When to use: After the state tables were replaced, in the same transaction.</para>
    /// <para>Expected outcome: JSON of the form <c>{"table":{"columns":[...],"rows":[[...]]}}</c>.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> for a failed read.</para>
    /// </remarks>
    /// <param name="connection">The file's connection.</param>
    /// <param name="transaction">The open transaction.</param>
    public static byte[] Read(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            foreach (IMatchTable table in Tables)
            {
                WriteTable(json, connection, transaction, table.Name);
            }

            json.WriteEndObject();
        }

        return stream.ToArray();
    }

    /// <summary>Fills an in-memory file with a frame and reads the state from it.</summary>
    /// <remarks>
    /// <para>Purpose: Reads a frame with the normal table readers, so it cannot drift from the live readers.</para>
    /// <para>When to use: By the record reader.</para>
    /// <para>Expected outcome: The state that the frame showed. The histories that a frame leaves out are empty.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a frame that does not read.</para>
    /// </remarks>
    /// <param name="document">The frame's JSON.</param>
    /// <param name="map">The match's map.</param>
    public static MatchState Restore(JsonDocument document, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(map);
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using (SqliteTransaction transaction = connection.BeginTransaction())
        {
            var writer = new RowWriter(connection, transaction);
            writer.Execute(HexesTable.CreateSql);
            foreach (IMatchTable table in MatchTables.All)
            {
                writer.Execute(table.CreateSql);
            }

            HexesTable.Write(writer, map);
            foreach (IMatchTable table in Tables)
            {
                if (!document.RootElement.TryGetProperty(table.Name, out JsonElement rows))
                {
                    throw new MatchStorageException("A frame in the match file lacks a table.");
                }

                Fill(connection, transaction, table.Name, rows);
            }

            transaction.Commit();
        }

        return MatchTables.ReadAll(connection, map);
    }

    /// <summary>Writes one table into a frame.</summary>
    /// <remarks>
    /// <para>Purpose: The names of the columns stand beside the rows, so a frame of another shape is refused when it is read.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: An object with the columns and the rows, in the order the rows were written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void WriteTable(Utf8JsonWriter json, SqliteConnection connection, SqliteTransaction transaction, string name)
    {
        List<(string Name, string Type)> columns = Columns(connection, transaction, name);
        json.WriteStartObject(name);
        json.WriteStartArray("columns");
        foreach ((string column, _) in columns)
        {
            json.WriteStringValue(column);
        }

        json.WriteEndArray();
        json.WriteStartArray("rows");
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT * FROM {name} ORDER BY rowid";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            json.WriteStartArray();
            for (int index = 0; index < columns.Count; index++)
            {
                WriteValue(json, reader, index);
            }

            json.WriteEndArray();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    /// <summary>Writes one cell.</summary>
    /// <remarks>
    /// <para>Purpose: JSON has no bytes, so they become text.</para>
    /// <para>When to use: By <see cref="WriteTable"/>.</para>
    /// <para>Expected outcome: A number, a text or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void WriteValue(Utf8JsonWriter json, SqliteDataReader reader, int index)
    {
        if (reader.IsDBNull(index))
        {
            json.WriteNullValue();
            return;
        }

        switch (reader.GetValue(index))
        {
            case long number:
                json.WriteNumberValue(number);
                break;
            case double real:
                json.WriteNumberValue(real);
                break;
            case byte[] bytes:
                json.WriteStringValue(Convert.ToBase64String(bytes));
                break;
            default:
                json.WriteStringValue(Convert.ToString(reader.GetValue(index), CultureInfo.InvariantCulture));
                break;
        }
    }

    /// <summary>Lists the columns of a table.</summary>
    /// <remarks>
    /// <para>Purpose: The type of a column says how its cells are read back.</para>
    /// <para>When to use: When a frame is written and when it is read.</para>
    /// <para>Expected outcome: The names and the types in capital letters, in table order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static List<(string Name, string Type)> Columns(SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"PRAGMA table_info({table})";
        using SqliteDataReader reader = command.ExecuteReader();
        List<(string, string)> columns = [];
        while (reader.Read())
        {
            columns.Add((reader.GetString(1), reader.GetString(2).ToUpperInvariant()));
        }

        return columns;
    }

    /// <summary>Fills a table from a frame.</summary>
    /// <remarks>
    /// <para>Purpose: The normal table readers can then read the frame.</para>
    /// <para>When to use: By <see cref="Restore"/>, on the database in memory.</para>
    /// <para>Expected outcome: The table holds the rows of the frame.</para>
    /// <para>Exceptions: A storage exception when the columns differ, beyond the ones that a later format added, or a cell does not read.</para>
    /// </remarks>
    private static void Fill(SqliteConnection connection, SqliteTransaction transaction, string table, JsonElement stored)
    {
        List<(string Name, string Type)> columns = Columns(connection, transaction, table);
        string[] names = [.. stored.GetProperty("columns").EnumerateArray().Select(column => column.GetString() ?? string.Empty)];
        string[] known = [.. columns.Select(column => column.Name)];
        string[] allowedMissing = AddedColumns.GetValueOrDefault(table, []);
        if (names.Distinct(StringComparer.Ordinal).Count() != names.Length
            || names.Any(name => !known.Contains(name, StringComparer.Ordinal))
            || known.Any(name => !names.Contains(name, StringComparer.Ordinal) && !allowedMissing.Contains(name, StringComparer.Ordinal)))
        {
            throw new MatchStorageException("A frame in the match file has other columns than this version.");
        }

        string[] types = [.. names.Select(name => columns.First(column => string.Equals(column.Name, name, StringComparison.Ordinal)).Type)];
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"INSERT INTO {table} ({string.Join(", ", names)}) VALUES ({string.Join(", ", names.Select((_, index) => "$" + index.ToString(CultureInfo.InvariantCulture)))})";
        foreach (string _ in names)
        {
            command.Parameters.Add(new SqliteParameter());
        }

        for (int index = 0; index < names.Length; index++)
        {
            command.Parameters[index].ParameterName = "$" + index.ToString(CultureInfo.InvariantCulture);
        }

        foreach (JsonElement row in stored.GetProperty("rows").EnumerateArray())
        {
            int index = 0;
            foreach (JsonElement cell in row.EnumerateArray())
            {
                command.Parameters[index].Value = ToCell(cell, types[index]);
                index++;
            }

            command.ExecuteNonQuery();
        }
    }

    /// <summary>Turns a JSON value back into a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The column's type tells a whole number from a real one and bytes from text.</para>
    /// <para>When to use: By <see cref="Fill"/>.</para>
    /// <para>Expected outcome: The value for SQLite.</para>
    /// <para>Exceptions: A storage exception for an object, an array or a flag.</para>
    /// </remarks>
    private static object ToCell(JsonElement cell, string type) => cell.ValueKind switch
    {
        JsonValueKind.Null => DBNull.Value,
        JsonValueKind.Number when type.Contains("INT", StringComparison.Ordinal) => cell.GetInt64(),
        JsonValueKind.Number => cell.GetDouble(),
        JsonValueKind.String when type.Contains("BLOB", StringComparison.Ordinal) => Convert.FromBase64String(cell.GetString() ?? string.Empty),
        JsonValueKind.String => cell.GetString() ?? string.Empty,
        _ => throw new MatchStorageException("A frame in the match file holds a value that does not read."),
    };
}
