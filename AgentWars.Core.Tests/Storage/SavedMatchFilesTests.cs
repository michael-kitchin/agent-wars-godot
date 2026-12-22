using AgentWars.Core.Maps;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the list of saved matches that the Load panel and Continue read.</summary>
/// <remarks>
/// <para>Purpose: Proves the order, the count, the folders and files that are left out, and the limit of Continue's scan.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SavedMatchFilesTests : IDisposable
{
    /// <summary>The folder of a test's files.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The map of every file here.</summary>
    private readonly GameMap _map = StoredStates.Map("caribbean");

    /// <summary>Removes the folder.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves nothing behind.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The folder is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => _folder.Dispose();

    /// <summary>Writes a match file for a turn, gives it a write time and an extension, and can mark it finished.</summary>
    private async Task<string> WriteAsync(string folder, int turn, int minutesAgo, string extension = ".sqlite", bool finished = false)
    {
        MatchDatabase database = await MatchDatabase.CreateAsync(folder, _map, TestContext.Current.CancellationToken);
        database.Store(StoredStates.TwoSeats() with { TurnNumber = turn });
        await database.DisposeAsync();
        string path = database.FilePath;
        if (finished)
        {
            using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWrite));
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "INSERT INTO game_config (key, value) VALUES ('game_over', '1')";
            command.ExecuteNonQuery();
        }

        SqliteConnection.ClearAllPools();
        string target = Path.ChangeExtension(path, extension);
        if (!string.Equals(target, path, StringComparison.Ordinal))
        {
            File.Move(path, target);
        }

        File.SetLastWriteTimeUtc(target, DateTime.UtcNow.AddMinutes(-minutesAgo));
        return target;
    }

    /// <summary>The files come newest first, limited to the count, from both extensions.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the order, the count and that the autosaves folder and other files are left out.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The three newest files, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheNewestComeFirstAndOnlyTheFolderItselfIsRead()
    {
        string oldest = await WriteAsync(_folder.Path, 1, 50);
        string middle = await WriteAsync(_folder.Path, 2, 30, ".agentwars");
        string newest = await WriteAsync(_folder.Path, 3, 10);
        await WriteAsync(Path.Combine(_folder.Path, "autosaves"), 9, 1);
        File.WriteAllText(Path.Combine(_folder.Path, "notes.txt"), "not a match");

        Assert.Equal([newest, middle, oldest], SavedMatchFiles.Newest(_folder.Path, 8).Select(file => file.Path));
        Assert.Equal([newest, middle], SavedMatchFiles.Newest(_folder.Path, 2).Select(file => file.Path));
        Assert.Equal(3, SavedMatchFiles.Newest(_folder.Path, 8)[0].Header.TurnNumber);
    }

    /// <summary>A file that cannot be read is skipped and a missing folder is empty.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a damaged file never hides the others, and that the list does not fail.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the readable file is listed, and the missing folder gives nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ADamagedFileIsSkippedAndAMissingFolderIsEmpty()
    {
        string good = await WriteAsync(_folder.Path, 2, 30);
        string damaged = Path.Combine(_folder.Path, "damaged.sqlite");
        File.WriteAllText(damaged, "this is not a database");
        File.SetLastWriteTimeUtc(damaged, DateTime.UtcNow);

        Assert.Equal([good], SavedMatchFiles.Newest(_folder.Path, 8).Select(file => file.Path));
        Assert.Empty(SavedMatchFiles.Newest(Path.Combine(_folder.Path, "missing"), 8));
        Assert.Null(SavedMatchFiles.NewestUnfinished(Path.Combine(_folder.Path, "missing"), 40));
    }

    /// <summary>Continue finds the newest unfinished file, and its scan limit counts the files it inspects.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that finished matches in front do not hide an unfinished one inside the limit, and that the limit stops the scan.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unfinished file behind two finished ones is found with a limit of three and not with a limit of two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ContinueSkipsFinishedMatchesWithinItsScanLimit()
    {
        string unfinished = await WriteAsync(_folder.Path, 4, 30);
        await WriteAsync(_folder.Path, 7, 20, finished: true);
        await WriteAsync(_folder.Path, 8, 10, finished: true);

        Assert.Equal(unfinished, SavedMatchFiles.NewestUnfinished(_folder.Path, 3)?.Path);
        Assert.Null(SavedMatchFiles.NewestUnfinished(_folder.Path, 2));
        Assert.True(SavedMatchFiles.Newest(_folder.Path, 8)[0].Header.IsFinished);
    }

    /// <summary>Continue leaves out a file that the caller cannot open.</summary>
    /// <remarks>
    /// <para>Purpose: A match on a map that is not installed would fail on the loading screen, so Continue must pass over it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A filter that refuses the newest unfinished file gives the next one, and a filter that refuses all gives null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ContinuePassesOverAFileThatTheCallerCannotOpen()
    {
        string older = await WriteAsync(_folder.Path, 4, 30);
        string newer = await WriteAsync(_folder.Path, 5, 10);

        Assert.Equal(newer, SavedMatchFiles.NewestUnfinished(_folder.Path, 40)?.Path);
        Assert.Equal(older, SavedMatchFiles.NewestUnfinished(_folder.Path, 40, file => file.Path != newer)?.Path);
        Assert.Null(SavedMatchFiles.NewestUnfinished(_folder.Path, 40, _ => false));
    }
}
