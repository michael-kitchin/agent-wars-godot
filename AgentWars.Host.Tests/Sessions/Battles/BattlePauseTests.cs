using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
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

    /// <summary>Makes the topology that a case runs over: the socket one signs players in, so that a seat is kept for the player who took it.</summary>
    /// <param name="name">The topology's name.</param>
    private static ITestTopology TopologyOf(string name) => name == "socket" ? new GateTopology() : new InProcessTopology();

    /// <summary>Makes a session where seats 1 and 2 stand on the contested hex.</summary>
    /// <param name="topology">The topology.</param>
    /// <param name="seats">The seat code.</param>
    private SessionTestHarness Harness(ITestTopology topology, string seats) =>
        new(maps.Map, seats, turnLimit: 3, topology: topology, prepare: opening => BattleScenes.Contested(maps.Map, opening, Every, 1, 2));

    /// <summary>Brings a dropped player back to their seat the way a real client does.</summary>
    /// <remarks>
    /// <para>Purpose: Over a socket the seat is kept for the player who took it, so only a rejoin with that player's token gets it back, and a new player is refused.</para>
    /// <para>When to use: After the player's first client was disposed.</para>
    /// <para>Expected outcome: A client that holds the seat. In process, a new claim does the same.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the host refuses the return, so a case fails at once and does not wait.</para>
    /// </remarks>
    /// <param name="harness">The session's harness.</param>
    /// <param name="topology">The topology.</param>
    /// <param name="dropped">The first client of the player, which holds the token that the host sent.</param>
    /// <param name="seat">The seat.</param>
    private static async Task<TestClient> ReturnAsync(SessionTestHarness harness, ITestTopology topology, TestClient dropped, int seat)
    {
        if (topology is not GateTopology gate)
        {
            return await harness.ConnectSeatedClientAsync(seat);
        }

        SeatToken token = dropped.Received.OfType<SeatToken>().Single();
        string player = gate.Register.HolderOf(new SeatId(seat)) ?? throw new InvalidOperationException("The register keeps no player for the seat.");
        gate.Attempt = new SignInAttempt("Player", null, [], new RejoinToken(gate.Secrets.RunId, player, token.Token));
        return await harness.ConnectClientAsync();
    }

    /// <summary>Waits for the battle to reach a client, and fails when the host refuses the client instead.</summary>
    /// <param name="client">The returned client.</param>
    /// <param name="condition">What the update must satisfy.</param>
    private static async Task<BattleUpdate> BattleOrRefusalAsync(TestClient client, Func<BattleUpdate, bool> condition)
    {
        HostMessage message = await client.WaitForAsync<HostMessage>(received => received is RequestRejected || (received is BattleUpdate update && condition(update)));
        return message as BattleUpdate ?? throw new InvalidOperationException($"The host refused the returning player: {message}");
    }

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
    /// <param name="name">The topology's name.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ADroppedHumansBattleWaitsUntilThePlayerReturns(string name)
    {
        ITestTopology topology = TopologyOf(name);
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

        await using TestClient back = await ReturnAsync(harness, topology, fighter, 1);
        BattleUpdate rejoined = await BattleOrRefusalAsync(back, update => update.View is not null);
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
    /// <param name="name">The topology's name.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task OneOfTwoDroppedHumansCarriesOnTheBattle(string name)
    {
        ITestTopology topology = TopologyOf(name);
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

        await using TestClient back = await ReturnAsync(harness, topology, second, 2);
        await BattleOrRefusalAsync(back, update => update.View is not null);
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
    /// <param name="name">The topology's name.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task CancellingStopsAWaitingBattle(string name)
    {
        await using SessionTestHarness harness = Harness(TopologyOf(name), "HAH");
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
