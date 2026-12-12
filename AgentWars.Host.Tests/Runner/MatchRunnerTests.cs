using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Runner;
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
        var options = new RunnerOptions
        {
            Mode = RunnerMode.Local,
            Seats = [.. kinds.Select(letter => letter == 'h' ? SeatKind.Human : SeatKind.Ai)],
            Turns = 10,
            Seed = 1,
            MapId = "western_europe",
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
        // A listener on port 0 finds a port that is free, because the joiner must know it in advance.
        int port;
        using (var probe = new SocketListener(0))
        {
            port = probe.Port;
        }

        string portText = port.ToString(CultureInfo.InvariantCulture);
        RunnerOptions host = RunnerOptions.Parse(["host", "--seats", "human,human,ai", "--turns", "3", "--map", "western_europe", "--port", portText]);
        RunnerOptions join = RunnerOptions.Parse(["join", "--seat", "2", "--port", portText]);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(30));

        int[] turns = await Task.WhenAll(MatchRunner.RunAsync(host, limit.Token), MatchRunner.RunAsync(join, limit.Token));

        Assert.Equal([3, 3], turns);
    }
}
