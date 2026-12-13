using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the background writer.</summary>
/// <remarks>
/// <para>Purpose: Proves the host never waits for the disk, the newest state wins, a failed write can be repaired, and a copy can be read while the match runs.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes, every time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchDatabaseTests
{
    /// <summary>Makes the state of a turn.</summary>
    private static MatchState Turn(int number) => StoredStates.TwoSeats() with { TurnNumber = number };

    /// <summary>Makes a state that breaks the treasury check.</summary>
    private static MatchState Broken(int number) => Turn(number).WithSeat(new SeatId(1), seat => seat with { Credits = -5 });

    /// <summary>Three turns stored without waiting leave the last one in the file.</summary>
    /// <remarks><para>Purpose: Proves the newest state wins and disposal writes it.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: Turn 3 is read back.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task LastOfThreeStoredTurnsIsInTheFile()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Store(Turn(1));
        database.Store(Turn(2));
        database.Store(Turn(3));
        await database.DisposeAsync();
        Assert.Equal(3, MatchStateReader.Read(database.FilePath, map).TurnNumber);
        Assert.Empty(Directory.GetFiles(folder.Path, "*-journal"));
    }

    /// <summary>A failed write throws from the flush, and a good state stored next repairs the file.</summary>
    /// <remarks><para>Purpose: Proves rollback, the report and the repair.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: A storage exception, then the good turn in the file.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task FailedWriteIsReportedAndRepairedByTheNextStore()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Store(Turn(1));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        database.Store(Broken(2));
        await Assert.ThrowsAsync<MatchStorageException>(() => database.FlushAsync(TestContext.Current.CancellationToken));
        database.Store(Turn(3));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        string copy = Path.Combine(folder.Path, "after.sqlite");
        await database.SaveCopyAsync(copy, TestContext.Current.CancellationToken);
        Assert.Equal(3, MatchStateReader.Read(copy, map).TurnNumber);
    }

    /// <summary>A failed write rolls back, so the file still holds the turn before it.</summary>
    /// <remarks><para>Purpose: Proves the file always holds one complete turn.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: Turn 1 is read from a copy after the failure.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task FailedWriteLeavesTheTurnBeforeIt()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Store(Turn(1));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        database.Store(Broken(2));
        await Assert.ThrowsAsync<MatchStorageException>(() => database.SaveCopyAsync(Path.Combine(folder.Path, "never.sqlite"), TestContext.Current.CancellationToken));
        Assert.False(File.Exists(Path.Combine(folder.Path, "never.sqlite")));
        database.Store(Turn(1));
        string copy = Path.Combine(folder.Path, "ok.sqlite");
        await database.SaveCopyAsync(copy, TestContext.Current.CancellationToken);
        Assert.Equal(1, MatchStateReader.Read(copy, map).TurnNumber);
    }

    /// <summary>A copy made while the file is open can be read and equals the state, and saving twice replaces it.</summary>
    /// <remarks><para>Purpose: Proves the copy through the writer's own connection.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: The first copy has turn 2 and the second turn 4, with no partial files left.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task CopyWhileOpenEqualsTheStateAndSavingTwiceReplacesIt()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        string target = Path.Combine(folder.Path, "saved.sqlite");
        MatchState second = Turn(2);
        database.Store(second);
        await database.SaveCopyAsync(target, TestContext.Current.CancellationToken);
        Assert.Null(StateWalker.FirstDifference(second, MatchStateReader.Read(target, map)));
        database.Store(Turn(4));
        await database.SaveCopyAsync(target, TestContext.Current.CancellationToken);
        Assert.Equal(4, MatchStateReader.Read(target, map).TurnNumber);
        Assert.Empty(Directory.GetFiles(folder.Path, "*.partial"));
    }

    /// <summary>A copy to a missing folder fails and leaves no partial file, and the match's own path is refused.</summary>
    /// <remarks><para>Purpose: Proves the failure cleanup and the guard.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: Storage exceptions, and the writer still works.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task CopyToMissingFolderFailsCleanlyAndOwnPathIsRefused()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Store(Turn(1));
        string missing = Path.Combine(folder.Path, "nowhere", "copy.sqlite");
        await Assert.ThrowsAsync<MatchStorageException>(() => database.SaveCopyAsync(missing, TestContext.Current.CancellationToken));
        Assert.Empty(Directory.GetFiles(folder.Path, "*.partial", SearchOption.AllDirectories));
        await Assert.ThrowsAsync<MatchStorageException>(() => database.SaveCopyAsync(database.FilePath, TestContext.Current.CancellationToken));
        string good = Path.Combine(folder.Path, "good.sqlite");
        await database.SaveCopyAsync(good, TestContext.Current.CancellationToken);
        Assert.Equal(1, MatchStateReader.Read(good, map).TurnNumber);
    }

    /// <summary>Two databases in the same folder work side by side.</summary>
    /// <remarks><para>Purpose: Proves the names and locks do not clash.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: Each file holds its own turn.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task TwoDatabasesInOneFolderWorkSideBySide()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase first = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        MatchDatabase second = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        first.Store(Turn(5));
        second.Store(Turn(6));
        await first.DisposeAsync();
        await second.DisposeAsync();
        Assert.NotEqual(first.FilePath, second.FilePath);
        Assert.Equal(5, MatchStateReader.Read(first.FilePath, map).TurnNumber);
        Assert.Equal(6, MatchStateReader.Read(second.FilePath, map).TurnNumber);
    }

    /// <summary>Disposing twice is fine, a store after disposal is dropped, and a flush after it throws.</summary>
    /// <remarks><para>Purpose: Proves the closing rules.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: No exception from the store or the second dispose.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task ClosingRulesHold()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Store(Turn(1));
        await database.DisposeAsync();
        await database.DisposeAsync();
        database.Store(Turn(9));
        await Assert.ThrowsAsync<MatchStorageException>(() => database.FlushAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, MatchStateReader.Read(database.FilePath, map).TurnNumber);
    }

    /// <summary>Disposal does not throw for a state that cannot be written.</summary>
    /// <remarks><para>Purpose: Proves the error is logged and not thrown.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: The file holds the turn before.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task DisposeDoesNotThrowForAFailedWrite()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Store(Turn(1));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        database.Store(Broken(2));
        await database.DisposeAsync();
        Assert.Equal(1, MatchStateReader.Read(database.FilePath, map).TurnNumber);
    }

    /// <summary>A cancelled flush stops the wait and the writer keeps working.</summary>
    /// <remarks><para>Purpose: Proves cancellation does not damage the writer.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: A cancellation, and a later flush works.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task CancelledFlushStopsTheWaitOnly()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Store(Turn(1));
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => database.FlushAsync(cancelled.Token));
        database.Store(Turn(2));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        string copy = Path.Combine(folder.Path, "c.sqlite");
        await database.SaveCopyAsync(copy, TestContext.Current.CancellationToken);
        Assert.Equal(2, MatchStateReader.Read(copy, map).TurnNumber);
    }

    /// <summary>A folder that is a file gives a storage exception, and no file is made.</summary>
    /// <remarks><para>Purpose: Proves the creation failure.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: A storage exception.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task FolderThatIsAFileFailsCreation()
    {
        using var folder = new TemporaryFolder();
        string blocker = Path.Combine(folder.Path, "blocker");
        await File.WriteAllTextAsync(blocker, "x", TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<MatchStorageException>(() => MatchDatabase.CreateAsync(blocker, StoredStates.Map("caribbean"), TestContext.Current.CancellationToken));
    }

    /// <summary>A burst of stores leaves the newest turn.</summary>
    /// <remarks><para>Purpose: Proves the single slot keeps the newest state under a burst.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: Turn 400 is in the file.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task BurstOfStoresLeavesTheNewestTurn()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        MatchState[] states = [.. Enumerable.Range(1, 400).Select(Turn)];
        foreach (MatchState state in states)
        {
            database.Store(state);
        }

        await database.DisposeAsync();
        Assert.Equal(400, MatchStateReader.Read(database.FilePath, map).TurnNumber);
    }
}
