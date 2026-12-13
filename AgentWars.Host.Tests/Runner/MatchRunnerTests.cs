using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests the console program's three modes through the public runner.</summary>
/// <remarks>
/// <para>Purpose: Proves a whole match plays to its end in each mode, without starting the program.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchRunnerTests
{
    /// <summary>Two seat lists play ten turns in one process.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the runner wires the session and one player for each human seat.</para>
    /// <para>When to use: Run it after a change to the runner or one of its modes.</para>
    /// <para>Expected outcome: Ten turns are reported for both lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The seat list, h for human and a for AI.</param>
    [Theory]
    [InlineData("hh")]
    [InlineData("hah")]
    [InlineData("haha")]
    public async Task LocalModePlaysTenTurns(string kinds)
    {
        using var folder = new TemporaryFolder();
        var options = new RunnerOptions
        {
            Mode = RunnerMode.Local,
            Seats = [.. kinds.Select(letter => letter == 'h' ? SeatKind.Human : SeatKind.Ai)],
            Turns = 10,
            Seed = 1,
            MapId = "western_europe",
            MatchesFolder = folder.Path,
            LogLevel = LogLevel.Info,
        };

        int turns = await MatchRunner.RunAsync(options, TestContext.Current.CancellationToken);

        Assert.Equal(10, turns);
    }

    /// <summary>Host mode and join mode finish one match together over a socket.</summary>
    /// <remarks>
    /// <para>Purpose: Proves both modes without starting a process. The joiner retries, so the order in which they start does not matter.</para>
    /// <para>When to use: Run it after a change to the runner or one of its modes.</para>
    /// <para>Expected outcome: Both report three turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task HostAndJoinModesFinishOneMatch()
    {
        using var folder = new TemporaryFolder();
        // A listener on port 0 finds a port that is free, because the joiner must know it in advance.
        int port;
        using (var probe = new SocketListener(0))
        {
            port = probe.Port;
        }

        string portText = port.ToString(CultureInfo.InvariantCulture);
        RunnerOptions host = RunnerOptions.Parse(["host", "--seats", "human,human,ai", "--turns", "3", "--map", "western_europe", "--matches", folder.Path, "--port", portText]);
        RunnerOptions join = RunnerOptions.Parse(["join", "--seat", "2", "--port", portText]);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(30));

        int[] turns = await Task.WhenAll(MatchRunner.RunAsync(host, limit.Token), MatchRunner.RunAsync(join, limit.Token));

        Assert.Equal([3, 3], turns);
        Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));
    }

    /// <summary>A finished local match leaves one file that reads back as the ended match.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the runner gives the session a store, and closes it after the match.</para>
    /// <para>When to use: Run it after a change to the runner or the storage.</para>
    /// <para>Expected outcome: One file, holding an ended match on turn 4 after three turns, with no journal beside it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task FinishedLocalMatchLeavesOneFileThatReadsAsEnded()
    {
        using var folder = new TemporaryFolder();
        RunnerOptions options = RunnerOptions.Parse(["local", "--seats", "human,ai", "--turns", "3", "--map", "western_europe", "--matches", folder.Path]);

        await MatchRunner.RunAsync(options, TestContext.Current.CancellationToken);

        string file = Assert.Single(Directory.GetFiles(folder.Path));
        GameMap map = await PackFolders.LoadAsync(options, options.MapId);
        MatchState state = MatchStateReader.Read(file, map);
        Assert.Equal(MatchPhase.Ended, state.Phase);
        Assert.Equal(4, state.TurnNumber);
    }

    /// <summary>A folder that cannot be made ends the match before any turn is played.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a storage problem at the start is a storage exception that names the folder.</para>
    /// <para>When to use: Run it after a change to the runner or the storage.</para>
    /// <para>Expected outcome: A MatchStorageException naming the folder, and no file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task FolderThatCannotBeMadeEndsTheMatchBeforeItStarts()
    {
        using var folder = new TemporaryFolder();
        string blocker = Path.Combine(folder.Path, "blocker");
        await File.WriteAllTextAsync(blocker, "x", TestContext.Current.CancellationToken);
        RunnerOptions options = RunnerOptions.Parse(["local", "--turns", "3", "--map", "western_europe", "--matches", blocker]);

        MatchStorageException exception = await Assert.ThrowsAsync<MatchStorageException>(() => MatchRunner.RunAsync(options, TestContext.Current.CancellationToken));

        Assert.Contains(blocker, exception.Message, StringComparison.Ordinal);
    }

    /// <summary>A cancelled match still closes its file.</summary>
    /// <remarks>
    /// <para>Purpose: Proves closing works after Ctrl+C and after a failed session.</para>
    /// <para>When to use: Run it after a change to the runner or the storage.</para>
    /// <para>Expected outcome: A cancellation, and a file that can be opened, because nothing holds its lock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancelledMatchStillClosesItsFile()
    {
        using var folder = new TemporaryFolder();
        RunnerOptions options = RunnerOptions.Parse(["local", "--seats", "human,ai", "--turns", "50", "--map", "western_europe", "--matches", folder.Path]);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        Task<int> running = MatchRunner.RunAsync(options, limit.Token);
        while (Directory.GetFiles(folder.Path, "*.sqlite").Length == 0)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        await limit.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);

        string file = Assert.Single(Directory.GetFiles(folder.Path));
        GameMap map = await PackFolders.LoadAsync(options, options.MapId);
        Assert.True(MatchStateReader.Read(file, map).TurnNumber >= 1);
    }
}
