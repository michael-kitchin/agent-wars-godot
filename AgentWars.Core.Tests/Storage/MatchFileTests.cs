using System.Text.RegularExpressions;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the creation, settings and locking of a match file.</summary>
/// <remarks>
/// <para>Purpose: Proves a file is named, set up and locked as the storage design says.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class MatchFileTests
{
    /// <summary>Matches the name of a file made at the test's fixed time.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the time and the ID without knowing the ID.</para>
    /// <para>When to use: On the name of a new file.</para>
    /// <para>Expected outcome: Matches the whole name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^match-20260102T030405Z-[0-9a-f]{32}\.sqlite$")]
    private static partial Regex NamePattern();

    /// <summary>Reads one number from a pragma on a new connection to a closed file.</summary>
    /// <remarks>
    /// <para>Purpose: A closed file shows what was really written.</para>
    /// <para>When to use: After the match file is closed.</para>
    /// <para>Expected outcome: The number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static long Pragma(string path, string name)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA " + name;
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>A new file has the right name, application ID and version.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the identifiers.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The pattern matches, the ID is AWGD and the version is 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NewFileHasTheNameApplicationIdAndVersion()
    {
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, new SettableTimeProvider()))
        {
            path = file.FilePath;
            Assert.Matches(NamePattern(), Path.GetFileName(path));
        }

        Assert.Equal(0x41574744, Pragma(path, "application_id"));
        Assert.Equal(MatchFileSettings.FormatVersion, Pragma(path, "user_version"));
    }

    /// <summary>Two files made in the same second are two files.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the GUID in the name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two different paths, both present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoFilesInTheSameSecondAreDifferent()
    {
        using var folder = new TemporaryFolder();
        var time = new SettableTimeProvider();
        using MatchFile first = MatchFile.Create(folder.Path, time);
        using MatchFile second = MatchFile.Create(folder.Path, time);
        Assert.NotEqual(first.FilePath, second.FilePath);
        Assert.Equal(2, Directory.GetFiles(folder.Path, "*.sqlite").Length);
    }

    /// <summary>A missing folder is made.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the folder is created.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The file exists in the new folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissingFolderIsCreated()
    {
        using var folder = new TemporaryFolder();
        string inner = Path.Combine(folder.Path, "a", "b");
        using MatchFile file = MatchFile.Create(inner, new SettableTimeProvider());
        Assert.True(File.Exists(file.FilePath));
    }

    /// <summary>A second connection fails while the file is open and works after it closes.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the exclusive lock, with a one second wait.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A locked error, then success, and no journal file left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SecondConnectionFailsAsLockedUntilTheFileCloses()
    {
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, new SettableTimeProvider()))
        {
            path = file.FilePath;
            Assert.Throws<SqliteException>(() => Pragma(path, "user_version"));
        }

        Assert.Equal(MatchFileSettings.FormatVersion, Pragma(path, "user_version"));
        Assert.Empty(Directory.GetFiles(folder.Path, "*-journal"));
    }

    /// <summary>The settings are the safe ones.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the journal mode, syncing and foreign keys.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Journal DELETE (0), synchronous NORMAL (1) and foreign keys on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SettingsAreTheSafeOnes()
    {
        using var folder = new TemporaryFolder();
        using MatchFile file = MatchFile.Create(folder.Path, new SettableTimeProvider());
        Assert.Equal("delete", Scalar(file, "PRAGMA journal_mode"));
        Assert.Equal("1", Scalar(file, "PRAGMA synchronous"));
        Assert.Equal("1", Scalar(file, "PRAGMA foreign_keys"));
        Assert.Equal("exclusive", Scalar(file, "PRAGMA locking_mode"));
    }

    /// <summary>A folder path that is a file gives an exception that names it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the failure is a <see cref="MatchStorageException"/>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The message holds the path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FolderThatIsAFileGivesAStorageExceptionNamingIt()
    {
        using var folder = new TemporaryFolder();
        string blocker = Path.Combine(folder.Path, "blocker");
        File.WriteAllText(blocker, "x");
        var exception = Assert.Throws<MatchStorageException>(() => MatchFile.Create(blocker, new SettableTimeProvider()));
        Assert.Contains(blocker, exception.Message, StringComparison.Ordinal);
        Assert.Equal("x", File.ReadAllText(blocker));
    }

    /// <summary>A transaction that throws is rolled back and reported as a storage exception.</summary>
    /// <remarks>
    /// <para>Purpose: Proves all-or-nothing writes.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The table made before the failure is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FailedTransactionIsRolledBack()
    {
        using var folder = new TemporaryFolder();
        using MatchFile file = MatchFile.Create(folder.Path, new SettableTimeProvider());
        Assert.Throws<MatchStorageException>(() => file.InTransaction(transaction =>
        {
            new RowWriter(file.Connection, transaction).Execute("CREATE TABLE t (a INTEGER NOT NULL)");
            new RowWriter(file.Connection, transaction).Execute("INSERT INTO t VALUES (NULL)");
        }));
        Assert.Equal("0", Scalar(file, "SELECT count(*) FROM sqlite_master WHERE name = 't'"));
    }

    /// <summary>Runs a query on a match file and returns its first value as text.</summary>
    /// <remarks>
    /// <para>Purpose: Reads a setting that only the open connection can see.</para>
    /// <para>When to use: While the match file is open.</para>
    /// <para>Expected outcome: The value as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string Scalar(MatchFile file, string sql)
    {
        using SqliteCommand command = file.Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
    }
}
