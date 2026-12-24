using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the stepping of the host lobby's options and the seat buttons.</summary>
/// <remarks>
/// <para>Purpose: Every row must go through all of its choices and wrap, change only its own setting, and every seat kind must offer only the changes that make sense.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostOptionCycleTests
{
    private static readonly LobbySettingsInput Start = new() { TurnTimerMinutes = null, PlayerDrops = PlayerDrops.StandingOrders, PauseOnDisconnect = PauseOnDisconnect.AnyMatch, KnockedOutSee = KnockedOutSee.OwnView, HumanBeatLimit = 50, Battles = HumanBattles.Off };

    /// <summary>The turn timer visits every choice and wraps.</summary>
    [Fact]
    public void TheTurnTimerVisitsEveryChoiceAndWraps()
    {
        LobbySettingsInput set = Start;
        List<int?> seen = [];
        for (int press = 0; press < HumanOptionTexts.TurnTimers.Length; press++)
        {
            set = HostOptionCycle.Next("TurnTimer", set);
            seen.Add(set.TurnTimerMinutes);
        }

        Assert.Equal([2, 3, 5, 10, 15, null], seen);
    }

    /// <summary>A press changes only its own setting.</summary>
    [Theory]
    [InlineData("Battles")]
    [InlineData("HumanBeatLimit")]
    [InlineData("PlayerDrops")]
    [InlineData("Pause")]
    [InlineData("KnockedOutSee")]
    [InlineData("KnockedOutMessage")]
    [InlineData("RevealDirect")]
    public void APressChangesOnlyItsOwnSetting(string key)
    {
        LobbySettingsInput after = HostOptionCycle.Next(key, Start);

        Assert.NotEqual(Start, after);
        Assert.Equal(1, Differences(Start, after));
    }

    /// <summary>An unknown key changes nothing.</summary>
    [Fact]
    public void AnUnknownKeyChangesNothing() => Assert.Equal(Start, HostOptionCycle.Next("Nothing", Start));

    /// <summary>A human seat can go to AI or closed, and never to human.</summary>
    [Fact]
    public void AHumanSeatOffersAiAndClosed() =>
        Assert.Equal([LobbySeatKindInput.Ai, LobbySeatKindInput.Closed], HostSeatKindChoices.For(LobbySeatKindInput.Human, false).Select(choice => choice.Becomes));

    /// <summary>A closed seat can open for a player or take an AI commander.</summary>
    [Fact]
    public void AClosedSeatOffersAPlayerOrAi() =>
        Assert.Equal([LobbySeatKindInput.Human, LobbySeatKindInput.Ai], HostSeatKindChoices.For(LobbySeatKindInput.Closed, false).Select(choice => choice.Becomes));

    /// <summary>A saved match only gives human seats to the AI.</summary>
    [Fact]
    public void ASavedMatchOnlyGivesHumanSeatsToTheAi()
    {
        Assert.Equal([LobbySeatKindInput.Ai], HostSeatKindChoices.For(LobbySeatKindInput.Human, true).Select(choice => choice.Becomes));
        Assert.Empty(HostSeatKindChoices.For(LobbySeatKindInput.Ai, true));
        Assert.Empty(HostSeatKindChoices.For(LobbySeatKindInput.Closed, true));
    }

    /// <summary>Counts the settings that differ.</summary>
    private static int Differences(LobbySettingsInput a, LobbySettingsInput b) =>
        (a.TurnTimerMinutes != b.TurnTimerMinutes ? 1 : 0) + (a.PlayerDrops != b.PlayerDrops ? 1 : 0) + (a.PauseOnDisconnect != b.PauseOnDisconnect ? 1 : 0)
        + (a.KnockedOutSee != b.KnockedOutSee ? 1 : 0) + (a.HumanBeatLimit != b.HumanBeatLimit ? 1 : 0) + (a.Battles != b.Battles ? 1 : 0)
        + (a.KnockedOutMayMessage != b.KnockedOutMayMessage ? 1 : 0) + (a.RevealDirectMessages != b.RevealDirectMessages ? 1 : 0);
}
