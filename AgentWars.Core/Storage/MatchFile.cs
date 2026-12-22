using System.Globalization;
using AgentWars.Core.Logging;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>One match's SQLite file, open and locked.</summary>
/// <remarks>
/// <para>Purpose: Creates a uniquely named file with the settings that keep it safe, opens an existing one for reading, and runs a transaction on it.</para>
/// <para>When to use: By the background writer, which owns the connection, and by the reader.</para>
/// <para>Expected outcome: Closing the file releases the lock and leaves no journal beside it.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for every failure.</para>
/// </remarks>
internal sealed class MatchFile : IDisposable
{
    /// <summary>How long a second connection waits for a locked file, in seconds. SQLite otherwise retries for 30 seconds.</summary>
    /// <remarks>
    /// <para>Purpose: A locked match file stays locked for as long as the match runs, so a longer wait does not help.</para>
    /// <para>When to use: In <see cref="ConnectionString"/>.</para>
    /// <para>Expected outcome: One second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int LockWaitSeconds = 1;

    /// <summary>What SQLite adds to the name of a file for its journal.</summary>
    /// <remarks>
    /// <para>Purpose: The journal is there while the file is open, and stays after a crash.</para>
    /// <para>When to use: By <see cref="OpenRead"/>.</para>
    /// <para>Expected outcome: A fixed text of SQLite.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string JournalSuffix = "-journal";

    /// <summary>The open connection.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the file's lock for as long as it is open.</para>
    /// <para>When to use: By the tables and by <see cref="InTransaction"/>.</para>
    /// <para>Expected outcome: Closed by <see cref="Dispose"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SqliteConnection _connection;

    /// <summary>Wraps an open connection.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the path with its connection.</para>
    /// <para>When to use: By <see cref="Create"/> and <see cref="OpenRead"/>.</para>
    /// <para>Expected outcome: A file that owns the connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="filePath">The path of the file.</param>
    /// <param name="connection">The open connection.</param>
    /// <param name="matchId">The match ID in the file name, or an empty ID for a file that is only read.</param>
    private MatchFile(string filePath, SqliteConnection connection, Guid matchId)
    {
        FilePath = filePath;
        _connection = connection;
        MatchId = matchId;
    }

    /// <summary>Gets the match ID that the file name holds.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the fixed keys of the file repeat the ID of the name.</para>
    /// <para>When to use: When a new file is initialized.</para>
    /// <para>Expected outcome: The GUID of a created file, and an empty one for a file opened for reading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Guid MatchId { get; }

    /// <summary>Runs inside a step's transaction after its records were written, before the commit.</summary>
    /// <remarks>
    /// <para>Purpose: A seam for tests, which make a write fail after its rows were written to prove that a step is atomic.</para>
    /// <para>When to use: Only by tests.</para>
    /// <para>Expected outcome: Null in a running program.</para>
    /// <para>Exceptions: Whatever the hook throws rolls the step back.</para>
    /// </remarks>
    internal Action<Records.MatchStep>? BeforeCommit { get; set; }

    /// <summary>Gets the path of the file.</summary>
    /// <remarks>
    /// <para>Purpose: Names the file in logs and messages.</para>
    /// <para>When to use: When reporting a failure.</para>
    /// <para>Expected outcome: An absolute or relative path as given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string FilePath { get; }

    /// <summary>Gets the open connection.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tables prepare their statements.</para>
    /// <para>When to use: Only on the thread that owns the file.</para>
    /// <para>Expected outcome: An open connection until the file is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SqliteConnection Connection => _connection;

    /// <summary>Creates a new match file in a folder.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the folder if it is missing, creates the file with <see cref="FileMode.CreateNew"/> so an existing file is never opened or replaced, closes that handle, and opens it with the settings of a match file.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: An open, locked file with the application ID and version set and no tables.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The folder or file cannot be made. A file that was created before the failure is deleted, and no other file is touched.</exception>
    /// <param name="folder">The folder for match files.</param>
    /// <param name="time">The clock for the name.</param>
    public static MatchFile Create(string folder, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(time);
        GameLog.Debug("Creating a match file in {0}", folder);
        string path;
        Guid matchId = Guid.NewGuid();
        try
        {
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, MatchFileSettings.FileName(time.GetUtcNow(), matchId));
            using var created = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            GameLog.Error(exception, "Could not create a match file in {0}", folder);
            throw new MatchStorageException($"Could not create a match file in {folder}: {exception.Message}", exception);
        }

        SqliteConnection? connection = null;
        try
        {
            connection = Open(path, SqliteOpenMode.ReadWrite);
            Prepare(connection);
            GameLog.Info("Created the match file {0}", path);
            return new MatchFile(path, connection, matchId);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // This covers a missing native library too, which is not a SqliteException, so no empty file stays behind.
            GameLog.Error(exception, "Could not set up the match file {0}", path);
            connection?.Dispose();
            DeleteQuietly(path);
            throw new MatchStorageException($"Could not set up the match file {path}: {exception.Message}", exception);
        }
    }

    /// <summary>Opens an existing match file for reading.</summary>
    /// <remarks>
    /// <para>Purpose: Reads a file without changing its state. The wait for a lock is one second.</para>
    /// <para>When to use: By the state reader.</para>
    /// <para>Expected outcome: An open read-only connection. When a journal is beside the file, a crash may have stopped a write, so the connection can also write. SQLite then undoes the unfinished write, and the file holds the turn before it.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The file is missing, locked or not a database.</exception>
    /// <param name="path">The path of the file.</param>
    public static MatchFile OpenRead(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        GameLog.Debug("Opening the match file {0} for reading", path);
        if (!File.Exists(path))
        {
            throw new MatchStorageException($"The match file {path} does not exist.");
        }

        try
        {
            // A read-only connection cannot undo the unfinished write that a journal describes, and fails instead.
            // A match that is still running has a journal too, but its exclusive lock keeps this connection out.
            SqliteOpenMode mode = File.Exists(path + JournalSuffix) ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadOnly;
            return new MatchFile(path, Open(path, mode), Guid.Empty);
        }
        catch (SqliteException exception)
        {
            GameLog.Error(exception, "Could not open the match file {0}", path);
            throw new MatchStorageException($"Could not open the match file {path}: {exception.Message}", exception);
        }
    }

    /// <summary>Opens an existing file for writing, with the lock of a running match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a match continue in a file that an earlier run wrote, with the same connection settings as <see cref="Create"/>, and tells a file that is open elsewhere from one that is free.</para>
    /// <para>When to use: When a saved match is loaded, and on the copy that a load made of a file from elsewhere.</para>
    /// <para>Expected outcome: A file that holds the exclusive lock from now on, with its stored match ID. It sets neither the application ID nor the format version, and checks both. A file of the version before the current one is upgraded first, in one transaction, by <see cref="MatchFileUpgrade"/>. It never creates a file, and it undoes an unfinished write that a journal beside it describes.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> with a <see cref="MatchStorageException.Problem"/> for a missing, busy, foreign, other-version or empty file, and without one for a failure of the disk. No message holds the path.</para>
    /// </remarks>
    /// <param name="path">The path of the match file.</param>
    public static MatchFile OpenWrite(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!File.Exists(path))
        {
            throw MatchFileChecks.Failure(MatchFileProblem.Missing);
        }

        MatchFileChecks.CheckFirstBytes(path);

        SqliteConnection? connection = null;
        try
        {
            connection = Open(path, SqliteOpenMode.ReadWrite);
            Execute(connection, "PRAGMA locking_mode=EXCLUSIVE");

            // An empty exclusive transaction takes the lock at once, so that a busy file is found here and not at the first write.
            Execute(connection, "BEGIN EXCLUSIVE");
            Execute(connection, "COMMIT");
            MatchFileChecks.Check(connection, null, MatchFileSettings.OldestUpgradable);
            MatchFileUpgrade.Apply(connection);
            Execute(connection, "PRAGMA journal_mode=DELETE");
            Execute(connection, "PRAGMA synchronous=NORMAL");
            Execute(connection, "PRAGMA foreign_keys=ON");
            return new MatchFile(path, connection, MatchFileChecks.StoredMatchId(connection));
        }
        catch (Exception exception) when (exception is SqliteException or MatchStorageException)
        {
            connection?.Dispose();
            GameLog.Error(exception, "Could not open a match file for writing");
            throw exception as MatchStorageException ?? MatchFileChecks.FromSqlite((SqliteException)exception);
        }
    }

    /// <summary>Runs work in one transaction.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a write all or nothing, so the file always holds one complete turn.</para>
    /// <para>When to use: For every change to the file.</para>
    /// <para>Expected outcome: The work is committed, or rolled back when it throws.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The database refused a statement. The message names the file.</exception>
    /// <param name="work">The statements to run.</param>
    public void InTransaction(Action<SqliteTransaction> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        GameLog.Debug("Writing a transaction to {0}", FilePath);
        try
        {
            using SqliteTransaction transaction = _connection.BeginTransaction();
            work(transaction);
            transaction.Commit();
        }
        catch (SqliteException exception)
        {
            GameLog.Error(exception, "A write to {0} failed and was rolled back", FilePath);
            throw new MatchStorageException($"Could not write the match file {FilePath}: {exception.Message}", exception);
        }
    }

    /// <summary>Closes the connection and releases the lock.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the journal go away and the file be read or copied.</para>
    /// <para>When to use: When the match is finished.</para>
    /// <para>Expected outcome: The file is unlocked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        GameLog.Debug("Closing the match file {0}", FilePath);
        _connection.Dispose();
    }

    /// <summary>Makes the connection string of a file, with no pooling and a short lock wait.</summary>
    /// <remarks>
    /// <para>Purpose: Pooling would keep the file locked after the connection closes, and a long wait would hide a lock. The builder quotes the path, because a folder name may hold a semicolon or an equals sign.</para>
    /// <para>When to use: By anything that opens a match file, tests included.</para>
    /// <para>Expected outcome: A connection string for the given mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The path of the file.</param>
    /// <param name="mode">The SQLite mode.</param>
    internal static string ConnectionString(string path, SqliteOpenMode mode) =>
        new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false, DefaultTimeout = LockWaitSeconds }.ToString();

    /// <summary>Opens a connection to a file.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the connection string between reading and writing.</para>
    /// <para>When to use: By <see cref="Create"/> and <see cref="OpenRead"/>.</para>
    /// <para>Expected outcome: An open connection.</para>
    /// </remarks>
    /// <exception cref="SqliteException">The file cannot be opened.</exception>
    /// <param name="path">The path of the file.</param>
    /// <param name="mode">The SQLite mode.</param>
    private static SqliteConnection Open(string path, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(ConnectionString(path, mode));
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    /// <summary>Runs one statement that returns no rows.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the pragma and transaction statements of <see cref="OpenWrite"/> short.</para>
    /// <para>When to use: Right after a connection is opened.</para>
    /// <para>Expected outcome: The statement ran.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> from the database.</para>
    /// </remarks>
    /// <param name="connection">The connection.</param>
    /// <param name="sql">The statement.</param>
    private static void Execute(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Sets the pragmas of a new file, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the lock from the first write, keeps a journal file while the database is open, and sets the identifiers.</para>
    /// <para>When to use: Once, when a file is created.</para>
    /// <para>Expected outcome: Exclusive locking, a rollback journal, normal syncing, foreign keys, the application ID and the version. The reference uses an in-memory journal and no syncing, which can damage the file in a crash. The writer here is in the background, so it can afford the safer values.</para>
    /// </remarks>
    /// <exception cref="SqliteException">A setting was refused.</exception>
    /// <param name="connection">The open connection.</param>
    private static void Prepare(SqliteConnection connection)
    {
        foreach (string pragma in new[]
        {
            "PRAGMA locking_mode=EXCLUSIVE",
            "PRAGMA journal_mode=DELETE",
            "PRAGMA synchronous=NORMAL",
            "PRAGMA foreign_keys=ON",
            string.Create(CultureInfo.InvariantCulture, $"PRAGMA application_id={MatchFileSettings.ApplicationId}"),
            string.Create(CultureInfo.InvariantCulture, $"PRAGMA user_version={MatchFileSettings.FormatVersion}"),
        })
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = pragma;
            command.ExecuteNonQuery();
        }
    }

    /// <summary>Deletes a file that this call created, and ignores a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Cleans up after a failed creation.</para>
    /// <para>When to use: Only for the file that <see cref="Create"/> made.</para>
    /// <para>Expected outcome: The file is gone, or left if it cannot be deleted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The path to delete.</param>
    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Error(exception, "Could not delete the unfinished match file {0}", path);
        }
    }
}
