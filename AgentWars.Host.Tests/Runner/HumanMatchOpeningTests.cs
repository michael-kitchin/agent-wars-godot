using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests that a match is opened only with offered options for several humans.</summary>
/// <remarks>
/// <para>Purpose: Proves that <see cref="MatchOpening.Checked"/> refuses a value of the new options that is not offered, by name and never by value.</para>
/// <para>When to use: Run it after a change to the checks of an opening.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanMatchOpeningTests
{
    /// <summary>Checks an opening with the given settings.</summary>
    private static MatchOpening Check(MatchSettings settings) =>
        new MatchOpening([new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai)], settings, 1).Checked();

    /// <summary>The default options are accepted.</summary>
    [Fact]
    public void TheDefaultsAreAccepted() => Assert.NotNull(Check(MatchOpening.DefaultSettings));

    /// <summary>Each offered timer is accepted.</summary>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(15)]
    public void AnOfferedTimerIsAccepted(int minutes) =>
        Assert.NotNull(Check(MatchOpening.DefaultSettings with { Humans = HumanSettings.Default with { TurnTimerMinutes = minutes } }));

    /// <summary>No beat limit between humans is accepted.</summary>
    [Fact]
    public void NoBeatLimitBetweenHumansIsAccepted() =>
        Assert.NotNull(Check(MatchOpening.DefaultSettings with { Battles = MatchOpening.DefaultSettings.Battles with { HumanBeatLimit = null } }));

    /// <summary>A timer that is not offered is refused by name and not by value.</summary>
    [Fact]
    public void ATimerThatIsNotOfferedIsRefused()
    {
        ArgumentException refused = Assert.Throws<ArgumentException>(() => Check(MatchOpening.DefaultSettings with { Humans = HumanSettings.Default with { TurnTimerMinutes = 7 } }));

        Assert.Equal((true, false), (refused.Message.Contains("turn timer", StringComparison.Ordinal), refused.Message.Contains('7', StringComparison.Ordinal)));
    }

    /// <summary>A drop option that is not known is refused by name.</summary>
    [Fact]
    public void ADropOptionThatIsNotKnownIsRefused() =>
        Assert.Contains("player drops", Assert.Throws<ArgumentException>(() => Check(MatchOpening.DefaultSettings with { Humans = HumanSettings.Default with { PlayerDrops = (PlayerDrops)9 } })).Message, StringComparison.Ordinal);

    /// <summary>A pause option that is not known is refused by name.</summary>
    [Fact]
    public void APauseOptionThatIsNotKnownIsRefused() =>
        Assert.Contains("pause on disconnect", Assert.Throws<ArgumentException>(() => Check(MatchOpening.DefaultSettings with { Humans = HumanSettings.Default with { PauseOnDisconnect = (PauseOnDisconnect)9 } })).Message, StringComparison.Ordinal);

    /// <summary>A view option that is not known is refused by name.</summary>
    [Fact]
    public void AViewOptionThatIsNotKnownIsRefused() =>
        Assert.Contains("knocked-out view", Assert.Throws<ArgumentException>(() => Check(MatchOpening.DefaultSettings with { Humans = HumanSettings.Default with { KnockedOutSee = (KnockedOutSee)9 } })).Message, StringComparison.Ordinal);

    /// <summary>A beat limit that is not offered is refused by name.</summary>
    [Fact]
    public void ABeatLimitThatIsNotOfferedIsRefused() =>
        Assert.Contains("beat limit between humans", Assert.Throws<ArgumentException>(() => Check(MatchOpening.DefaultSettings with { Battles = MatchOpening.DefaultSettings.Battles with { HumanBeatLimit = 35 } })).Message, StringComparison.Ordinal);
}
