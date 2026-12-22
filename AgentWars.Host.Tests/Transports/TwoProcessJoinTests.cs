using System.Diagnostics;
using AgentWars.Core.Maps;
using AgentWars.Core.Storage;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Plays a match whose host and whose players are all separate programs.</summary>
/// <remarks>
/// <para>Purpose: Proves that the console's join mode takes a seat in the lobby of a dedicated host, that the player in control starts the match, that every program ends by itself, and that a stop signal leaves a match file that loads.</para>
/// <para>When to use: Runs in the category TwoProcess, which targeted runs leave out. The pull request checks run it.</para>
/// <para>Expected outcome: All tests pass, or are skipped where the system cannot send the signal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Trait("Category", "TwoProcess")]
public sealed class TwoProcessJoinTests
{
    /// <summary>The longest that a whole test may take, which only catches a hang.</summary>
    private static readonly TimeSpan MatchLimit = TimeSpan.FromMinutes(3);

    /// <summary>The host's settings: two human seats, a map and a limit of turns.</summary>
    private const string Settings = """{ "port": 0, "map": "western_europe", "turns": 2, "seats": [{ "kind": "human" }, { "kind": "human" }] }""";

    /// <summary>Two joined programs take the seats, one starts the match, and the host and both players end with code 0.</summary>
    [Fact]
    public async Task TwoJoinedProgramsTakeSeatsStartAndEndByThemselves()
    {
        using var folder = new TemporaryFolder();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(MatchLimit);
        List<ChildProcess> processes = [];
        try
        {
            (ChildProcess host, string port) = await StartHostAsync(folder, Settings, processes, limit.Token);
            ChildProcess first = StartJoiner(1, port, processes);
            ChildProcess second = StartJoiner(2, port, processes);

            int[] exitCodes = await Task.WhenAll(processes.Select(process => process.WaitForExitAsync(limit.Token)));

            Assert.All(exitCodes, code => Assert.Equal(0, code));
            Assert.Contains("The match ended", host.Output);
            Assert.Contains(first.Output, line => line.Contains("seat1 finished", StringComparison.Ordinal));
            Assert.Contains(second.Output, line => line.Contains("seat2 finished", StringComparison.Ordinal));
            Assert.Single(Directory.GetFiles(Path.Combine(folder.Path, "matches"), "*.sqlite"));
        }
        finally
        {
            foreach (ChildProcess process in processes)
            {
                await process.DisposeAsync();
            }
        }
    }

    /// <summary>The stop signal makes the host say goodbye, finish its match file and exit with 1, and the file loads.</summary>
    /// <remarks>
    /// <para>Purpose: A system's stop signal is the way an operator stops a dedicated host, and the file must be whole afterwards.</para>
    /// <para>When to use: On Linux, where a program can be sent the signal. Windows has no signal to send to a child program, so the test is skipped there; the same stop is proved on both systems by the test that cancels the host's token, and Windows is tried by hand.</para>
    /// <para>Expected outcome: Exit code 1, the line that says the host is stopping, and a file that opens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStopSignalLeavesAFileThatLoads()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Windows has no signal that one program can send to another, so only Linux sends the stop signal; the cancellation test covers the stop on both systems.");
        using var folder = new TemporaryFolder();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(MatchLimit);
        List<ChildProcess> processes = [];
        try
        {
            (ChildProcess host, string port) = await StartHostAsync(folder, """{ "port": 0, "map": "western_europe", "seats": [{ "kind": "human" }, { "kind": "human" }] }""", processes, limit.Token);
            StartJoiner(1, port, processes);
            StartJoiner(2, port, processes);
            await host.WaitForLineAsync("The match has started", limit.Token);

            using (Process kill = Process.Start("kill", ["-TERM", host.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture)]) ?? throw new InvalidOperationException("kill did not start."))
            {
                await kill.WaitForExitAsync(limit.Token);
            }

            int exitCode = await host.WaitForExitAsync(limit.Token);

            Assert.Equal(1, exitCode);
            Assert.Contains(host.Output, line => line.StartsWith("Stopping:", StringComparison.Ordinal));
            string saved = Directory.GetFiles(Path.Combine(folder.Path, "matches"), "*.sqlite").Single();
            (MatchDatabase database, _) = await MatchDatabase.OpenAsync(saved, GameMapLoader.Load(PackFolder.Root(), "western_europe"), limit.Token);
            await database.DisposeAsync();
        }
        finally
        {
            foreach (ChildProcess process in processes)
            {
                await process.DisposeAsync();
            }
        }
    }

    /// <summary>Starts the dedicated host and waits for its port.</summary>
    /// <remarks>
    /// <para>Purpose: Both tests start the same program.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: The program and the port that it listens on. The program is added to the list that the test disposes.</para>
    /// <para>Exceptions: Cancellation when the limit passes.</para>
    /// </remarks>
    /// <param name="folder">The test's folder, for the settings and the matches.</param>
    /// <param name="settings">The settings file's text.</param>
    /// <param name="processes">The programs of the test.</param>
    /// <param name="token">Ends the wait.</param>
    private static async Task<(ChildProcess Host, string Port)> StartHostAsync(TemporaryFolder folder, string settings, List<ChildProcess> processes, CancellationToken token)
    {
        string file = Path.Combine(folder.Path, "settings.json");
        await File.WriteAllTextAsync(file, settings, token);
        ChildProcess host = ChildProcess.Start("dedicated", "--settings", file, "--data", PackFolder.Root(), "--matches", Path.Combine(folder.Path, "matches"));
        processes.Add(host);
        string port = (await host.WaitForLineAsync("Listening on port ", token))["Listening on port ".Length..].Trim();
        return (host, port);
    }

    /// <summary>Starts a joined player.</summary>
    /// <remarks>
    /// <para>Purpose: Both tests start the same program.</para>
    /// <para>When to use: After the host is listening.</para>
    /// <para>Expected outcome: The program, added to the list that the test disposes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat to take.</param>
    /// <param name="port">The host's port.</param>
    /// <param name="processes">The programs of the test.</param>
    private static ChildProcess StartJoiner(int seat, string port, List<ChildProcess> processes)
    {
        ChildProcess joiner = ChildProcess.Start("join", "--seat", seat.ToString(System.Globalization.CultureInfo.InvariantCulture), "--port", port, "--data", PackFolder.Root());
        processes.Add(joiner);
        return joiner;
    }
}
