using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Recordings.Support;

/// <summary>Writes a small Electron recording file for tests.</summary>
/// <remarks>
/// <para>Purpose: Makes files with chosen header values, rows and damage, so the reader is tested without the user's recordings. It uses only public members of the core, so the presentation tests can link it.</para>
/// <para>When to use: In every test that opens a recording.</para>
/// <para>Expected outcome: A closed file with a rollback journal mode and no files beside it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordingBuilder
{
    /// <summary>The application ID of the Electron game.</summary>
    /// <remarks>
    /// <para>Purpose: The default of <see cref="ApplicationId"/>.</para>
    /// <para>When to use: By tests that need a good header.</para>
    /// <para>Expected outcome: 0x41575356.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ElectronApplicationId = 0x41575356;

    /// <summary>The JSON options of every payload.</summary>
    /// <remarks>
    /// <para>Purpose: Writes camel case names like the Electron game.</para>
    /// <para>When to use: By <see cref="Pack"/>.</para>
    /// <para>Expected outcome: Web defaults.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>The rows to write, as insert actions.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the rows in the order they were added.</para>
    /// <para>When to use: By the add methods and <see cref="Write"/>.</para>
    /// <para>Expected outcome: One entry for each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<Action<SqliteConnection>> _rows = [];

    /// <summary>Gets or sets the application ID that is written.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test write the port's ID or a wrong one.</para>
    /// <para>When to use: Before <see cref="Write"/>.</para>
    /// <para>Expected outcome: The Electron game's ID by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int ApplicationId { get; set; } = ElectronApplicationId;

    /// <summary>Gets or sets the user version that is written.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test write a newer version.</para>
    /// <para>When to use: Before <see cref="Write"/>.</para>
    /// <para>Expected outcome: 26 by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int UserVersion { get; set; } = 26;

    /// <summary>Gets or sets whether the history table is left out.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a file saved before any history existed.</para>
    /// <para>When to use: Before <see cref="Write"/>.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OmitTable { get; set; }

    /// <summary>Gets or sets whether <c>match_records</c> is a view over another table.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the file that the table check must refuse.</para>
    /// <para>When to use: Before <see cref="Write"/>.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool UseView { get; set; }

    /// <summary>Packs a value as the Electron game does: JSON, compressed with zlib.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the payload of a row.</para>
    /// <para>When to use: By the add methods and by tests that need bytes.</para>
    /// <para>Expected outcome: The packed bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value to pack.</param>
    public static byte[] Pack(object value)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Fastest, leaveOpen: true))
        {
            zlib.Write(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, JsonOptions)));
        }

        return output.ToArray();
    }

    /// <summary>Adds a snapshot row.</summary>
    /// <remarks>
    /// <para>Purpose: Writes a <c>view_snapshot</c> whose payload holds a view, a seat ID and the snapshot.</para>
    /// <para>When to use: For each recorded step.</para>
    /// <para>Expected outcome: This builder, for chaining.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The row's turn number.</param>
    /// <param name="snapshot">The snapshot object.</param>
    /// <param name="visibility">The row's visibility.</param>
    /// <param name="scope">The row's scope.</param>
    public RecordingBuilder AddSnapshot(int turn, object snapshot, string visibility = "engine", string scope = "strategic") =>
        AddRow("view_snapshot", scope, turn, visibility, Pack(new { view = "all", seatId = "engine", snapshot }));

    /// <summary>Adds a resolution row.</summary>
    /// <remarks>
    /// <para>Purpose: Writes a <c>resolution_view</c> whose payload holds a kind and the result.</para>
    /// <para>When to use: For each resolved turn.</para>
    /// <para>Expected outcome: This builder, for chaining.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The row's turn number.</param>
    /// <param name="result">The result object.</param>
    /// <param name="kind">The payload's kind, <c>strategic</c> or <c>tactical</c>.</param>
    /// <param name="scope">The row's scope.</param>
    public RecordingBuilder AddResult(int turn, object result, string kind = "strategic", string scope = "strategic") =>
        AddRow("resolution_view", scope, turn, "engine", Pack(new { kind, result }));

    /// <summary>Adds a row of a tactical battle.</summary>
    /// <remarks>
    /// <para>Purpose: Writes a beat's snapshot or result with the battle's id and beat number.</para>
    /// <para>When to use: For each recorded beat.</para>
    /// <para>Expected outcome: This builder, for chaining.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recordType">The record type.</param>
    /// <param name="turn">The row's turn number.</param>
    /// <param name="battle">The battle's id and beat number.</param>
    /// <param name="payload">The packed payload.</param>
    public RecordingBuilder AddBeatRow(string recordType, int turn, (string Id, int Beat) battle, byte[] payload)
    {
        _rows.Add(connection =>
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText =
                "INSERT INTO match_records (kind, record_type, format_version, step_key, scope, turn_number, battle_id, beat_number, visibility, recorded_at, payload) " +
                "VALUES ('event', $type, 1, $step, 'tactical', $turn, $battle, $beat, 'engine', '2026-01-01T00:00:00Z', $payload)";
            command.Parameters.AddWithValue("$type", recordType);
            command.Parameters.AddWithValue("$step", string.Create(System.Globalization.CultureInfo.InvariantCulture, $"s{turn}-b{battle.Id}-t{battle.Beat}"));
            command.Parameters.AddWithValue("$turn", turn);
            command.Parameters.AddWithValue("$battle", battle.Id);
            command.Parameters.AddWithValue("$beat", battle.Beat);
            command.Parameters.AddWithValue("$payload", payload);
            command.ExecuteNonQuery();
        });
        return this;
    }

    /// <summary>Adds a row with any payload bytes.</summary>
    /// <remarks>
    /// <para>Purpose: Writes rows of other types and rows with damaged payloads.</para>
    /// <para>When to use: By tests of the filters and of damage.</para>
    /// <para>Expected outcome: This builder, for chaining.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recordType">The record type.</param>
    /// <param name="scope">The scope.</param>
    /// <param name="turn">The turn number.</param>
    /// <param name="visibility">The visibility.</param>
    /// <param name="payload">The payload bytes, or a string to store as text.</param>
    /// <param name="kind">The kind, <c>event</c> or <c>frame</c>.</param>
    public RecordingBuilder AddRow(string recordType, string scope, int turn, string visibility, object payload, string kind = "event")
    {
        _rows.Add(connection =>
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText =
                "INSERT INTO match_records (kind, record_type, format_version, step_key, scope, turn_number, visibility, display_text, recorded_at, payload) " +
                "VALUES ($kind, $type, 1, $step, $scope, $turn, $visibility, 'SECRET-DISPLAY-TEXT', '2026-01-01T00:00:00Z', $payload)";
            command.Parameters.AddWithValue("$kind", kind);
            command.Parameters.AddWithValue("$type", recordType);
            command.Parameters.AddWithValue("$step", "s" + turn);
            command.Parameters.AddWithValue("$scope", scope);
            command.Parameters.AddWithValue("$turn", turn);
            command.Parameters.AddWithValue("$visibility", visibility);
            command.Parameters.AddWithValue("$payload", payload);
            command.ExecuteNonQuery();
        });
        return this;
    }

    /// <summary>Writes the file.</summary>
    /// <remarks>
    /// <para>Purpose: Creates the database with the chosen header values and rows and closes it, so no journal or lock is left.</para>
    /// <para>When to use: Once, after the rows are added.</para>
    /// <para>Expected outcome: The path of the new file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder to write into.</param>
    /// <param name="name">The file name without extension.</param>
    public string Write(string folder, string name = "recording")
    {
        string path = Path.Combine(folder, name + ".agentwars");
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
        {
            connection.Open();
            Run(connection, "PRAGMA journal_mode=DELETE");
            if (!OmitTable)
            {
                Run(connection, UseView ? "CREATE TABLE other (record_id INTEGER, kind TEXT); CREATE VIEW match_records AS SELECT * FROM other" : TableDdl);
            }

            using SqliteTransaction transaction = connection.BeginTransaction();
            foreach (Action<SqliteConnection> row in _rows)
            {
                row(connection);
            }

            transaction.Commit();
            Run(connection, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"PRAGMA application_id={ApplicationId}"));
            Run(connection, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"PRAGMA user_version={UserVersion}"));
        }

        return path;
    }

    /// <summary>Writes a journal that looks unfinished beside a file.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the file that SQLite wants to repair, which the reader must refuse without touching it.</para>
    /// <para>When to use: After <see cref="Write"/>.</para>
    /// <para>Expected outcome: A file named like the recording plus <c>-journal</c> that starts with the journal magic and has a nonzero page count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The path of the recording.</param>
    public static void WriteHotJournal(string path)
    {
        byte[] journal = new byte[4096];
        new byte[] { 0xd9, 0xd5, 0x05, 0xf9, 0x20, 0xa1, 0x63, 0xd7 }.CopyTo(journal, 0);
        journal[11] = 1;
        File.WriteAllBytes(path + "-journal", journal);
    }

    /// <summary>Marks a file as using a write-ahead log.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the file that the reader must refuse before SQLite opens it.</para>
    /// <para>When to use: After <see cref="Write"/>.</para>
    /// <para>Expected outcome: Bytes 18 and 19 of the header are 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The path of the recording.</param>
    public static void MarkWriteAheadLog(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Write);
        stream.Position = 18;
        stream.Write([2, 2]);
    }

    /// <summary>Gets the statement that creates the history table.</summary>
    /// <remarks>
    /// <para>Purpose: The table of the Electron game, with the same columns.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: A statement text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string TableDdl =>
        "CREATE TABLE match_records (record_id INTEGER PRIMARY KEY AUTOINCREMENT, kind TEXT NOT NULL CHECK (kind IN ('frame', 'event')), " +
        "record_type TEXT NOT NULL, format_version INTEGER NOT NULL, step_key TEXT NOT NULL, scope TEXT NOT NULL CHECK (scope IN ('strategic', 'tactical')), " +
        "turn_number INTEGER NOT NULL, battle_id TEXT NOT NULL DEFAULT '', beat_number INTEGER NOT NULL DEFAULT 0, visibility TEXT NOT NULL, " +
        "display_text TEXT, recorded_at TEXT NOT NULL, payload BLOB NOT NULL)";

    /// <summary>Runs one statement.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the setup code.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: The statement ran.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> when SQLite refuses it.</para>
    /// </remarks>
    /// <param name="connection">The open connection.</param>
    /// <param name="sql">The statement.</param>
    private static void Run(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
