using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks that a battle whose human parties have all dropped waits for one of them to come back.</summary>
/// <remarks>
/// <para>Purpose: Such a battle plays no beat and writes no match file while it waits, the session reads its queue meanwhile, the other seats see it as waiting, and a player who reclaims the seat carries on the battle.</para>
/// <para>When to use: Run by the test runner, with the in-process and the socket topology.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattlePauseTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The names of the transports the cases run over.</summary>
    public static TheoryData<string> Topologies => ["inProcess", "socket"];

    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    private static ITestTopology TopologyOf(string name) => name == "socket" ? new SocketTopology() : new InProcessTopology();

    /// <summary>Makes a session where seats 1 and 2 stand on the contested hex.</summary>
    /// <param name="topology">The topology's name.</param>
    /// <param name="seats">The seat code.</param>
    private SessionTestHarness Harness(string topology, string seats) =>
        new(maps.Map, seats, turnLimit: 3, topology: TopologyOf(topology), prepare: opening => BattleScenes.Contested(maps.Map, opening, Every, 1, 2));

    /// <summary>Starts the battle from planning once every human seat is held.</summary>
    /// <param name="fighter">The client of seat 1.</param>
    /// <param name="seats">The number of seats.</param>
    private async Task<BattleView> StartAsync(TestClient fighter, int seats)
    {
        await fighter.WaitForViewAsync(view => view.Seats.Length == seats && view.Seats.All(seat => seat.Phase != SeatPhase.Vacant));
        await fighter.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        return (await fighter.WaitForAsync<BattleUpdate>(update => update.View is not null)).View!;
    }

    /// <summary>Sends a request the host refuses during a battle and waits for the refusal, so the session has read its queue.</summary>
    /// <param name="client">A seated client that is not a party.</param>
    private static async Task RoundTripAsync(TestClient client)
    {
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.BattleInProgress);
    }

    /// <summary>A battle against a scripted party waits for its dropped human, and goes on when the player reclaims the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The battle must not play empty beats for a player who dropped, and must not hold the session's queue, so the player can come back.</para>
    /// <para>When to use: Run by the test runner, with both topologies.</para>
    /// <para>Expected outcome: The bystander sees the battle waiting, no beat is played and no match file written while it waits, the reclaimed seat gets the battle, plays a beat and exits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="topology">The topology.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ADroppedHumansBattleWaitsUntilThePlayerReturns(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HAH");
        TestClient fighter = await harness.ConnectSeatedClientAsync(1);
        TestClient bystander = await harness.ConnectSeatedClientAsync(3);
        BattleView start = await StartAsync(fighter, 3);

        await fighter.DisposeAsync();
        SeatViewUpdate waiting = await bystander.WaitForViewAsync(view => view.BattlePaused);
        int stored = harness.Store.States.Count;
        for (int trip = 0; trip < 3; trip++)
        {
            await RoundTripAsync(bystander);
        }

        Assert.Equal(SeatPhase.Vacant, waiting.Seats.Single(seat => seat.Seat == new SeatId(1)).Phase);
        Assert.Equal(start.Beat, harness.Match.State.Battle?.Beat);
        Assert.Equal(stored, harness.Store.States.Count);

        await using TestClient back = await harness.ConnectSeatedClientAsync(1);
        BattleUpdate rejoined = await back.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await bystander.WaitForViewAsync(view => !view.BattlePaused && view.Seats.Single(seat => seat.Seat == new SeatId(1)).Phase == SeatPhase.InBattle);
        await back.SendAsync(new BeatReadyRequest(start.Beat, BeatOrders.None));
        BattleUpdate next = await back.WaitForAsync<BattleUpdate>(update => update.View?.Beat == start.Beat + 1);
        await back.SendAsync(new ExitBattleRequest());

        await back.WaitForAsync<BattleUpdate>(update => update.Notice?.Ended == true);
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        Assert.Equal(start.Beat, rejoined.View!.Beat);
        Assert.NotNull(next.Playback);
    }

    /// <summary>A battle between two humans waits while both have dropped, and the one who returns plays on while the other misses its beats.</summary>
    /// <remarks>
    /// <para>Purpose: The pause holds only while no human party holds its seat.</para>
    /// <para>When to use: Run by the test runner, with both topologies.</para>
    /// <para>Expected outcome: No beat passes while both are away, and the returning player's commit plays the beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="topology">The topology.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task OneOfTwoDroppedHumansCarriesOnTheBattle(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HHH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient bystander = await harness.ConnectSeatedClientAsync(3);
        BattleView start = await StartAsync(first, 3);

        await first.DisposeAsync();
        await second.DisposeAsync();
        await bystander.WaitForViewAsync(view => view.BattlePaused);
        await RoundTripAsync(bystander);
        Assert.Equal(start.Beat, harness.Match.State.Battle?.Beat);

        await using TestClient back = await harness.ConnectSeatedClientAsync(2);
        await back.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await back.SendAsync(new BeatReadyRequest(start.Beat, BeatOrders.None));

        BattleUpdate next = await back.WaitForAsync<BattleUpdate>(update => update.View?.Beat == start.Beat + 1);
        Assert.NotNull(next.View);
    }

    /// <summary>A session stops when it is cancelled while a battle waits for a human party.</summary>
    /// <remarks>
    /// <para>Purpose: The waiting session reads its queue, so a stop ends it as at any other time.</para>
    /// <para>When to use: Run by the test runner, with both topologies.</para>
    /// <para>Expected outcome: The session's run ends after the cancellation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="topology">The topology.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task CancellingStopsAWaitingBattle(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HAH");
        TestClient fighter = await harness.ConnectSeatedClientAsync(1);
        TestClient bystander = await harness.ConnectSeatedClientAsync(3);
        await StartAsync(fighter, 3);
        await fighter.DisposeAsync();
        await bystander.WaitForViewAsync(view => view.BattlePaused);

        await harness.CancelAsync();
        Task finished = await Task.WhenAny(harness.Running, Task.Delay(Timeout.Infinite, harness.Token));

        Assert.Same(harness.Running, finished);
    }
}
