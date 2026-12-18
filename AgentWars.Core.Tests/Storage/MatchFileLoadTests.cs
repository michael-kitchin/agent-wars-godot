using System.Security.Cryptography;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.ModelCalls;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests that inspect, copy and reopen a match file, and name the reason when one cannot be opened.</summary>
/// <remarks>
/// <para>Purpose: Proves the problems a file can have are told apart, a reopened file goes on in place, a file from elsewhere is copied and never written, and no path reaches a message or a log line.</para>
/// <para>When to use: Run it after a change to the checks or to the opening of a file.</para>
/// <para>Expected outcome: Each test passes, in its own temporary folder.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class MatchFileLoadTests : IDisposable
{
    /// <summary>Stands in the names of files, and must appear in no message and no log line.</summary>
    private const string Marker = "private-marker-9f3a";

    /// <summary>Keeps the log lines of a test.</summary>
    private readonly KeyStaysHiddenTests.CapturingSink _sink = new();

    /// <summary>The folder of a test's files.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The map of every file here.</summary>
    private readonly GameMap _map = StoredStates.Map("caribbean");

    /// <summary>Starts capturing the log.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tests search every log line for a path.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: Debug lines and above go to the sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchFileLoadTests() => GameLog.Configure(LogLevel.Debug, _sink);

    /// <summary>Stops capturing and removes the folder.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves nothing behind.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The log is back to its default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        GameLog.Configure(LogLevel.Info, null);
        _folder.Dispose();
    }

    /// <summary>Writes a match file with the state of a turn and closes it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a file that a finished program left.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The path of the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder to write in.</param>
    /// <param name="turn">The turn to store.</param>
    private async Task<string> WriteAsync(string folder, int turn)
    {
        MatchDatabase database = await MatchDatabase.CreateAsync(folder, _map, TestContext.Current.CancellationToken);
        database.Store(StoredStates.TwoSeats() with { TurnNumber = turn });
        await database.DisposeAsync();
        return database.FilePath;
    }

    /// <summary>Runs one statement on a file that no program holds.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a file with one fault.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The statement ran.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The file.</param>
    /// <param name="sql">The statement.</param>
    private static void Run(string path, string sql)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWrite));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Reads the stored match ID of a file.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the IDs of an original and a copy.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The ID's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The file.</param>
    private static string MatchIdOf(string path)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM game_config WHERE key = 'match_id'";
        return (string)command.ExecuteScalar()!;
    }

    /// <summary>Gives the hash of a file's bytes.</summary>
    private static string HashOf(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>Each problem is reported for a file that has it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the problems are told apart and none of them puts the path in its message.</para>
    /// <para>When to use: Run it after a change to the checks.</para>
    /// <para>Expected outcome: Each file gives its own problem, and no message, inner message or log line holds the marker in the file name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EachProblemIsReportedForAFileMadeToHaveIt()
    {
        string good = await WriteAsync(_folder.Path, 1);
        string Named(string kind) => Path.Combine(_folder.Path, $"{Marker}-{kind}.sqlite");
        File.WriteAllText(Named("text"), "This is not a database.");
        File.Copy(good, Named("version"));
        Run(Named("version"), "PRAGMA user_version=4");
        File.Copy(good, Named("map"));
        Run(Named("map"), "UPDATE game_config SET value = 'atlantis' WHERE key = 'game_map_id'");
        File.Copy(good, Named("cut"));
        using (var stream = new FileStream(Named("cut"), FileMode.Open, FileAccess.Write))
        {
            stream.SetLength(8192);
        }

        string fresh = Named("fresh");
        File.WriteAllBytes(fresh, []);
        Run(fresh, $"PRAGMA application_id={MatchFileSettings.ApplicationId}");
        Run(fresh, $"PRAGMA user_version={MatchFileSettings.FormatVersion}");
        await using MatchDatabase held = await MatchDatabase.CreateAsync(_folder.Path, _map, TestContext.Current.CancellationToken);

        Dictionary<string, MatchFileProblem?> problems = new()
        {
            [Named("missing")] = MatchFileProblem.Missing,
            [Named("text")] = MatchFileProblem.NotAMatchFile,
            [Named("version")] = MatchFileProblem.OtherVersion,
            [fresh] = MatchFileProblem.NoMatch,
            [Named("map")] = MatchFileProblem.UnknownMap,
            [held.FilePath] = MatchFileProblem.InUse,
            [Named("cut")] = MatchFileProblem.Damaged,
        };
        foreach ((string path, MatchFileProblem? expected) in problems)
        {
            MatchStorageException refused = Assert.Throws<MatchStorageException>(() => MatchFileInspector.Inspect(path));
            Assert.Equal(expected, refused.Problem);
            Assert.DoesNotContain(Marker, refused.Message, StringComparison.Ordinal);
            Assert.StartsWith(MatchFileMessages.For(expected!.Value), refused.Message, StringComparison.Ordinal);
        }

        Assert.Equal(1, MatchFileInspector.Inspect(good).TurnNumber);
        Assert.DoesNotContain(_sink.Lines, line => line.Contains(Marker, StringComparison.Ordinal));
    }

    /// <summary>The header names the map, the turn and each seat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the inspector reads the seats without a map.</para>
    /// <para>When to use: Run it after a change to the seats table or the header.</para>
    /// <para>Expected outcome: Two seats in order, active, and an unfinished match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheHeaderHoldsTheMapTheTurnAndTheSeats()
    {
        string path = await WriteAsync(_folder.Path, 4);

        MatchFileHeader header = MatchFileInspector.Inspect(path);

        Assert.Equal("caribbean", header.MapId);
        Assert.Equal(4, header.TurnNumber);
        Assert.False(header.IsFinished);
        Assert.Equal(StoredStates.TwoSeats().Seats.Select(seat => (seat.Id, seat.Kind, seat.Code)), header.Seats.Select(seat => (seat.Id, seat.Kind, seat.Code)));
        Assert.All(header.Seats, seat => Assert.True(seat.IsActive));
    }

    /// <summary>A file in the matches folder is opened in place, written, and read again with the same ID.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a match goes on in its own file.</para>
    /// <para>When to use: Run it after a change to the reopening.</para>
    /// <para>Expected outcome: The path is the same, the state read is turn 1, and after storing turn 6 the file gives turn 6 with the same match ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFileInTheMatchesFolderIsOpenedInPlaceAndGoesOn()
    {
        string path = await WriteAsync(_folder.Path, 1);
        string id = MatchIdOf(path);

        string prepared = await MatchFileCopy.PrepareAsync(path, _folder.Path, TestContext.Current.CancellationToken);
        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(prepared, _map, TestContext.Current.CancellationToken);
        database.Store(state with { TurnNumber = 6 });
        await database.DisposeAsync();

        Assert.Equal(path, prepared);
        Assert.Equal(1, state.TurnNumber);
        Assert.Equal(path, database.FilePath);
        Assert.Equal(6, MatchStateReader.Read(path, _map).TurnNumber);
        Assert.Equal(id, MatchIdOf(path));
    }

    /// <summary>A file from outside is copied, and the original stays as it was.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a load never writes the original and gives the copy its own identity.</para>
    /// <para>When to use: Run it after a change to the copying.</para>
    /// <para>Expected outcome: The original's hash is the same, the copy has another ID in its name and its file, and the same state. No partial file is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFileFromOutsideIsCopiedAndTheOriginalIsLeftAlone()
    {
        string outside = Path.Combine(_folder.Path, "outside");
        string matches = Path.Combine(_folder.Path, "matches");
        string original = await WriteAsync(outside, 3);
        string before = HashOf(original);

        string prepared = await MatchFileCopy.PrepareAsync(original, matches, TestContext.Current.CancellationToken);
        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(prepared, _map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.Equal(before, HashOf(original));
        Assert.NotEqual(MatchIdOf(original), MatchIdOf(prepared));
        Assert.Contains(MatchIdOf(prepared), Path.GetFileName(prepared), StringComparison.Ordinal);
        Assert.Equal(matches, Path.GetDirectoryName(prepared));
        Assert.Null(StateWalker.FirstDifference(MatchStateReader.Read(original, _map), state));
        Assert.Single(Directory.GetFiles(matches));
    }

    /// <summary>A file from outside that is marked as read-only is copied and goes on.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the mark of a backup does not reach the copy, which the match must write.</para>
    /// <para>When to use: Run it after a change to the copying.</para>
    /// <para>Expected outcome: The copy takes a new turn. The original keeps its mark and its bytes, and only the copy lies in the matches folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AReadOnlyFileFromOutsideIsCopiedAndGoesOn()
    {
        string matches = Path.Combine(_folder.Path, "matches");
        string original = await WriteAsync(Path.Combine(_folder.Path, "outside"), 3);
        string before = HashOf(original);
        File.SetAttributes(original, File.GetAttributes(original) | FileAttributes.ReadOnly);
        try
        {
            string prepared = await MatchFileCopy.PrepareAsync(original, matches, TestContext.Current.CancellationToken);
            (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(prepared, _map, TestContext.Current.CancellationToken);
            database.Store(state with { TurnNumber = 4 });
            await database.DisposeAsync();

            Assert.Equal(4, MatchStateReader.Read(prepared, _map).TurnNumber);
            Assert.Equal(prepared, Assert.Single(Directory.GetFiles(matches)));
            Assert.True(File.GetAttributes(original).HasFlag(FileAttributes.ReadOnly));
            Assert.Equal(before, HashOf(original));
        }
        finally
        {
            // Windows does not delete a read-only file, and the test's folder is deleted at the end.
            File.SetAttributes(original, FileAttributes.Normal);
        }
    }

    /// <summary>A file in a subfolder of the matches folder counts as outside.</summary>
    /// <remarks>
    /// <para>Purpose: Proves an automatic save in a subfolder is copied and not opened where it is.</para>
    /// <para>When to use: Run it after a change to the in-place rule.</para>
    /// <para>Expected outcome: The prepared path lies directly in the matches folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFileInASubfolderIsCopied()
    {
        string sub = Path.Combine(_folder.Path, "autosaves");
        string original = await WriteAsync(sub, 2);

        string prepared = await MatchFileCopy.PrepareAsync(original, _folder.Path, TestContext.Current.CancellationToken);

        Assert.NotEqual(original, prepared);
        Assert.Equal(_folder.Path, Path.GetDirectoryName(prepared));
    }

    /// <summary>A copy with a journal of an unfinished write gives the last committed state.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the file of a program that stopped is copied with its journal, recovered in the copy, and that the original pair is not changed.</para>
    /// <para>When to use: Run it after a change to the copying.</para>
    /// <para>Expected outcome: The copy gives the committed turn, and the hash of the original and of its journal are the same as before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AJournalOfAnUnfinishedWriteIsRecoveredInTheCopyOnly()
    {
        string source = await WriteAsync(Path.Combine(_folder.Path, "source"), 1);
        string stopped = Path.Combine(_folder.Path, "stopped");
        Directory.CreateDirectory(stopped);
        string pair = Path.Combine(stopped, Path.GetFileName(source));
        string committed = HashOf(source);
        using (var writer = new SqliteConnection(MatchFile.ConnectionString(source, SqliteOpenMode.ReadWrite)))
        {
            writer.Open();
            foreach (string sql in new[] { "PRAGMA cache_size=1", "BEGIN", "UPDATE turn_state SET turn_number = 99", "UPDATE hexes SET terrain_kind = terrain_kind || ''" })
            {
                using SqliteCommand command = writer.CreateCommand();
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }

            Assert.True(File.Exists(source + "-journal"));
            File.Copy(source, pair);
            File.Copy(source + "-journal", pair + "-journal");
        }

        Assert.NotEqual(committed, HashOf(pair));
        string mainBefore = HashOf(pair);
        string journalBefore = HashOf(pair + "-journal");
        string matches = Path.Combine(_folder.Path, "matches");

        string prepared = await MatchFileCopy.PrepareAsync(pair, matches, TestContext.Current.CancellationToken);

        Assert.Equal(1, MatchFileInspector.Inspect(prepared).TurnNumber);
        Assert.Equal(1, MatchStateReader.Read(prepared, _map).TurnNumber);
        Assert.Equal(mainBefore, HashOf(pair));
        Assert.Equal(journalBefore, HashOf(pair + "-journal"));
        Assert.Equal(1, MatchFileInspector.Inspect(pair).TurnNumber);
    }

    /// <summary>A copy that fails a check is deleted.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a refused file leaves nothing in the matches folder.</para>
    /// <para>When to use: Run it after a change to the copying.</para>
    /// <para>Expected outcome: The problem is the file's, and the matches folder holds no file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACopyThatFailsItsCheckIsDeleted()
    {
        string outside = await WriteAsync(Path.Combine(_folder.Path, "outside"), 1);
        Run(outside, "PRAGMA user_version=4");
        string matches = Path.Combine(_folder.Path, "matches");

        MatchStorageException refused = await Assert.ThrowsAsync<MatchStorageException>(() => MatchFileCopy.PrepareAsync(outside, matches, TestContext.Current.CancellationToken));

        Assert.Equal(MatchFileProblem.OtherVersion, refused.Problem);
        Assert.Empty(Directory.GetFiles(matches));
    }

    /// <summary>A file that is open elsewhere is in use, and nothing is copied.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the read-only probe of the original finds a running match.</para>
    /// <para>When to use: Run it after a change to the probe.</para>
    /// <para>Expected outcome: The problem is in use and the matches folder holds no file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFileOpenElsewhereIsInUseAndNotCopied()
    {
        await using MatchDatabase running = await MatchDatabase.CreateAsync(Path.Combine(_folder.Path, "running"), _map, TestContext.Current.CancellationToken);
        string matches = Path.Combine(_folder.Path, "matches");

        MatchStorageException refused = await Assert.ThrowsAsync<MatchStorageException>(() => MatchFileCopy.PrepareAsync(running.FilePath, matches, TestContext.Current.CancellationToken));

        Assert.Equal(MatchFileProblem.InUse, refused.Problem);
        Assert.False(Directory.Exists(matches) && Directory.GetFiles(matches).Length > 0);
        MatchStorageException again = await Assert.ThrowsAsync<MatchStorageException>(() => MatchDatabase.OpenAsync(running.FilePath, _map, TestContext.Current.CancellationToken));
        Assert.Equal(MatchFileProblem.InUse, again.Problem);
    }

    /// <summary>A matches folder that cannot be made gives no problem and names no path.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a failure of the disk is not shown as a problem of the file, and that neither the given path nor the folder reaches a message or a log line.</para>
    /// <para>When to use: Run it after a change to the copying.</para>
    /// <para>Expected outcome: The problem is null, and no message, inner message or log line holds the marker in the file name or in the folder's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFolderThatCannotBeMadeHasNoProblemAndNoPath()
    {
        string original = await WriteAsync(Path.Combine(_folder.Path, $"{Marker}-outside"), 1);
        string blocker = Path.Combine(_folder.Path, $"{Marker}-blocker");
        File.WriteAllText(blocker, "a file where a folder should be");
        int setupLines = _sink.Lines.Count;

        MatchStorageException refused = await Assert.ThrowsAsync<MatchStorageException>(() => MatchFileCopy.PrepareAsync(original, Path.Combine(blocker, "matches"), TestContext.Current.CancellationToken));

        Assert.Null(refused.Problem);
        Assert.DoesNotContain(Marker, refused.Message, StringComparison.Ordinal);
        Assert.Null(refused.InnerException);
        Assert.DoesNotContain(_sink.Lines.Skip(setupLines), line => line.Contains(Marker, StringComparison.Ordinal));
    }

    /// <summary>No sentence of the messages holds a path.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the sentences are safe to show and to log.</para>
    /// <para>When to use: Run it after a change to the messages.</para>
    /// <para>Expected outcome: Each problem has its own sentence, with no separator, drive or file extension.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoSentenceHoldsAPath()
    {
        MatchFileProblem[] problems = Enum.GetValues<MatchFileProblem>();

        string[] sentences = [.. problems.Select(MatchFileMessages.For)];

        Assert.Equal(7, problems.Length);
        Assert.Equal(sentences.Length, sentences.Distinct(StringComparer.Ordinal).Count());
        Assert.All(sentences, sentence =>
        {
            Assert.False(string.IsNullOrWhiteSpace(sentence));
            Assert.DoesNotContain('/', sentence);
            Assert.DoesNotContain('\\', sentence);
            Assert.DoesNotContain(':', sentence);
            Assert.DoesNotContain(".sqlite", sentence, StringComparison.Ordinal);
        });
    }

    /// <summary>A database of another program is refused without a touch.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the first bytes are checked before SQLite opens a file, because SQLite would leave its own files beside a database in another mode.</para>
    /// <para>When to use: Run it after a change to the checks, the copy or the reopening.</para>
    /// <para>Expected outcome: Each way to open the file says that it is no match, its bytes are the same, nothing lies beside it, and no log line or text names it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="journal">The journal mode of the foreign database.</param>
    [Theory]
    [InlineData("DELETE")]
    [InlineData("WAL")]
    public async Task ADatabaseOfAnotherProgramIsRefusedAndNotTouched(string journal)
    {
        string source = Path.Combine(_folder.Path, "source.sqlite");
        File.WriteAllBytes(source, []);
        Run(source, $"PRAGMA journal_mode={journal}");
        Run(source, "CREATE TABLE notes (text TEXT)");
        string elsewhere = Directory.CreateDirectory(Path.Combine(_folder.Path, "elsewhere")).FullName;
        string matches = Directory.CreateDirectory(Path.Combine(_folder.Path, "matches")).FullName;
        string foreign = Path.Combine(elsewhere, $"{Marker}.sqlite");
        File.Copy(source, foreign);
        byte[] before = await File.ReadAllBytesAsync(foreign, TestContext.Current.CancellationToken);

        MatchStorageException inspected = Assert.Throws<MatchStorageException>(() => MatchFileInspector.Inspect(foreign));
        MatchStorageException copied = await Assert.ThrowsAsync<MatchStorageException>(() => MatchFileCopy.PrepareAsync(foreign, matches, TestContext.Current.CancellationToken));
        MatchStorageException opened = await Assert.ThrowsAsync<MatchStorageException>(() => MatchDatabase.OpenAsync(foreign, _map, TestContext.Current.CancellationToken));

        Assert.All([inspected, copied, opened], refused => Assert.Equal(MatchFileProblem.NotAMatchFile, refused.Problem));
        Assert.Equal([foreign], Directory.GetFileSystemEntries(elsewhere));
        Assert.Empty(Directory.GetFileSystemEntries(matches));
        Assert.Equal(before, await File.ReadAllBytesAsync(foreign, TestContext.Current.CancellationToken));
        Assert.DoesNotContain(_sink.Lines, line => line.Contains(Marker, StringComparison.Ordinal));
        Assert.DoesNotContain(Marker, inspected.Message + copied.Message + opened.Message, StringComparison.Ordinal);
    }
}
