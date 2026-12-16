using AgentWars.Core.Battles;
using AgentWars.Core.Seats;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Checks the console options for tactical battles.</summary>
/// <remarks>
/// <para>Purpose: Proves each option and each bad value, and that a match played from the options runs a battle.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the local match plays on.</param>
public sealed class BattleOptionsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The seed that gives a battle in ten turns on three scripted seats.</summary>
    private const uint BattleSeed = 27;

    private static BattleSettings Read(string line) =>
        RunnerOptions.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Battles;

    /// <summary>No option gives battles off.</summary>
    /// <remarks>
    /// <para>Purpose: A match with no battle option plays as before.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The off settings, in every mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOptionGivesTheBattlesOff()
    {
        Assert.Equal(BattleSettings.Off, Read("local"));
        Assert.Equal(BattleSettings.Off, Read("host --seats human,ai"));
        Assert.Equal(BattleSettings.Off, Read("join --seat 2"));
    }

    /// <summary>Each option reads its values.</summary>
    /// <remarks>
    /// <para>Purpose: Every value of the three options is taken.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The settings that the line names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachOptionReadsItsValues()
    {
        Assert.Equal(AiOnlyBattles.Unbalanced, Read("local --ai-only-battles unbalanced").AiOnly);
        Assert.Equal(AiOnlyBattles.Random, Read("local --ai-only-battles random").AiOnly);
        Assert.Equal(AiOnlyBattles.None, Read("local --ai-only-battles none").AiOnly);
        Assert.Equal(20, Read("local --beat-limit 20").BeatLimit);
        Assert.Equal(100, Read("host --beat-limit 100").BeatLimit);
        Assert.Null(Read("local --beat-limit unlimited").BeatLimit);
        Assert.Equal(HumanBattles.HumanAgainstAi, Read("local --battles human-vs-ai").WithHumans);
        Assert.Equal(HumanBattles.Every, Read("local --battles every").WithHumans);
    }

    /// <summary>A bad value, or an option with join, is a format error.</summary>
    /// <remarks>
    /// <para>Purpose: The program exits with the usage line for each of them.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A format exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The command line.</param>
    [Theory]
    [InlineData("local --ai-only-battles often")]
    [InlineData("local --beat-limit 25")]
    [InlineData("local --beat-limit 030")]
    [InlineData("local --beat-limit forever")]
    [InlineData("local --battles always")]
    [InlineData("join --seat 2 --battles every")]
    [InlineData("join --seat 2 --ai-only-battles balanced")]
    [InlineData("join --seat 2 --beat-limit 20")]
    public void ABadValueOrAJoinOptionIsRefused(string line) =>
        Assert.Throws<FormatException>(() => Read(line));

    /// <summary>The usage line names the three options.</summary>
    /// <remarks>
    /// <para>Purpose: A player finds them in the usage text.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The text names each option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUsageLineNamesTheOptions() =>
        Assert.All(BattleOptions.OptionNames, name => Assert.Contains(name, RunnerOptions.UsageText, StringComparison.Ordinal));

    /// <summary>Three scripted AI seats with AI-only battles fight a battle in ten turns.</summary>
    /// <remarks>
    /// <para>Purpose: The option reaches the match, and the console path fights the offered battle on its own.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The match finishes ten turns, and some stored state holds a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ThreeAiSeatsWithAiOnlyBattlesFightABattle()
    {
        var options = new RunnerOptions { Mode = RunnerMode.Local, Seats = [SeatKind.Ai, SeatKind.Ai, SeatKind.Ai], Turns = 10, Seed = BattleSeed, MapId = "western_europe", LogLevel = AgentWars.Core.Logging.LogLevel.Info, Battles = new BattleSettings(AiOnlyBattles.Balanced, 20, HumanBattles.Off) };
        SeatList seats = SessionTestHarness.SeatsFor("AAA");
        var store = new RecordingMatchStore();
        AgentWars.Host.Sessions.HostSession session = AgentWars.Host.Runner.MatchRunner.CreateSession(options, seats, maps.Map, store);

        await session.RunAsync(TestContext.Current.CancellationToken);

        Assert.Contains(store.States, state => state.Battle is not null);
    }
}
