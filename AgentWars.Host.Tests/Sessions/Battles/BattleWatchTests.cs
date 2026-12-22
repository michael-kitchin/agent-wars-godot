using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>What a third player is told of a battle between two other people.</summary>
/// <remarks>
/// <para>Purpose: A seat that does not see the hex learns the sides and the end and nothing else: no beat, no count and no clock. A seat that sees the hex watches the battle. Neither can give an order.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Each seat gets the messages of its own sight and the host refuses an order from a watcher.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleWatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings Everyone = new(AiOnlyBattles.None, null, HumanBattles.Every);

    private async Task<(SessionTestHarness Harness, ManualTimeProvider Time, TestClient Left, TestClient Right, TestClient Watcher)> StartAsync(bool watcherNear)
    {
        HexCell hex = BattleScenes.Hex(maps.Map);
        HexCell[] ring = [.. HexGrid.Disk(hex, 1).Where(cell => cell != hex && maps.Map.Hexes.TryGetValue(cell, out StrategicHex? row) && row.Terrain != TerrainKind.Water)];
        HexCell near = ring[0];
        var time = new ManualTimeProvider();
        var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, time: time, prepare: opening =>
        {
            MatchState state = BattleScenes.Contested(maps.Map, opening, Everyone, 1, 2);
            return ClockTestKit.TimerOn(watcherNear ? BattleScenes.ContestedOn(state, near, 3) : state);
        });
        TestClient left = await harness.ConnectSeatedClientAsync(1);
        TestClient right = await harness.ConnectSeatedClientAsync(2);
        TestClient watcher = await harness.ConnectSeatedClientAsync(3);
        await left.SendAsync(new PlaybackFinishedRequest(1));
        await left.SendAsync(new StartBattleRequest(hex));
        await ClockTestKit.ReceivedAsync<BattleUpdate>(left, update => update.View is not null);
        return (harness, time, left, right, watcher);
    }

    [Fact]
    public async Task ASeatThatDoesNotSeeTheHexGetsNoBeatNoCountAndNoClock()
    {
        (SessionTestHarness harness, ManualTimeProvider time, TestClient left, TestClient right, TestClient watcher) = await StartAsync(false);
        await using (harness)
        await using (left)
        await using (right)
        await using (watcher)
        {
            Assert.False(BattleViews.For(maps.Map, harness.Match.State, new SeatId(3))?.Sees ?? true, "The watcher sees the hex of the scene.");
            await ClockTestKit.ReceivedAsync<ClockUpdate>(left, update => update.Clock == ClockKind.Beat);
            await ClockTestKit.AdvanceUntilAsync(time, () => left.Received.OfType<SendNow>().Any(now => now.Clock == ClockKind.Beat));
            await left.SendAsync(new ExitBattleRequest());
            await right.SendAsync(new ExitBattleRequest());
            await ClockTestKit.ReceivedAsync<BattleUpdate>(watcher, update => update.Notice?.Ended == true);

            BattleUpdate[] told = [.. watcher.Received.OfType<BattleUpdate>()];
            Assert.All(told, update => Assert.True(update.View is null && update.Playback is null));
            Assert.DoesNotContain(watcher.Received.OfType<ClockUpdate>(), update => update.Clock == ClockKind.Beat);
            Assert.DoesNotContain(watcher.Received.OfType<SendNow>(), now => now.Clock == ClockKind.Beat);
        }
    }

    [Fact]
    public async Task ASeatThatSeesTheHexWatchesTheBattleAndHearsTheBeatClock()
    {
        (SessionTestHarness harness, _, TestClient left, TestClient right, TestClient watcher) = await StartAsync(true);
        await using (harness)
        await using (left)
        await using (right)
        await using (watcher)
        {
            var seat = new SeatId(3);
            BattleUpdate party = await ClockTestKit.ReceivedAsync<BattleUpdate>(left, update => update.View is not null);
            BattleUpdate seen = await ClockTestKit.ReceivedAsync<BattleUpdate>(watcher, update => update.View is not null);
            ClockUpdate clock = await ClockTestKit.ReceivedAsync<ClockUpdate>(watcher, update => update.Clock == ClockKind.Beat);
            Battle battle = harness.Match.State.Battle ?? throw new InvalidOperationException("The battle ended at once.");

            Assert.True(BattleViews.Sees(maps.Map, harness.Match.State, battle, seat), "The watcher does not see the hex of the scene.");
            // Fog works on the strategic hex, and the whole battle stands inside one, so a watcher that sees the hex sees every unit of it.
            Assert.Equal(party.View!.Units.Length, seen.View!.Units.Length);
            Assert.Equal(ClockKind.Beat, clock.Clock);
        }
    }

    [Fact]
    public async Task AWatcherCannotGiveAnOrderOrLeaveTheBattle()
    {
        (SessionTestHarness harness, _, TestClient left, TestClient right, TestClient watcher) = await StartAsync(true);
        await using (harness)
        await using (left)
        await using (right)
        await using (watcher)
        {
            await ClockTestKit.ReceivedAsync<BattleUpdate>(watcher, update => update.View is not null);

            await watcher.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
            RequestRejected ready = await watcher.WaitForAsync<RequestRejected>(_ => true);
            await watcher.SendAsync(new ExitBattleRequest());
            RequestRejected exit = await watcher.WaitForAsync<RequestRejected>(rejected => !ReferenceEquals(rejected, ready));

            Assert.Equal(RejectionReason.NotInBattle, ready.Reason);
            Assert.Equal(RejectionReason.NotInBattle, exit.Reason);
            Assert.NotNull(harness.Match.State.Battle);
        }
    }
}
