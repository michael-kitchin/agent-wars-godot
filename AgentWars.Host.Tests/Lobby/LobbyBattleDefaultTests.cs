using AgentWars.Core.Battles;
using AgentWars.Host.Connections;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Lobby;

/// <summary>Tests that the human battles option follows the seats until the host picks a value.</summary>
/// <remarks>
/// <para>Purpose: The user decided that every battle is offered by default when all seats are human, and battles against AI only otherwise. A value that the host picked stays.</para>
/// <para>When to use: Run them after a change to <see cref="LobbyTable"/>, <see cref="HumanBattleDefault"/> or the way a lobby is opened.</para>
/// <para>Expected outcome: An unpicked option moves with the seats, and a picked one never moves.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyBattleDefaultTests
{
    /// <summary>Makes a table of a new match for seats given as the harness's letters.</summary>
    private static LobbyTable TableOf(string seats, bool picked = false)
    {
        LobbySettings settings = new(null, AgentWars.Core.State.PlayerDrops.StandingOrders, AgentWars.Core.State.PauseOnDisconnect.AnyMatch, AgentWars.Core.State.KnockedOutSee.OwnView, 50, HumanBattles.HumanAgainstAi);
        return new LobbyTable(new LobbyContent(LobbyHarness.Map, LobbyHarness.Specs(seats), settings, false, false) { BattlesPicked = picked }, new PlayerRegister());
    }

    /// <summary>An all-human lobby offers every battle, and an AI seat brings back battles against AI.</summary>
    [Fact]
    public void TheDefaultFollowsTheSeats()
    {
        LobbyTable allHuman = TableOf("HHH");
        Assert.Equal(HumanBattles.Every, allHuman.Settings.Battles);
        Assert.Null(allHuman.SetKind(3, LobbySeatKind.Ai, false));
        Assert.Equal(HumanBattles.HumanAgainstAi, allHuman.Settings.Battles);
        Assert.Null(allHuman.SetKind(3, LobbySeatKind.Human, false));
        Assert.Equal(HumanBattles.Every, allHuman.Settings.Battles);
        Assert.Equal(HumanBattles.HumanAgainstAi, TableOf("HHA").Settings.Battles);
        Assert.Equal(HumanBattles.Every, TableOf("HHX").Settings.Battles);
    }

    /// <summary>Other option changes that show the current value do not count as a pick.</summary>
    [Fact]
    public void ResendingTheShownValueIsNoPick()
    {
        LobbyTable table = TableOf("HH");
        Assert.Null(table.SetSettings(table.Settings with { HumanBeatLimit = 30 }));
        Assert.False(table.BattlesPicked);
        Assert.Null(table.SetKind(2, LobbySeatKind.Ai, false));
        Assert.Equal(HumanBattles.HumanAgainstAi, table.Settings.Battles);
        Assert.Equal(30, table.Settings.HumanBeatLimit);
    }

    /// <summary>A value that the host picked stays, whatever the seats do.</summary>
    [Fact]
    public void APickedValueStays()
    {
        LobbyTable table = TableOf("HH");
        Assert.Null(table.SetSettings(table.Settings with { Battles = HumanBattles.Off }));
        Assert.True(table.BattlesPicked);
        Assert.Null(table.SetKind(2, LobbySeatKind.Ai, false));
        Assert.Null(table.SetKind(2, LobbySeatKind.Human, false));
        Assert.Equal(HumanBattles.Off, table.Settings.Battles);

        LobbyTable named = TableOf("HH", picked: true);
        Assert.Equal(HumanBattles.HumanAgainstAi, named.Settings.Battles);
    }
}
