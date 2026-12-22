using System.Buffers.Binary;
using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Storage.Tables;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>Holds the one set of checks that decide whether a file is a match that this program can open.</summary>
/// <remarks>
/// <para>Purpose: Lets the reader, the inspector and the writer that reopens a match answer the same way, and keeps every path out of what they throw.</para>
/// <para>When to use: By <see cref="MatchStateReader"/>, <see cref="MatchFileInspector"/>, <see cref="MatchFile.OpenWrite"/> and <see cref="MatchFileCopy"/>.</para>
/// <para>Expected outcome: A failed check throws a <see cref="MatchStorageException"/> with a <see cref="MatchStorageException.Problem"/>, in the order of the problems' declaration, and with a message that holds no path.</para>
/// <para>Exceptions: None of its own.</para>
/// </remarks>
internal static class MatchFileChecks
{
    /// <summary>The SQLite error for a file that is not a database.</summary>
    private const int NotADatabase = 26;

    /// <summary>The SQLite error for a file that another connection holds.</summary>
    private const int Busy = 5;

    /// <summary>The SQLite error for a table that is locked within the same connection.</summary>
    private const int Locked = 6;

    /// <summary>The SQLite error for a write through a read-only connection, which undoing a journal needs too.</summary>
    private const int ReadOnly = 8;

    /// <summary>The SQLite error for a damaged file.</summary>
    private const int Corrupt = 11;

    /// <summary>The length of the header of an SQLite file.</summary>
    private const int HeaderBytes = 100;

    /// <summary>Where the application ID stands in the header.</summary>
    private const int ApplicationIdAt = 68;

    /// <summary>Refuses a file that is not an Agent Wars match before SQLite opens it.</summary>
    /// <remarks>
    /// <para>Purpose: SQLite may undo a journal, or leave its own files beside a database in another mode, so it must never open a file of another program. The first bytes of every SQLite file hold a fixed text and the application ID.</para>
    /// <para>When to use: Before every connection to a file that a person named.</para>
    /// <para>Expected outcome: Returns for a file with the ID of this game, and for one that cannot be read this way, whose fault the connection then reports. The file is only read.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The file is another kind of file.</exception>
    /// <param name="path">The file, which exists.</param>
    public static void CheckFirstBytes(string path)
    {
        Span<byte> header = stackalloc byte[HeaderBytes];
        int read;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            read = stream.ReadAtLeast(header, HeaderBytes, throwOnEndOfStream: false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The exception is not logged whole, because its text names the path that was given.
            GameLog.Debug("The first bytes of a match file could not be read ({0})", exception.GetType().Name);
            return;
        }

        if (read < HeaderBytes || !header.StartsWith("SQLite format 3\0"u8))
        {
            throw Failure(MatchFileProblem.NotAMatchFile);
        }

        int applicationId = BinaryPrimitives.ReadInt32BigEndian(header[ApplicationIdAt..]);
        if (applicationId == MatchFileSettings.ElectronApplicationId)
        {
            throw Failure(MatchFileProblem.ElectronRecording);
        }

        if (applicationId != MatchFileSettings.ApplicationId)
        {
            throw Failure(MatchFileProblem.NotAMatchFile);
        }
    }

    /// <summary>Runs the checks of a file's header and opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the application ID, the format version, the opening state and the map before any table is read.</para>
    /// <para>When to use: Right after a file is opened.</para>
    /// <para>Expected outcome: The ID of the map the match was played on. With a map given, the stored ID must be that map's.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> with the first problem found.</para>
    /// </remarks>
    /// <param name="connection">The open connection.</param>
    /// <param name="map">The map the caller loaded, or null to check the stored ID against the catalog.</param>
    /// <param name="lowestVersion">The oldest format version that the caller accepts, which only a caller that upgrades the file or reads its header may lower.</param>
    public static string Check(SqliteConnection connection, GameMap? map, int lowestVersion = MatchFileSettings.FormatVersion)
    {
        ArgumentNullException.ThrowIfNull(connection);
        try
        {
            if (Pragma(connection, "application_id") != MatchFileSettings.ApplicationId)
            {
                throw Failure(MatchFileProblem.NotAMatchFile);
            }

            long version = Pragma(connection, "user_version");
            if (version < lowestVersion || version > MatchFileSettings.FormatVersion)
            {
                throw Failure(MatchFileProblem.OtherVersion, string.Create(CultureInfo.InvariantCulture, $"It has format version {version}, and this program reads version {MatchFileSettings.FormatVersion}."));
            }

            string stored = StoredMapId(connection);
            if (map is null ? !MapCatalog.Exists(stored) : !string.Equals(stored, map.Profile.Id, StringComparison.Ordinal))
            {
                throw Failure(MatchFileProblem.UnknownMap, map is null ? "The catalog does not list it." : $"It was played on the map '{stored}', not '{map.Profile.Id}'.");
            }

            return stored;
        }
        catch (SqliteException exception)
        {
            throw FromSqlite(exception);
        }
    }

    /// <summary>Reads the match ID that the file stores.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a reopened file the ID it had.</para>
    /// <para>When to use: After <see cref="Check"/> passed.</para>
    /// <para>Expected outcome: The ID.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a missing or bad ID.</para>
    /// </remarks>
    /// <param name="connection">The open connection.</param>
    public static Guid StoredMatchId(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        try
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT value FROM game_config WHERE key = 'match_id'";
            return command.ExecuteScalar() is string text && Guid.TryParseExact(text, "N", out Guid id)
                ? id
                : throw Failure(MatchFileProblem.Damaged, "It holds no match ID.");
        }
        catch (SqliteException exception)
        {
            throw FromSqlite(exception);
        }
    }

    /// <summary>Makes the exception of a problem.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every failed check the same shape: the problem's sentence, then a detail with no path.</para>
    /// <para>When to use: When a check fails.</para>
    /// <para>Expected outcome: An exception whose <see cref="MatchStorageException.Problem"/> is the problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="problem">The problem.</param>
    /// <param name="detail">A further sentence, or null.</param>
    /// <param name="inner">The cause, or null.</param>
    public static MatchStorageException Failure(MatchFileProblem problem, string? detail = null, Exception? inner = null) =>
        new(detail is null ? MatchFileMessages.For(problem) : $"{MatchFileMessages.For(problem)} {detail}", problem, inner);

    /// <summary>Turns a database failure into a storage failure.</summary>
    /// <remarks>
    /// <para>Purpose: A busy file is in use, a file that is not a database is not a match, a broken one is damaged, and everything else (a full disk, a permission) has no problem.</para>
    /// <para>When to use: In a catch of a <see cref="SqliteException"/> while a file is opened or read.</para>
    /// <para>Expected outcome: The exception, with the database's own message, which names no path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The failure.</param>
    public static MatchStorageException FromSqlite(SqliteException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        MatchFileProblem? problem = exception.SqliteErrorCode switch
        {
            Busy or Locked => MatchFileProblem.InUse,
            NotADatabase => MatchFileProblem.NotAMatchFile,
            Corrupt => MatchFileProblem.Damaged,
            _ => null,
        };
        return problem is { } known
            ? Failure(known, null, exception)
            : new MatchStorageException($"The match file could not be read or written: {exception.Message}", null, exception);
    }

    /// <summary>Tells whether a read-only connection refused because the file needs the recovery of an unfinished write.</summary>
    /// <remarks>
    /// <para>Purpose: A file left by a program that stopped has a journal, and only a connection that may write can undo it.</para>
    /// <para>When to use: In a catch of a read-only connection's failure, raw or already turned into a <see cref="MatchStorageException"/>.</para>
    /// <para>Expected outcome: True for the read-only answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The failure.</param>
    public static bool NeedsRecovery(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception is SqliteException { SqliteErrorCode: ReadOnly } or MatchStorageException { InnerException: SqliteException { SqliteErrorCode: ReadOnly } };
    }

    /// <summary>Reads the map ID.</summary>
    /// <remarks>
    /// <para>Purpose: A file that was made but never got its opening state has no map.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: The ID as it is stored, whether the catalog lists it or not.</para>
    /// <para>Exceptions: A storage exception with the problem <see cref="MatchFileProblem.NoMatch"/>.</para>
    /// </remarks>
    private static string StoredMapId(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name = 'game_config'";
        if (command.ExecuteScalar() is null)
        {
            throw Failure(MatchFileProblem.NoMatch, "It holds no opening state.");
        }

        command.CommandText = $"SELECT value FROM game_config WHERE key = '{MatchSettingsConfig.MapKey}'";
        return command.ExecuteScalar() as string ?? throw Failure(MatchFileProblem.NoMatch, "It holds no opening state.");
    }

    /// <summary>Reads a number that SQLite keeps about the file.</summary>
    /// <remarks>
    /// <para>Purpose: The application ID and the format version are such numbers.</para>
    /// <para>When to use: By <see cref="Check"/>, with a fixed name.</para>
    /// <para>Expected outcome: The number.</para>
    /// <para>Exceptions: An SQLite exception.</para>
    /// </remarks>
    private static long Pragma(SqliteConnection connection, string name)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA " + name;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }
}
