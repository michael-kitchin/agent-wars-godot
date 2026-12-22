using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks, through the host's own loop, how a battle between two humans ends.</summary>
/// <remarks>
/// <para>Purpose: Proves that two players who commit quiet beats are not cut off after three of them or at the AI-only limit, that the limit between humans ends the battle for both, and that one player's exit ends it.</para>
/// <para>When to use: Run by the test runner, after a change to the end of a battle or to the beat requests.</para>
/// <para>Expected outcome: Every case passes. No clock is involved, and each beat waits for its condition.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class HumanBattleEndSessionTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Starts a session of two humans whose hex is contested, with the AI-only limit set low to prove that it does not apply.</summary>
    private SessionTestHarness Harness(int? humanLimit, bool overSockets = false) =>
        new(maps.Map, "HH", turnLimit: 3, topology: overSockets ? new SocketTopology() : new InProcessTopology(), prepare: opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, 20, HumanBattles.Every) { HumanBeatLimit = humanLimit }, 1, 2));

    /// <summary>Fights the offered battle and returns both clients.</summary>
    private static async Task<(TestClient First, TestClient Second)> FightAsync(SessionTestHarness harness)
    {
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await first.WaitForAsync<BattleOfferUpdate>(_ => true);
        await first.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        await first.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);
        return (first, second);
    }

    /// <summary>Both players commit empty orders for one beat and wait for the next beat or the end.</summary>
    private static async Task<BattleUpdate> PlayBeatAsync(TestClient first, TestClient second, int beat)
    {
        await second.SendAsync(new BeatReadyRequest(beat, BeatOrders.None));
        await first.SendAsync(new BeatReadyRequest(beat, BeatOrders.None));
        return await first.WaitForAsync<BattleUpdate>(update => update.View?.Beat == beat + 1 || update.Notice?.Ended == true);
    }

    /// <summary>With no limit between humans, the battle passes three quiet beats and the AI-only limit and is still fought.</summary>
    [Fact]
    public async Task ABattleBetweenTwoHumansPassesTheAiOnlyLimitWithNoLimitOfItsOwn()
    {
        await using SessionTestHarness harness = Harness(null);
        (TestClient first, TestClient second) = await FightAsync(harness);

        for (int beat = 1; beat <= 25; beat++)
        {
            BattleUpdate update = await PlayBeatAsync(first, second, beat);
            Assert.NotEqual(true, update.Notice?.Ended);
        }

        Assert.Equal((26, true), (harness.Match.State.Battle?.Beat, harness.Match.State.Battle?.QuietBeatStreak >= 25));
    }

    /// <summary>The limit between humans ends the battle for both players at its beat, and not before.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ABattleBetweenTwoHumansEndsAtTheirOwnLimit(bool overSockets)
    {
        await using SessionTestHarness harness = Harness(2, overSockets);
        (TestClient first, TestClient second) = await FightAsync(harness);

        BattleUpdate beatOne = await PlayBeatAsync(first, second, 1);
        BattleUpdate beatTwo = await PlayBeatAsync(first, second, 2);

        BattleUpdate other = await second.WaitForAsync<BattleUpdate>(update => update.Notice?.Ended == true);
        Assert.Equal((false, true, BattleEndReason.BeatLimit, true), (beatOne.Notice?.Ended == true, beatTwo.Notice?.Ended == true, beatTwo.Notice?.EndReason, other.Notice?.Ended == true));
        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>One player exits after a beat, and the battle ends for both although the other player keeps committing.</summary>
    [Fact]
    public async Task OnePlayerExitingEndsTheBattleForBothAfterABeat()
    {
        await using SessionTestHarness harness = Harness(null);
        (TestClient first, TestClient second) = await FightAsync(harness);
        Assert.NotEqual(true, (await PlayBeatAsync(first, second, 1)).Notice?.Ended);

        await first.SendAsync(new BeatReadyRequest(2, BeatOrders.None with { ExitBattle = true }));
        await second.SendAsync(new BeatReadyRequest(2, BeatOrders.None));

        BattleUpdate ended = await second.WaitForAsync<BattleUpdate>(update => update.Notice?.Ended == true);
        Assert.NotNull(ended);
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
    }
}
