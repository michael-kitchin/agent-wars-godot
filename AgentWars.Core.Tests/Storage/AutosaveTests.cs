using System.Security.Cryptography;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests automatic saves: their names, their pruning and when the writer makes one.</summary>
/// <remarks>
/// <para>Purpose: Proves that six saves leave five, that a file that is not an automatic save is never deleted, that the file just written stays when the clock went back, and that the writer saves once for each new step, never for a load alone, and survives a folder it cannot write.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes, every time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AutosaveTests
{
    /// <summary>Makes a state on one turn.</summary>
    private static MatchState Turn(int number) => StoredStates.TwoSeats() with { TurnNumber = number };

    /// <summary>Makes a step of one turn with no events.</summary>
    private static MatchStep Step(int number) => new(Turn(number), [], false);

    /// <summary>Lists the file names of a folder in name order.</summary>
    private static string[] Names(string folder) => [.. Directory.GetFiles(folder).Select(file => Path.GetFileName(file)).Order(StringComparer.Ordinal)];

    /// <summary>The names are in UTC, sort by time and carry the battle's turn inside a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Pruning sorts by name, so the name must order by time.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The documented form, with the part for a battle, and a later time sorts later.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANameSortsByTimeAndNamesTheBattleTurn()
    {
        var clock = new SettableTimeProvider();
        var folder = new AutosaveFolder("matches", clock);

        string first = Path.GetFileName(folder.NextPath(3, null));
        clock.Advance(TimeSpan.FromMilliseconds(1));
        string second = Path.GetFileName(folder.NextPath(4, 2));

        Assert.Equal("autosave-20260102-030405-000-turn-3.sqlite", first);
        Assert.Equal("autosave-20260102-030405-001-turn-4-battle-turn-2.sqlite", second);
        Assert.True(string.CompareOrdinal(first, second) < 0);
        Assert.True(AutosaveFolder.IsAutosaveName(first) && AutosaveFolder.IsAutosaveName(second));
        Assert.Equal("matches", Path.GetDirectoryName(folder.Path));
    }

    /// <summary>Six saves leave the newest five, and a foreign file with a similar name stays.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the pruning rule and that only the exact form is touched.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The oldest save is gone and the foreign files are untouched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSavesLeaveFiveAndAForeignFileStays()
    {
        using var temporary = new TemporaryFolder();
        var clock = new SettableTimeProvider();
        var folder = new AutosaveFolder(temporary.Path, clock);
        Directory.CreateDirectory(folder.Path);
        string[] foreign = ["autosave-20260102-030405-000-turn-3.sqlite.bak", "autosave-notes.sqlite", "my-autosave-20260102-030405-000-turn-3.sqlite"];
        foreach (string name in foreign)
        {
            File.WriteAllText(Path.Combine(folder.Path, name), "keep");
        }

        string last = string.Empty;
        for (int turn = 1; turn <= 6; turn++)
        {
            last = folder.NextPath(turn, null);
            File.WriteAllText(last, "save");
            folder.Prune(last);
            clock.Advance(TimeSpan.FromSeconds(1));
        }

        string[] saves = [.. Names(folder.Path).Where(AutosaveFolder.IsAutosaveName)];
        Assert.Equal(5, saves.Length);
        Assert.DoesNotContain(saves, name => name.EndsWith("-turn-1.sqlite", StringComparison.Ordinal));
        Assert.All(foreign, name => Assert.True(File.Exists(Path.Combine(folder.Path, name))));
    }

    /// <summary>The file just written stays when the computer's clock went back.</summary>
    /// <remarks>
    /// <para>Purpose: A name from a clock that went back sorts below the old saves, and would be the first deleted.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The new file stays, and five others are not kept beside it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFileJustWrittenStaysWhenTheClockWentBack()
    {
        using var temporary = new TemporaryFolder();
        var clock = new SettableTimeProvider();
        var folder = new AutosaveFolder(temporary.Path, clock);
        Directory.CreateDirectory(folder.Path);
        for (int turn = 1; turn <= 5; turn++)
        {
            File.WriteAllText(folder.NextPath(turn, null), "old");
            clock.Advance(TimeSpan.FromSeconds(1));
        }

        clock.Advance(TimeSpan.FromDays(-1));
        string back = folder.NextPath(6, null);
        File.WriteAllText(back, "new");
        folder.Prune(back);

        Assert.True(File.Exists(back));
        Assert.Equal(5, Names(folder.Path).Length);
    }

    /// <summary>The writer saves once for each step that is awaited, and a step is not saved twice.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the key of a step and the pruning by the writer.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One file after the first step, none more after a flush with nothing new, and five after seven steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheWriterSavesOncePerAwaitedStep()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var temporary = new TemporaryFolder();
        var folder = new AutosaveFolder(temporary.Path, new SettableTimeProvider());
        await using MatchDatabase database = await MatchDatabase.CreateAsync(temporary.Path, map, TestContext.Current.CancellationToken, folder);

        database.Append(Step(1));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        await database.FlushAsync(TestContext.Current.CancellationToken);
        Assert.Single(Names(folder.Path));

        database.Append(Step(1));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        Assert.Single(Names(folder.Path));

        for (int turn = 2; turn <= 7; turn++)
        {
            database.Append(Step(turn));
            await database.FlushAsync(TestContext.Current.CancellationToken);
        }

        Assert.Equal(5, Names(folder.Path).Length);
        Assert.EndsWith("-turn-7.sqlite", Names(folder.Path)[^1], StringComparison.Ordinal);
        Assert.Equal(7, MatchStateReader.Read(Path.Combine(folder.Path, Names(folder.Path)[^1]), map).TurnNumber);
    }

    /// <summary>A load alone writes no automatic save, and the next step does.</summary>
    /// <remarks>
    /// <para>Purpose: Opening a match sets the saved key to the loaded step.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No file after the open and a flush, and one after the next step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALoadAloneWritesNoAutomaticSave()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var temporary = new TemporaryFolder();
        string path;
        await using (MatchDatabase first = await MatchDatabase.CreateAsync(temporary.Path, map, TestContext.Current.CancellationToken))
        {
            first.Append(Step(3));
            await first.FlushAsync(TestContext.Current.CancellationToken);
            path = first.FilePath;
        }

        var folder = new AutosaveFolder(temporary.Path, new SettableTimeProvider());
        (MatchDatabase database, _) = await MatchDatabase.OpenAsync(path, map, TestContext.Current.CancellationToken, folder);
        await using (database)
        {
            database.Append(Step(3));
            await database.FlushAsync(TestContext.Current.CancellationToken);
            Assert.False(Directory.Exists(folder.Path));

            database.Append(Step(4));
            await database.FlushAsync(TestContext.Current.CancellationToken);
            Assert.Single(Names(folder.Path));
        }
    }

    /// <summary>A folder that cannot be written does not stop the match file.</summary>
    /// <remarks>
    /// <para>Purpose: A failed automatic save is logged and changes nothing else.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The flush and the close succeed, and the match file holds the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnUnwritableFolderDoesNotStopTheMatchFile()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var temporary = new TemporaryFolder();
        string matches = Path.Combine(temporary.Path, "matches");
        Directory.CreateDirectory(matches);
        File.WriteAllText(Path.Combine(matches, AutosaveFolder.FolderName), "a file where the folder should be");
        MatchDatabase database = await MatchDatabase.CreateAsync(matches, map, TestContext.Current.CancellationToken, new AutosaveFolder(matches));

        database.Append(Step(2));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        database.Append(Step(3));
        await database.FlushAsync(TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.Equal(3, MatchStateReader.Read(database.FilePath, map).TurnNumber);
    }

    /// <summary>Loading an automatic save copies it into the matches folder and leaves it unchanged.</summary>
    /// <remarks>
    /// <para>Purpose: A load writes to its own copy, so the five saves stay as they were.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The copy is in the matches folder, and the save has the same bytes after the load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task LoadingAnAutomaticSaveLeavesItUnchanged()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var temporary = new TemporaryFolder();
        var folder = new AutosaveFolder(temporary.Path, new SettableTimeProvider());
        await using (MatchDatabase database = await MatchDatabase.CreateAsync(temporary.Path, map, TestContext.Current.CancellationToken, folder))
        {
            database.Append(Step(2));
            await database.FlushAsync(TestContext.Current.CancellationToken);
        }

        string save = Directory.GetFiles(folder.Path).Single();
        byte[] before = SHA256.HashData(File.ReadAllBytes(save));
        string copy = await MatchFileCopy.PrepareAsync(save, temporary.Path, TestContext.Current.CancellationToken);
        (MatchDatabase opened, MatchState state) = await MatchDatabase.OpenAsync(copy, map, TestContext.Current.CancellationToken, folder);
        opened.Append(Step(3));
        await opened.DisposeAsync();

        Assert.NotEqual(save, copy);
        Assert.Equal(temporary.Path, Path.GetDirectoryName(copy));
        Assert.Equal(2, state.TurnNumber);
        Assert.Equal(before, SHA256.HashData(File.ReadAllBytes(save)));
    }
}
