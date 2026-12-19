using System.Globalization;
using System.Text;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Recording;
using Microsoft.Data.Sqlite;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Reads what a match file holds, for comparing two files.</summary>
/// <remarks>
/// <para>Purpose: Gives the checks of a resumed run the two views they need: every table of the state as text, and the random draws that were kept after a given record.</para>
/// <para>When to use: By <see cref="ResumedRun"/> on closed files.</para>
/// <para>Expected outcome: Text and numbers only, in a fixed order.</para>
/// <para>Exceptions: <see cref="SqliteException"/> for a file that does not open.</para>
/// </remarks>
internal static class ResumedFiles
{
    /// <summary>Tables that are not a copy of the state.</summary>
    /// <remarks>
    /// <para>Purpose: The records table is the history and is compared on its own, and the sequence table is the database's own.</para>
    /// <para>When to use: By <see cref="Tables"/>.</para>
    /// <para>Expected outcome: The two names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<string> NotState = ["match_records", "sqlite_sequence"];

    /// <summary>Reads every state table as lines of text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets two files be compared table by table, with no knowledge of what the tables hold.</para>
    /// <para>When to use: After both runs closed their files.</para>
    /// <para>Expected outcome: A map from table name to its rows, one text line each, sorted. A column holds <c>NULL</c> or its text.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> for a file that does not open.</para>
    /// </remarks>
    /// <param name="path">The match file.</param>
    public static SortedDictionary<string, List<string>> Tables(string path)
    {
        SortedDictionary<string, List<string>> result = [];
        using SqliteConnection connection = Open(path);
        List<string> names = [];
        using (SqliteCommand list = connection.CreateCommand())
        {
            list.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name";
            using SqliteDataReader names_ = list.ExecuteReader();
            while (names_.Read())
            {
                names.Add(names_.GetString(0));
            }
        }

        foreach (string name in names.Where(name => !NotState.Contains(name)))
        {
            using SqliteCommand read = connection.CreateCommand();
            read.CommandText = $"SELECT * FROM \"{name}\"";
            using SqliteDataReader rows = read.ExecuteReader();
            List<string> lines = [];
            while (rows.Read())
            {
                StringBuilder line = new();
                for (int column = 0; column < rows.FieldCount; column++)
                {
                    line.Append(rows.GetName(column)).Append('=').Append(rows.IsDBNull(column) ? "NULL" : Convert.ToString(rows.GetValue(column), CultureInfo.InvariantCulture)).Append('|');
                }

                lines.Add(line.ToString());
            }

            lines.Sort(StringComparer.Ordinal);
            result[name] = lines;
        }

        return result;
    }

    /// <summary>Finds the last record of a file.</summary>
    /// <remarks>
    /// <para>Purpose: Marks where a file stopped, so that what came after it can be told from what came before.</para>
    /// <para>When to use: On the file that a load starts from.</para>
    /// <para>Expected outcome: The largest sequence number, or 0 for a file with no record.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> for a file that does not open.</para>
    /// </remarks>
    /// <param name="path">The match file.</param>
    public static long LastSequence(string path)
    {
        using SqliteConnection connection = Open(path);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT IFNULL(MAX(sequence), 0) FROM match_records";
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Counts the load records of a file.</summary>
    /// <remarks>
    /// <para>Purpose: A file that was loaded has one more record for each load than the uninterrupted file, so its record numbers shift by that many.</para>
    /// <para>When to use: On the file that a load starts from, to find the same place in the uninterrupted file.</para>
    /// <para>Expected outcome: The number of <c>match_loaded</c> records.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> for a file that does not open.</para>
    /// </remarks>
    /// <param name="path">The match file.</param>
    public static long Loads(string path)
    {
        using SqliteConnection connection = Open(path);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM match_records WHERE record_type = $type";
        command.Parameters.AddWithValue("$type", RecordTypes.MatchLoaded);
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Reads the draws that a file kept after a record, stream by stream.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded run must draw what the uninterrupted run drew from the same moment. Steps may differ, and sides draw on any thread, so the draws are grouped by stream and compared in order within each stream.</para>
    /// <para>When to use: On the uninterrupted file and on the loaded file, with the same record number.</para>
    /// <para>Expected outcome: A map from a stream's purpose, seed and skipped draws to its numbers, in the order drawn. Numbers are in round-trip text.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> for a file that does not open.</para>
    /// </remarks>
    /// <param name="path">The match file.</param>
    /// <param name="after">The sequence number after which the records count.</param>
    public static SortedDictionary<string, List<string>> Draws(string path, long after)
    {
        SortedDictionary<string, List<string>> result = [];
        using SqliteConnection connection = Open(path);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT payload, record_version FROM match_records WHERE record_type = $type AND sequence > $after ORDER BY sequence";
        command.Parameters.AddWithValue("$type", RecordTypes.RandomDraws);
        command.Parameters.AddWithValue("$after", after);
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            RandomDrawsFacts facts = RecordPayload.Unpack<RandomDrawsFacts>((byte[])reader.GetValue(0), reader.GetInt32(1));
            foreach (double[] draw in facts.Draws)
            {
                RandomStreamFacts stream = facts.Streams[(int)draw[0]];
                string key = string.Create(CultureInfo.InvariantCulture, $"{stream.Purpose} seed {stream.Seed?.ToString(CultureInfo.InvariantCulture) ?? "none"} skipping {stream.SkippedDraws}");
                if (!result.TryGetValue(key, out List<string>? list))
                {
                    result[key] = list = [];
                }

                list.Add(draw[1].ToString("R", CultureInfo.InvariantCulture));
            }
        }

        return result;
    }

    /// <summary>Reads the unseeded agreement limit draws that a file kept after a record, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the loaded run the numbers that the first run drew, since an agreement limit has no seed.</para>
    /// <para>When to use: On the uninterrupted file, with the last record of the file that the load starts from.</para>
    /// <para>Expected outcome: The numbers in the order the records hold them.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> for a file that does not open.</para>
    /// </remarks>
    /// <param name="path">The match file.</param>
    /// <param name="after">The sequence number after which the records count.</param>
    public static List<double> AgreementLimitDraws(string path, long after)
    {
        List<double> result = [];
        foreach (KeyValuePair<string, List<string>> stream in Draws(path, after).Where(pair => pair.Key.StartsWith("agreementLimits ", StringComparison.Ordinal)))
        {
            result.AddRange(stream.Value.Select(text => double.Parse(text, CultureInfo.InvariantCulture)));
        }

        return result;
    }

    /// <summary>Opens a file for reading only.</summary>
    /// <remarks>
    /// <para>Purpose: A check must not change what it checks.</para>
    /// <para>When to use: By every reader here.</para>
    /// <para>Expected outcome: An open read-only connection, with no pooling so that the file can be deleted afterwards.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> for a file that does not open.</para>
    /// </remarks>
    /// <param name="path">The match file.</param>
    private static SqliteConnection Open(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        return connection;
    }
}
