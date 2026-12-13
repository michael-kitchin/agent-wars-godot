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
    /// <para>Expected outcome: A minute, which leaves time to load the map in each process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan MatchLimit = TimeSpan.FromSeconds(60);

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
}
