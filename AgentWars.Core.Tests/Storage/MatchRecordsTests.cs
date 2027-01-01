using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Timelines;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the recorder's table, its queue and its frames.</summary>
/// <remarks>
/// <para>Purpose: Proves that a step is atomic, that no step is dropped or written twice, that frames give back the stored states, and that a payload that cannot be written never blocks the file.</para>
/// <para>When to use: Run it after a change to the records table, the store queue or the frames.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchRecordsTests
{
    /// <summary>The history tables that a frame leaves out, written again here so that the test notices a change.</summary>
    private static readonly string[] KeptWhole = ["turn_notes_history", "side_messages", "commander_propaganda", "relations_history", "statistics_history"];

    /// <summary>Makes a state on one turn.</summary>
    private static MatchState Turn(int number) => StoredStates.TwoSeats() with { TurnNumber = number };

    /// <summary>Makes a step of one turn with a frame.</summary>
    private static MatchStep Step(int number, params MatchRecord[] records) => new(Turn(number), [.. records], true);

    /// <summary>Reads one number from a closed file.</summary>
    private static long Count(string path, string sql)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)(command.ExecuteScalar() ?? 0L);
    }

    /// <summary>Two hundred steps appended at once are all in the file, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the queue drops nothing when the writer is behind and the database is closed at once.</para>
    /// <para>When to use: Run it after a change to the queue.</para>
    /// <para>Expected outcome: 200 frames, <c>s1</c> to <c>s200</c>, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoHundredStepsAppendedAtOnceAreAllInTheFileInOrder()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        for (int turn = 1; turn <= 200; turn++)
        {
            database.Append(Step(turn, new MatchRecord(new StepKey(turn, null, 0), "note", null, new { Turn = turn })));
        }

        await database.DisposeAsync();

        using MatchRecordReader reader = MatchRecordReader.Open(database.FilePath);
        Assert.Equal(Enumerable.Range(1, 200).Select(turn => new StepKey(turn, null, 0)), reader.Steps);
        Assert.Equal(200, Count(database.FilePath, "SELECT COUNT(*) FROM match_records WHERE kind = 'frame'"));
        Assert.Equal(200, Count(database.FilePath, "SELECT COUNT(*) FROM match_records WHERE kind = 'event'"));
        Assert.Equal(200, MatchStateReader.Read(database.FilePath, map).TurnNumber);
    }

    /// <summary>A failed write keeps its step and the ones behind it, which are then written once each, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a step leaves the queue only through its own commit.</para>
    /// <para>When to use: Run it after a change to the writer.</para>
    /// <para>Expected outcome: Three steps, in order, each once, and an atomic failure leaves no half step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedWriteKeepsItsStepsAndTheyAreWrittenOnceInOrder()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        bool failing = true;
        database.BeforeCommit = _ =>
        {
            // The rows of the step were already written when this fails, so a step that is not atomic would be in the file twice.
            if (Volatile.Read(ref failing))
            {
                throw new InvalidOperationException("a test failure");
            }
        };
        for (int turn = 1; turn <= 3; turn++)
        {
            database.Append(Step(turn, new MatchRecord(new StepKey(turn, null, 0), "note", null, new { Turn = turn })));
        }

        await Assert.ThrowsAsync<MatchStorageException>(() => database.FlushAsync(TestContext.Current.CancellationToken));
        Volatile.Write(ref failing, false);
        await database.FlushAsync(TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        using MatchRecordReader reader = MatchRecordReader.Open(database.FilePath);
        Assert.Equal([new StepKey(1, null, 0), new StepKey(2, null, 0), new StepKey(3, null, 0)], reader.Steps);
        Assert.Equal(3, Count(database.FilePath, "SELECT COUNT(*) FROM match_records WHERE kind = 'event'"));
        Assert.Equal(3, Count(database.FilePath, "SELECT COUNT(*) FROM match_records WHERE kind = 'frame'"));
        Assert.Equal(3, MatchStateReader.Read(database.FilePath, map).TurnNumber);
    }

    /// <summary>A match that plays faster than its file is written waits for the file.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the number of steps that a crash can lose stays small.</para>
    /// <para>When to use: Run it after a change to the queue or the writer.</para>
    /// <para>Expected outcome: The wait is open while too many steps wait to be written, and ends once the writer caught up. Every step is in the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASessionWaitsWhileTooManyStepsAreNotWritten()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        using var gate = new ManualResetEventSlim();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.BeforeCommit = _ => gate.Wait(TestContext.Current.CancellationToken);
        Assert.True(database.WaitForRoomAsync(TestContext.Current.CancellationToken).IsCompletedSuccessfully);
        for (int turn = 1; turn <= 8; turn++)
        {
            database.Append(Step(turn));
        }

        Task room = database.WaitForRoomAsync(TestContext.Current.CancellationToken);
        Assert.False(room.IsCompleted);
        gate.Set();
        await room;
        await database.DisposeAsync();

        Assert.Equal(8, Count(database.FilePath, "SELECT COUNT(*) FROM match_records WHERE kind = 'frame'"));
    }

    /// <summary>A file that cannot be written holds no match back.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a full or broken disk costs the file and not the match.</para>
    /// <para>When to use: Run it after a change to the queue or the writer.</para>
    /// <para>Expected outcome: The wait ends while the writes fail, and again after the database was closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFileThatCannotBeWrittenHoldsNoMatchBack()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.BeforeCommit = _ => throw new InvalidOperationException("a test failure");
        for (int turn = 1; turn <= 8; turn++)
        {
            database.Append(Step(turn));
        }

        // The limit is only a net, so that a wait that never ends fails the test and does not hang it.
        await database.WaitForRoomAsync(TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);
        await Record.ExceptionAsync(async () => await database.DisposeAsync());
        Task afterClose = database.WaitForRoomAsync(TestContext.Current.CancellationToken);

        Assert.True(afterClose.IsCompletedSuccessfully);
    }

    /// <summary>The newer of a step and a loose state is written last.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Append</c> after <c>Store</c> ends with the step's state, and <c>Store</c> after <c>Append</c> ends with the stored state.</para>
    /// <para>When to use: Run it after a change to the queue.</para>
    /// <para>Expected outcome: The turn numbers say which state the file ended with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheNewerOfAStepAndALooseStateEndsTheFile()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase first = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        first.Store(Turn(5));
        first.Append(Step(6));
        await first.DisposeAsync();
        MatchDatabase second = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        second.Append(Step(6));
        second.Store(Turn(7));
        await second.DisposeAsync();

        Assert.Equal(6, MatchStateReader.Read(first.FilePath, map).TurnNumber);
        Assert.Equal(7, MatchStateReader.Read(second.FilePath, map).TurnNumber);
    }

    /// <summary>A payload with no JSON form is replaced by a failed event and the file is still written.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a bad payload does not block the file, and that its text is not logged.</para>
    /// <para>When to use: Run it after a change to the record writer.</para>
    /// <para>Expected outcome: A <c>record_failed</c> event that names the lost type, and the state in the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APayloadThatCannotBeWrittenIsReplacedByAFailedEvent()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        var cyclic = new Cyclic();
        cyclic.Self = cyclic;
        database.Append(Step(1, new MatchRecord(new StepKey(1, null, 0), "odd_event", null, cyclic)));
        await database.DisposeAsync();

        using MatchRecordReader reader = MatchRecordReader.Open(database.FilePath);
        RecordRow row = Assert.Single(reader.EventsOf(new StepKey(1, null, 0)));
        Assert.Equal("record_failed", row.Type);
        Assert.Equal("odd_event", reader.Payload<MatchRecordsTable.FailedRecord>(row).LostType);
        Assert.Equal(1, MatchStateReader.Read(database.FilePath, map).TurnNumber);
    }

    /// <summary>A payload of another version is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a record of a form this build does not know throws a storage exception.</para>
    /// <para>When to use: Run it after a change to the payload version.</para>
    /// <para>Expected outcome: A <see cref="MatchStorageException"/> with no path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APayloadOfAnotherVersionIsRefused()
    {
        byte[] bytes = RecordPayload.Pack(new { A = 1 });

        MatchStorageException refused = Assert.Throws<MatchStorageException>(() => RecordPayload.Unpack<object>(bytes, RecordPayload.Version + 1));

        Assert.Contains("does not know", refused.Message, StringComparison.Ordinal);
    }

    /// <summary>Keys read back as they were written.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the key text, including a battle's id with dashes.</para>
    /// <para>When to use: Run it after a change to the key.</para>
    /// <para>Expected outcome: <see cref="StepKey.TryParse"/> inverts <see cref="StepKey.ToString"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeysReadBackAsTheyWereWritten()
    {
        var plain = new StepKey(4, null, 0);
        var inBattle = new StepKey(5, new AgentWars.Core.Battles.BattleId("tb-8a2a1072b59ffff-5-1"), 3);

        Assert.Equal("s4", plain.ToString());
        Assert.Equal("s5-btb-8a2a1072b59ffff-5-1-t3", inBattle.ToString());
        Assert.Equal(plain, StepKey.TryParse("s4"));
        Assert.Equal(inBattle, StepKey.TryParse(inBattle.ToString()));
        Assert.Null(StepKey.TryParse("x4"));
        Assert.Null(StepKey.TryParse("s-b-t"));
    }

    /// <summary>A frame gives back every sample state, apart from the histories that the file keeps whole.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the frames cover every stored member of every sample.</para>
    /// <para>When to use: Run it after a change to a table or to the frames.</para>
    /// <para>Expected outcome: No difference between the frame's state and the stored state with the five histories removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFrameGivesBackEverySampleApartFromTheKeptHistories()
    {
        foreach ((string name, GameMap map, MatchState state) in StoredStates.All())
        {
            using var folder = new TemporaryFolder();
            MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
            database.Append(new MatchStep(state, [], true));
            await database.DisposeAsync();

            using var reader = MatchRecordReader.Open(database.FilePath);
            MatchState framed = reader.FrameAt(StepKey.Of(state), map);

            MatchState expected = WithoutKeptHistories(map, state);
            Assert.True(StateWalker.FirstDifference(expected, framed) is null, $"{name}: {StateWalker.FirstDifference(expected, framed)}");
        }
    }

    /// <summary>A copy made right after an append holds the step.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>SaveCopyAsync</c> waits for the queue.</para>
    /// <para>When to use: Run it after a change to the writer.</para>
    /// <para>Expected outcome: The copy holds the step's state and frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACopyRightAfterAnAppendHoldsTheStep()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Append(Step(4));
        string copy = Path.Combine(folder.Path, "copy.sqlite");

        await database.SaveCopyAsync(copy, TestContext.Current.CancellationToken);

        using MatchRecordReader reader = MatchRecordReader.Open(copy);
        Assert.Equal([new StepKey(4, null, 0)], reader.Steps);
        Assert.Equal(4, MatchStateReader.Read(copy, map).TurnNumber);
    }

    /// <summary>The marks list every frame with its place, and a limited read takes the frame before a place.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the two reads that the playback timeline uses.</para>
    /// <para>When to use: Run it after a change to the record reader.</para>
    /// <para>Expected outcome: Two marks of one step, in order, and the older frame when the newer one's place is the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheMarksListEveryFrameAndALimitedReadTakesTheOlderOne()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Append(new MatchStep(Turn(1) with { BattlesThisTurn = 5 }, [], true));
        database.Append(new MatchStep(Turn(1) with { BattlesThisTurn = 9 }, [], true));
        await database.DisposeAsync();

        using MatchRecordReader reader = MatchRecordReader.Open(database.FilePath);
        var step = new StepKey(1, null, 0);
        ImmutableArray<TimelineMark> marks = reader.FrameMarks();

        Assert.Equal([new TimelineStep(1, null, 0), new TimelineStep(1, null, 0)], marks.Select(mark => mark.Step));
        Assert.True(marks[0].Sequence < marks[1].Sequence);
        Assert.Equal(9, reader.FrameAt(step, map).BattlesThisTurn);
        Assert.Equal(5, reader.FrameAt(step, map, marks[1].Sequence).BattlesThisTurn);
    }

    /// <summary>Writes a state, empties the history tables and reads it back, which is what a frame should give.</summary>
    private static MatchState WithoutKeptHistories(GameMap map, MatchState state)
    {
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, map);
            MatchTables.Replace(file, map, state);
            foreach (string table in KeptWhole)
            {
                using SqliteCommand command = file.Connection.CreateCommand();
                command.CommandText = "DELETE FROM " + table;
                command.ExecuteNonQuery();
            }
        }

        return MatchStateReader.Read(path, map);
    }

    /// <summary>A payload that JSON cannot write, because it holds itself.</summary>
    private sealed class Cyclic
    {
        /// <summary>The object itself.</summary>
        public Cyclic? Self { get; set; }
    }
}
