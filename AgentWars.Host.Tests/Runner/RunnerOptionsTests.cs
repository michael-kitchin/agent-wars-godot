using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests the console program's command-line parsing.</summary>
/// <remarks>
/// <para>Purpose: Proves the defaults, a full valid line, and one case for each kind of rejection.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RunnerOptionsTests
{
    /// <summary>Only the mode is given.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the defaults.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: A human seat and an AI seat, ten turns, seed 1 and info level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefaultsApplyWhenOnlyTheModeIsGiven()
    {
        RunnerOptions options = RunnerOptions.Parse(["local"]);

        Assert.Equal(RunnerMode.Local, options.Mode);
        Assert.Equal([SeatKind.Human, SeatKind.Ai], options.Seats);
        Assert.Equal((10, 1u, LogLevel.Info), (options.Turns, options.Seed, options.LogLevel));
    }

    /// <summary>Every option is given.</summary>
    /// <remarks>
    /// <para>Purpose: Proves each option is read.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: The values given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FullValidLineIsRead()
    {
        RunnerOptions options = RunnerOptions.Parse(["local", "--seats", "human,ai,human", "--turns", "3", "--seed", "4294967295", "--log-level", "debug"]);

        Assert.Equal([SeatKind.Human, SeatKind.Ai, SeatKind.Human], options.Seats);
        Assert.Equal((3, 4294967295u, LogLevel.Debug), (options.Turns, options.Seed, options.LogLevel));
    }

    /// <summary>Each kind of bad line is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves bad input ends in a format error with exit code 2 in the program.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: A FormatException for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The arguments, separated by spaces.</param>
    [Theory]
    [InlineData("")]
    [InlineData("play")]
    [InlineData("local --colour red")]
    [InlineData("local --turns 3 --turns 4")]
    [InlineData("local --turns")]
    [InlineData("local --port 5")]
    [InlineData("local --seats human")]
    [InlineData("local --seats human,ai,ai,ai,ai")]
    [InlineData("local --seats human,0")]
    [InlineData("local --seats human,Ai")]
    [InlineData("local --turns 0")]
    [InlineData("local --turns 1,5")]
    [InlineData("local --seed -1")]
    [InlineData("local --seed 4294967296")]
    [InlineData("local --log-level 2")]
    [InlineData("local --log-level INFO")]
    public void BadLineIsRefused(string line) =>
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)));
}
