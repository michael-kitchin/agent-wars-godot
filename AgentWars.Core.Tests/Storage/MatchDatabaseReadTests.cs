using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Tests.ModelCalls;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests reading the recorded steps of an open match file, and the files of two programs that share an extension.</summary>
/// <remarks>
/// <para>Purpose: Proves that the host can read steps through the writer's own connection, that a bad read stays its own, that the listing of strategic turns is right, and that a saved copy is never opened in place.</para>
/// <para>When to use: Run it after a change to the database, the record reader, the file checks or the copy code.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class MatchDatabaseReadTests : IDisposable
{
    /// <summary>A folder name that must never reach a log line or a message.</summary>
    private const string Marker = "private-folder-7c1d";

    /// <summary>Collects the log lines.</summary>
    private readonly KeyStaysHiddenTests.CapturingSink _sink = new();

    /// <summary>Holds each test's files.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The map of the stored states.</summary>
    private readonly GameMap _map = StoredStates.Map("caribbean");

    /// <summary>Captures the log for the tests that look at it.</summary>
    public MatchDatabaseReadTests() => GameLog.Configure(LogLevel.Debug, _sink);

    /// <summary>Restores the log and deletes the files.</summary>
    public void Dispose()
    {
        GameLog.Configure(LogLevel.Info, null);
        _folder.Dispose();
    }

    /// <summary>Makes a step of one turn with or without a frame.</summary>
    private static MatchStep Step(int number, bool withFrame = true) => new(StoredStates.TwoSeats() with { TurnNumber = number }, [], withFrame);

    /// <summary>Runs one statement on a closed file.</summary>
    private static void Run(string path, string sql)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWrite));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Reads the match id of a closed file.</summary>
    private static string MatchIdOf(string path)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM game_config WHERE key = 'match_id'";
        return (string)command.ExecuteScalar()!;
    }

    /// <summary>A read of an open database sees a step that was appended just before it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the read runs after the waiting steps are written.</para>
    /// <para>When to use: Run it after a change to the writer loop.</para>
    /// <para>Expected outcome: The turns the read sees include the turn that was just appended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AReadOfAnOpenDatabaseSeesAStepAppendedJustBefore()
    {
        await using MatchDatabase database = await MatchDatabase.CreateAsync(_folder.Path, _map, TestContext.Current.CancellationToken);
        database.Append(Step(1));
        database.Append(Step(2));

        System.Collections.Immutable.ImmutableArray<int> turns = await database.ReadRecordsAsync(reader => reader.StrategicTurns(), TestContext.Current.CancellationToken);

        Assert.Equal([1, 2], turns);
    }

    /// <summary>A read that throws faults its own task, and the writer goes on.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a bad read never stops the loop and never sets the fatal state.</para>
    /// <para>When to use: Run it after a change to the writer loop.</para>
    /// <para>Expected outcome: The task faults, a later read and a flush succeed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AThrowingReadFaultsOnlyItsTask()
    {
        await using MatchDatabase database = await MatchDatabase.CreateAsync(_folder.Path, _map, TestContext.Current.CancellationToken);
        database.Append(Step(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() => database.ReadRecordsAsync<int>(_ => throw new InvalidOperationException("no"), TestContext.Current.CancellationToken));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        int count = await database.ReadRecordsAsync(reader => reader.StrategicTurns().Length, TestContext.Current.CancellationToken);

        Assert.Equal(1, count);
    }

    /// <summary>A read after disposal is refused with a storage exception.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a closed database never leaves a caller waiting.</para>
    /// <para>When to use: Run it after a change to disposal.</para>
    /// <para>Expected outcome: A <see cref="MatchStorageException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AReadAfterDisposalThrowsAStorageException()
    {
        MatchDatabase database = await MatchDatabase.CreateAsync(_folder.Path, _map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        await Assert.ThrowsAsync<MatchStorageException>(() => database.ReadRecordsAsync(reader => reader.StrategicTurns(), TestContext.Current.CancellationToken));
    }

    /// <summary>The strategic turns leave out battle steps and turns with no frame.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the listing on a closed copy, where one frame is moved into a battle.</para>
    /// <para>When to use: Run it after a change to the record reader.</para>
    /// <para>Expected outcome: Turns 1 and 3 only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StrategicTurnsLeaveOutBattleStepsAndTurnsWithNoFrame()
    {
        await using MatchDatabase database = await MatchDatabase.CreateAsync(_folder.Path, _map, TestContext.Current.CancellationToken);
        database.Append(Step(1));
        database.Append(Step(2));
        database.Append(Step(3));
        database.Append(Step(4, withFrame: false));
        string copy = Path.Combine(_folder.Path, "copy.sqlite");
        await database.SaveCopyAsync(copy, TestContext.Current.CancellationToken);
        Run(copy, "UPDATE match_records SET step_key = 's2-bone-t3' WHERE step_key = 's2' AND kind = 'frame'");

        using MatchRecordReader reader = MatchRecordReader.Open(copy);

        Assert.Equal([1, 3], reader.StrategicTurns());
    }

    /// <summary>The frames of a battle are listed in beat order and leave out other battles and strategic steps.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the listing that a beat replay reads, on a closed copy where frames are moved into two battles.</para>
    /// <para>When to use: Run it after a change to the record reader.</para>
    /// <para>Expected outcome: The two frames of one battle, lowest beat first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task BattleStepsListOnlyTheNamedBattleInBeatOrder()
    {
        await using MatchDatabase database = await MatchDatabase.CreateAsync(_folder.Path, _map, TestContext.Current.CancellationToken);
        database.Append(Step(1));
        database.Append(Step(2));
        database.Append(Step(3));
        database.Append(Step(4));
        string copy = Path.Combine(_folder.Path, "copy.sqlite");
        await database.SaveCopyAsync(copy, TestContext.Current.CancellationToken);
        Run(copy, "UPDATE match_records SET step_key = 's1-bx1-t2' WHERE step_key = 's1' AND kind = 'frame'");
        Run(copy, "UPDATE match_records SET step_key = 's2-bx2-t1' WHERE step_key = 's2' AND kind = 'frame'");
        Run(copy, "UPDATE match_records SET step_key = 's3-bx1-t1' WHERE step_key = 's3' AND kind = 'frame'");

        using MatchRecordReader reader = MatchRecordReader.Open(copy);

        Assert.Equal([new StepKey(3, new AgentWars.Core.Battles.BattleId("x1"), 1), new StepKey(1, new AgentWars.Core.Battles.BattleId("x1"), 2)], reader.BattleSteps(new AgentWars.Core.Battles.BattleId("x1")));
        Assert.Empty(reader.BattleSteps(new AgentWars.Core.Battles.BattleId("none")));
    }

    /// <summary>A reader that borrows the connection leaves it open, so reads can follow each other.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Over</c> does not close the writer's connection and lists its steps only when asked.</para>
    /// <para>When to use: Run it after a change to the record reader.</para>
    /// <para>Expected outcome: Two reads in a row work, and the second lists the steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AReaderThatBorrowsTheConnectionLeavesItOpen()
    {
        await using MatchDatabase database = await MatchDatabase.CreateAsync(_folder.Path, _map, TestContext.Current.CancellationToken);
        database.Append(Step(1));

        int first = await database.ReadRecordsAsync(reader => reader.StrategicTurns().Length, TestContext.Current.CancellationToken);
        int second = await database.ReadRecordsAsync(reader => reader.Steps.Length, TestContext.Current.CancellationToken);

        Assert.Equal(1, first);
        Assert.Equal(1, second);
    }

    /// <summary>A failed copy names neither the target folder in its message nor the log.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the player's chosen path stays out of the exception and the log.</para>
    /// <para>When to use: Run it after a change to the copy code.</para>
    /// <para>Expected outcome: A storage exception without the folder's name, and no log line with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedCopyKeepsTheTargetFolderOutOfTheMessageAndTheLog()
    {
        await using MatchDatabase database = await MatchDatabase.CreateAsync(_folder.Path, _map, TestContext.Current.CancellationToken);
        database.Append(Step(1));
        string missing = Path.Combine(_folder.Path, Marker, "copy.agentwars");

        MatchStorageException refused = await Assert.ThrowsAsync<MatchStorageException>(() => database.SaveCopyAsync(missing, TestContext.Current.CancellationToken));

        Assert.DoesNotContain(Marker, refused.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(_sink.Lines, line => line.Contains(Marker, StringComparison.Ordinal) ? throw new Xunit.Sdk.XunitException(line) : false);
    }

    /// <summary>A file with the Electron application id is refused with its own problem.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a recording given to a load is told apart from any other SQLite file.</para>
    /// <para>When to use: Run it after a change to the file checks.</para>
    /// <para>Expected outcome: <see cref="MatchFileProblem.ElectronRecording"/> for the Electron id, and <see cref="MatchFileProblem.NotAMatchFile"/> for another id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFileWithTheElectronApplicationIdIsRefusedAsARecording()
    {
        string electron = Path.Combine(_folder.Path, "electron.agentwars");
        string other = Path.Combine(_folder.Path, "other.sqlite");
        foreach ((string path, int id) in new[] { (electron, 0x41575356), (other, 0x12345678) })
        {
            using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWriteCreate));
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = $"PRAGMA application_id={id}; CREATE TABLE notes (text TEXT)";
            command.ExecuteNonQuery();
        }

        SqliteConnection.ClearAllPools();

        Assert.Equal(MatchFileProblem.ElectronRecording, Assert.Throws<MatchStorageException>(() => MatchFileInspector.Inspect(electron)).Problem);
        Assert.Equal(MatchFileProblem.NotAMatchFile, Assert.Throws<MatchStorageException>(() => MatchFileInspector.Inspect(other)).Problem);
    }

    /// <summary>A saved copy in the matches folder is copied under a new name, and a <c>.sqlite</c> file there is opened in place.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a <c>.agentwars</c> file is never written to, wherever it lies.</para>
    /// <para>When to use: Run it after a change to the copy preparation.</para>
    /// <para>Expected outcome: A new path and a new match id for the copy, the original unchanged, and the same path for the other file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASavedCopyInTheMatchesFolderIsCopiedAndASqliteFileIsOpenedInPlace()
    {
        await using MatchDatabase database = await MatchDatabase.CreateAsync(_folder.Path, _map, TestContext.Current.CancellationToken);
        database.Append(Step(1));
        string saved = Path.Combine(_folder.Path, "saved.agentwars");
        await database.SaveCopyAsync(saved, TestContext.Current.CancellationToken);
        string plain = Path.Combine(_folder.Path, "plain.sqlite");
        await database.SaveCopyAsync(plain, TestContext.Current.CancellationToken);
        byte[] before = await File.ReadAllBytesAsync(saved, TestContext.Current.CancellationToken);

        string copied = await MatchFileCopy.PrepareAsync(saved, _folder.Path, TestContext.Current.CancellationToken);
        string inPlace = await MatchFileCopy.PrepareAsync(plain, _folder.Path, TestContext.Current.CancellationToken);

        Assert.NotEqual(saved, copied);
        Assert.EndsWith(".sqlite", copied, StringComparison.Ordinal);
        Assert.NotEqual(MatchIdOf(saved), MatchIdOf(copied));
        Assert.Equal(before, await File.ReadAllBytesAsync(saved, TestContext.Current.CancellationToken));
        Assert.Equal(plain, inPlace);
    }
}
