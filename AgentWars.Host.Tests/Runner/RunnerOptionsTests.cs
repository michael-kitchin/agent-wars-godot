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
    /// <para>When to use: Run it after a change to the command line.</para>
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
        Assert.Equal(("global", null), (options.MapId, options.DataFolder));
    }

    /// <summary>Every option is given.</summary>
    /// <remarks>
    /// <para>Purpose: Proves each option is read.</para>
    /// <para>When to use: Run it after a change to the command line.</para>
    /// <para>Expected outcome: The values given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FullValidLineIsRead()
    {
        RunnerOptions options = RunnerOptions.Parse(["local", "--seats", "human,ai,human", "--turns", "3", "--seed", "4294967295", "--map", "caribbean", "--data", "packs", "--matches", "saved", "--log-level", "debug"]);

        Assert.Equal([SeatKind.Human, SeatKind.Ai, SeatKind.Human], options.Seats);
        Assert.Equal((3, 4294967295u, LogLevel.Debug), (options.Turns, options.Seed, options.LogLevel));
        Assert.Equal(("caribbean", "packs", "saved"), (options.MapId, options.DataFolder, options.MatchesFolder));
        Assert.Equal("saved", RunnerOptions.Parse(["host", "--matches", "saved"]).MatchesFolder);
        Assert.Null(RunnerOptions.Parse(["local"]).MatchesFolder);
    }

    /// <summary>The default folder is under the local application data folder.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the name of the folder, without creating it.</para>
    /// <para>When to use: Run it after a change to where match files go.</para>
    /// <para>Expected outcome: A path that ends with AgentWars and matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefaultMatchesFolderEndsWithAgentWarsAndMatches()
    {
        string folder = MatchesFolder.Default();

        Assert.Equal("matches", Path.GetFileName(folder));
        Assert.Equal("AgentWars", Path.GetFileName(Path.GetDirectoryName(folder)));
    }

    /// <summary>Each kind of bad line is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves bad input ends in a format error with exit code 2 in the program.</para>
    /// <para>When to use: Run it after a change to the command line.</para>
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
    [InlineData("local --seats human,ai,ai,ai,ai,ai,ai")]
    [InlineData("local --seats human,0")]
    [InlineData("local --seats human,Ai")]
    [InlineData("local --turns 0")]
    [InlineData("local --turns 1,5")]
    [InlineData("local --seed -1")]
    [InlineData("local --seed 4294967296")]
    [InlineData("local --log-level 2")]
    [InlineData("local --log-level INFO")]
    [InlineData("host --port 65536")]
    [InlineData("host --port -1")]
    [InlineData("join")]
    [InlineData("join --seat 7")]
    [InlineData("join --seat seat2")]
    [InlineData("join --seat 2 --port 0")]
    [InlineData("join --seat 2 --turns 3")]
    [InlineData("join --seat 2 --map caribbean")]
    [InlineData("local --map atlantis")]
    [InlineData("local --map Caribbean")]
    [InlineData("local --data")]
    [InlineData("local --matches")]
    [InlineData("join --seat 2 --matches folder")]
    [InlineData("join --seat 2 --logs folder")]
    [InlineData("local --logs")]
    [InlineData("local --logs a --logs b")]
    public void BadLineIsRefused(string line) =>
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)));

    /// <summary>The logs folder is read for local and host, and left out by default.</summary>
    [Fact]
    public void TheLogsFolderIsReadForLocalAndHost()
    {
        Assert.Equal("logs", RunnerOptions.Parse(["local", "--logs", "logs"]).LogsFolder);
        Assert.Equal("logs", RunnerOptions.Parse(["host", "--logs", "logs"]).LogsFolder);
        Assert.Null(RunnerOptions.Parse(["local"]).LogsFolder);
    }

    /// <summary>Host and join lines are read.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the port and the joiner's seat.</para>
    /// <para>When to use: Run it after a change to the command line.</para>
    /// <para>Expected outcome: A free-port host, and a joiner for seat2 on the default port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HostAndJoinLinesAreRead()
    {
        RunnerOptions host = RunnerOptions.Parse(["host", "--seats", "human,human", "--port", "0"]);
        RunnerOptions join = RunnerOptions.Parse(["join", "--seat", "2", "--data", "packs"]);

        Assert.Equal((RunnerMode.Host, 0, null), (host.Mode, host.Port, host.JoinSeat));
        Assert.Equal((RunnerMode.Join, 47800, new SeatId(2)), (join.Mode, join.Port, join.JoinSeat));
        Assert.Equal("packs", join.DataFolder);
    }

    /// <summary>Six seats and the sixth joiner are accepted.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the command line allows the shared seat ceiling.</para>
    /// <para>When to use: Run it after a change to the seat limits.</para>
    /// <para>Expected outcome: Six seats in local mode, and a joiner for seat6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSeatsAreAccepted()
    {
        RunnerOptions local = RunnerOptions.Parse(["local", "--seats", "human,ai,human,ai,human,ai"]);
        RunnerOptions join = RunnerOptions.Parse(["join", "--seat", "6"]);

        Assert.Equal(6, local.Seats.Length);
        Assert.Equal(new SeatId(6), join.JoinSeat);
    }
}
