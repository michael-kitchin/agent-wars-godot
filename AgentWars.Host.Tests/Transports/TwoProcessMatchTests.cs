using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Plays whole matches across real operating system processes.</summary>
/// <remarks>
/// <para>Purpose: Proves the same loop works across a process boundary, with the host program and its joiners started from the command line.</para>
/// <para>When to use: Runs only in the full test run, because the category is left out of targeted runs.</para>
/// <para>Expected outcome: Every process exits with 0 and prints its finished line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Trait("Category", "TwoProcess")]
public sealed class TwoProcessMatchTests
{
    /// <summary>The longest a whole match may take.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a hang into a failure.</para>
    /// <para>When to use: Used by each test.</para>
    /// <para>Expected outcome: Five minutes, so only a hang reaches it. A slow check machine has taken more than a minute to load the map in each process and play ten turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan MatchLimit = TimeSpan.FromMinutes(5);

    /// <summary>Plays three seat lists across processes.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host and joiners agree on a ten-turn match for two humans, two humans with an AI, and three humans with two joiners.</para>
    /// <para>When to use: Run it after a change to the console program or its log lines.</para>
    /// <para>Expected outcome: Exit code 0 everywhere, with each finished line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The host's seat list.</param>
    /// <param name="joiners">The seat numbers that join from other processes.</param>
    [Theory]
    [InlineData("human,human", "2")]
    [InlineData("human,human,ai", "2")]
    [InlineData("human,human,human", "2,3")]
    public async Task PlaysTenTurnsAcrossProcesses(string seats, string joiners)
    {
        using var folder = new TemporaryFolder();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(MatchLimit);
        List<ChildProcess> processes = [];
        try
        {
            ChildProcess host = ChildProcess.Start("host", "--port", "0", "--seats", seats, "--map", "western_europe", "--matches", folder.Path);
            processes.Add(host);
            string port = (await host.WaitForLineAsync("Listening on port ", limit.Token))["Listening on port ".Length..].Trim();
            string[] seatNumbers = joiners.Split(',');
            foreach (string seatNumber in seatNumbers)
            {
                processes.Add(ChildProcess.Start("join", "--seat", seatNumber, "--port", port));
            }

            int[] exitCodes = await Task.WhenAll(processes.Select(process => process.WaitForExitAsync(limit.Token)));

            Assert.All(exitCodes, code => Assert.Equal(0, code));
            Assert.Contains("seat1 finished 10 turns", host.Output);
            Assert.Contains("Match finished after 10 turns", host.Output);
            Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));
            foreach ((string seatNumber, ChildProcess joiner) in seatNumbers.Zip(processes.Skip(1)))
            {
                Assert.Contains($"seat{seatNumber} finished 10 turns", joiner.Output);
            }
        }
        finally
        {
            foreach (ChildProcess process in processes)
            {
                await process.DisposeAsync();
            }
        }
    }

    /// <summary>A joiner with the host's password plays to the end, and a joiner without it is refused with one sentence and a failure exit code.</summary>
    [Fact]
    public async Task APasswordKeepsOutAJoinerWithoutIt()
    {
        using var folder = new TemporaryFolder();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(MatchLimit);
        (string, string) password = ("AGENT_WARS_MATCH_PASSWORD", "an invented long password");
        List<ChildProcess> processes = [];
        try
        {
            ChildProcess host = ChildProcess.StartWith(password, "host", "--port", "0", "--seats", "human,human", "--map", "western_europe", "--matches", folder.Path);
            processes.Add(host);
            string port = (await host.WaitForLineAsync("Listening on port ", limit.Token))["Listening on port ".Length..].Trim();
            ChildProcess stranger = ChildProcess.Start("join", "--seat", "2", "--port", port);
            processes.Add(stranger);
            int refused = await stranger.WaitForExitAsync(limit.Token);
            ChildProcess taken = ChildProcess.StartWith(password, "join", "--seat", "1", "--port", port);
            processes.Add(taken);
            Assert.Equal(1, await taken.WaitForExitAsync(limit.Token));
            Assert.DoesNotContain(taken.Output, line => line.TrimStart().StartsWith("at ", StringComparison.Ordinal) || line.Contains("Exception", StringComparison.Ordinal));
            ChildProcess joiner = ChildProcess.StartWith(password, "join", "--seat", "2", "--port", port);
            processes.Add(joiner);

            int[] exitCodes = await Task.WhenAll(host.WaitForExitAsync(limit.Token), joiner.WaitForExitAsync(limit.Token));

            Assert.NotEqual(0, refused);
            Assert.Contains(stranger.Output, line => line.Contains("The password is wrong.", StringComparison.Ordinal));
            Assert.DoesNotContain(stranger.Output, line => line.TrimStart().StartsWith("at ", StringComparison.Ordinal) || line.Contains("Exception", StringComparison.Ordinal));
            Assert.Equal(1, refused);
            Assert.All(exitCodes, code => Assert.Equal(0, code));
            Assert.Contains("seat2 finished 10 turns", joiner.Output);
            Assert.DoesNotContain(host.Output.Concat(joiner.Output).Concat(stranger.Output), line => line.Contains("an invented long password", StringComparison.Ordinal));
        }
        finally
        {
            foreach (ChildProcess process in processes)
            {
                await process.DisposeAsync();
            }
        }
    }

    /// <summary>Each player of two processes receives the lines of the other.</summary>
    /// <remarks>
    /// <para>Purpose: Proves messages across sockets: the scripted players write a Public line and a direct message on every third turn, and each logs how many lines from other sides it received before it returns.</para>
    /// <para>When to use: Runs with the two process tests, which the targeted runs leave out.</para>
    /// <para>Expected outcome: Both programs log six lines from the other side, three turns of two lines, and exit with 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EachPlayerReceivesTheOthersLines()
    {
        using var folder = new TemporaryFolder();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(MatchLimit);
        List<ChildProcess> processes = [];
        try
        {
            ChildProcess host = ChildProcess.Start("host", "--port", "0", "--seats", "human,human", "--map", "western_europe", "--matches", folder.Path);
            processes.Add(host);
            string port = (await host.WaitForLineAsync("Listening on port ", limit.Token))["Listening on port ".Length..].Trim();
            ChildProcess joiner = ChildProcess.Start("join", "--seat", "2", "--port", port);
            processes.Add(joiner);

            int[] exitCodes = await Task.WhenAll(processes.Select(process => process.WaitForExitAsync(limit.Token)));

            Assert.All(exitCodes, code => Assert.Equal(0, code));
            Assert.Contains("seat1 received 6 lines from other sides", host.Output);
            Assert.Contains("seat2 received 6 lines from other sides", joiner.Output);
            Assert.DoesNotContain("A word for", host.Output);
            Assert.DoesNotContain("Public word", joiner.Output);
        }
        finally
        {
            foreach (ChildProcess process in processes)
            {
                await process.DisposeAsync();
            }
        }
    }
}
