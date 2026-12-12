using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests the console program's local mode through the public runner.</summary>
/// <remarks>
/// <para>Purpose: Proves a whole local match plays its ten turns for two seat lists, in place of running the program by hand.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchRunnerTests
{
    /// <summary>Two seat lists play ten turns in one process.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the runner wires the session and one player for each human seat.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Ten turns are reported for both lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The seat list, h for human and a for AI.</param>
    [Theory]
    [InlineData("hh")]
    [InlineData("hah")]
    public async Task LocalModePlaysTenTurns(string kinds)
    {
        var options = new RunnerOptions
        {
            Mode = RunnerMode.Local,
            Seats = [.. kinds.Select(letter => letter == 'h' ? SeatKind.Human : SeatKind.Ai)],
            Turns = 10,
            Seed = 1,
            LogLevel = LogLevel.Info,
        };

        int turns = await MatchRunner.RunAsync(options, TestContext.Current.CancellationToken);

        Assert.Equal(10, turns);
    }
}
