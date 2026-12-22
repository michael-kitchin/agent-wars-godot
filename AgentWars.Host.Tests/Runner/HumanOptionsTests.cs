using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests the console options for matches with several people.</summary>
/// <remarks>
/// <para>Purpose: Proves that each option reads its offered values, that a value that is not offered or a join or load option is refused, and that the usage names them.</para>
/// <para>When to use: Run it after a change to <see cref="HumanOptions"/>.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanOptionsTests
{
    /// <summary>Reads the options of the humans from a command line.</summary>
    private static HumanSettings Read(string line) =>
        RunnerOptions.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Humans;

    /// <summary>Reads the whole battle settings of a command line.</summary>
    private static BattleSettings Battles(string line) =>
        RunnerOptions.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Battles;

    /// <summary>With no option, the humans' options are the defaults.</summary>
    [Fact]
    public void NoOptionGivesTheDefaults() => Assert.Equal(HumanSettings.Default, Read("local"));

    /// <summary>With no option, the beat limit between humans is 50.</summary>
    [Fact]
    public void NoOptionGivesFiftyBeats() => Assert.Equal(50, Battles("local").HumanBeatLimit);

    /// <summary>Each offered turn timer is read.</summary>
    [Theory]
    [InlineData("2", 2)]
    [InlineData("3", 3)]
    [InlineData("5", 5)]
    [InlineData("10", 10)]
    [InlineData("15", 15)]
    public void AnOfferedTimerIsRead(string text, int minutes) => Assert.Equal(minutes, Read($"local --turn-timer {text}").TurnTimerMinutes);

    /// <summary>The word off is no timer.</summary>
    [Fact]
    public void OffIsNoTimer() => Assert.Null(Read("host --turn-timer off").TurnTimerMinutes);

    /// <summary>Ask-host is read.</summary>
    [Fact]
    public void AskHostIsRead() => Assert.Equal(PlayerDrops.AskHost, Read("local --player-drops ask-host").PlayerDrops);

    /// <summary>Standing-orders is read.</summary>
    [Fact]
    public void StandingOrdersIsRead() => Assert.Equal(PlayerDrops.StandingOrders, Read("local --player-drops standing-orders").PlayerDrops);

    /// <summary>All-human is read.</summary>
    [Fact]
    public void AllHumanIsRead() => Assert.Equal(PauseOnDisconnect.AllHumanOnly, Read("local --pause-on-disconnect all-human").PauseOnDisconnect);

    /// <summary>Any is read.</summary>
    [Fact]
    public void AnyIsRead() => Assert.Equal(PauseOnDisconnect.AnyMatch, Read("local --pause-on-disconnect any").PauseOnDisconnect);

    /// <summary>Every-side is read.</summary>
    [Fact]
    public void EverySideIsRead() => Assert.Equal(KnockedOutSee.EverySide, Read("local --knocked-out-see every-side").KnockedOutSee);

    /// <summary>Own is read.</summary>
    [Fact]
    public void OwnIsRead() => Assert.Equal(KnockedOutSee.OwnView, Read("local --knocked-out-see own").KnockedOutSee);

    /// <summary>Each offered beat limit is read.</summary>
    [Theory]
    [InlineData("20", 20)]
    [InlineData("30", 30)]
    [InlineData("40", 40)]
    [InlineData("50", 50)]
    [InlineData("100", 100)]
    public void AnOfferedBeatLimitIsRead(string text, int beats) => Assert.Equal(beats, Battles($"local --human-beat-limit {text}").HumanBeatLimit);

    /// <summary>Unlimited is no limit.</summary>
    [Fact]
    public void UnlimitedIsNoLimit() => Assert.Null(Battles("host --human-beat-limit unlimited").HumanBeatLimit);

    /// <summary>The beat limit option leaves the AI-only limit as it was.</summary>
    [Fact]
    public void TheHumanLimitLeavesTheAiOnlyLimitAlone() => Assert.Equal(30, Battles("local --human-beat-limit 20").BeatLimit);

    /// <summary>A value that is not offered is refused.</summary>
    [Theory]
    [InlineData("local --turn-timer 4")]
    [InlineData("local --turn-timer 05")]
    [InlineData("local --turn-timer 1m")]
    [InlineData("local --turn-timer -2")]
    [InlineData("local --player-drops wait")]
    [InlineData("local --pause-on-disconnect never")]
    [InlineData("local --knocked-out-see all")]
    [InlineData("local --human-beat-limit 35")]
    [InlineData("local --human-beat-limit 050")]
    [InlineData("local --human-beat-limit forever")]
    public void AValueThatIsNotOfferedIsRefused(string line) => Assert.Throws<FormatException>(() => Read(line));

    /// <summary>A joiner takes none of the options.</summary>
    [Theory]
    [InlineData("join --seat 2 --turn-timer 5")]
    [InlineData("join --seat 2 --player-drops ask-host")]
    [InlineData("join --seat 2 --pause-on-disconnect any")]
    [InlineData("join --seat 2 --knocked-out-see own")]
    [InlineData("join --seat 2 --human-beat-limit 20")]
    public void AJoinerRefusesTheOptions(string line) => Assert.Throws<FormatException>(() => Read(line));

    /// <summary>A load takes none of the options, because the match file holds them.</summary>
    [Theory]
    [InlineData("local --load match.sqlite --turn-timer 5")]
    [InlineData("local --load match.sqlite --player-drops ask-host")]
    [InlineData("host --load match.sqlite --pause-on-disconnect any")]
    [InlineData("host --load match.sqlite --knocked-out-see own")]
    [InlineData("host --load match.sqlite --human-beat-limit 20")]
    public void ALoadRefusesTheOptions(string line) => Assert.Throws<FormatException>(() => Read(line));

    /// <summary>The usage line names every option.</summary>
    [Fact]
    public void TheUsageLineNamesTheOptions() =>
        Assert.All(HumanOptions.OptionNames, name => Assert.Contains(name, RunnerOptions.UsageText, StringComparison.Ordinal));
}
