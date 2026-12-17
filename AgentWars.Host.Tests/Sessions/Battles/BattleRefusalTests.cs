using AgentWars.Core.Battles;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks that a battle in progress refuses strategic changes.</summary>
/// <remarks>
/// <para>Purpose: Proves that no seat edits, is Ready or takes Ready back while a battle is active, and that the turn does not resolve meanwhile.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Each request is refused with <see cref="RejectionReason.BattleInProgress"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleRefusalTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Starts the battle on the contested hex.</summary>
    /// <remarks>
    /// <para>Purpose: A state with a battle already running, for the session to hold.</para>
    /// <para>When to use: As the preparation of the harness.</para>
    /// <para>Expected outcome: The state with its battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="opening">The opening state.</param>
    private MatchState WithBattle(MatchState opening)
    {
        MatchState contested = BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi), 1, 2);
        return BattleSession.Start(maps.Map, contested, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
    }

    /// <summary>Ready and Unready are refused while a battle runs, and the turn stays unresolved.</summary>
    /// <remarks>
    /// <para>Purpose: The strategic turn does not change under a battle.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Both requests are refused, and the turn number is the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ReadyAndUnreadyAreRefusedWhileABattleRuns()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", prepare: WithBattle);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        RequestRejected ready = await client.WaitForAsync<RequestRejected>(_ => true);
        await client.SendAsync(new UnreadyRequest(1));
        RequestRejected unready = await client.WaitForAsync<RequestRejected>(rejection => !ReferenceEquals(rejection, ready));

        Assert.Equal(RejectionReason.BattleInProgress, ready.Reason);
        Assert.Equal(RejectionReason.BattleInProgress, unready.Reason);
        Assert.Equal(1, harness.Match.State.TurnNumber);
    }
}
