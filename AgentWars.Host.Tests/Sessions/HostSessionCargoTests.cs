using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using System.Text;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that every kind of seat loads, sails and unloads through the host by its own rule for going ashore.</summary>
/// <remarks>
/// <para>Purpose: A human seat unloads on a landing hex before it moves, and an AI seat's legal move takes the unit off its carrier, and a refused move leaves it aboard.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Each kind of seat follows its own rule, with more than one human seat in the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionCargoTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Finds a coastal hex that touches the sea and land.</summary>
    /// <remarks>
    /// <para>Purpose: A harbor where a ship can be unloaded, and a land hex that its infantry can walk to.</para>
    /// <para>When to use: By the scenes of the cases.</para>
    /// <para>Expected outcome: The harbor and a land hex next to it, the same for every call.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has none.</para>
    /// </remarks>
    private (HexCell Harbor, HexCell Land) Harbor()
    {
        bool IsWater(HexCell cell) => maps.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water;
        bool IsLand(HexCell cell) => maps.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water;
        HexCell harbor = maps.Map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Coastal).Select(hex => hex.Cell).Order()
            .First(cell => HexGrid.Disk(cell, 1).Any(IsWater) && HexGrid.Disk(cell, 1).Any(other => other != cell && IsLand(other)));
        return (harbor, HexGrid.Disk(harbor, 1).First(other => other != harbor && IsLand(other)));
    }

    /// <summary>Names the ship that the scene gives a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The scene and the cases agree on the unit without passing it around.</para>
    /// <para>When to use: By the scene and the cases.</para>
    /// <para>Expected outcome: An ID that the opening does not use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The index of the seat.</param>
    private static UnitId ShipOf(MatchState state, int seat) => new(state.Seats[seat].Code, UnitType.Naval, 90 + seat);

    /// <summary>Names the infantry that the scene puts aboard a seat's ship.</summary>
    /// <remarks>
    /// <para>Purpose: The scene and the cases agree on the unit without passing it around.</para>
    /// <para>When to use: By the scene and the cases.</para>
    /// <para>Expected outcome: An ID that the opening does not use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The index of the seat.</param>
    private static UnitId PassengerOf(MatchState state, int seat) => new(state.Seats[seat].Code, UnitType.Infantry, 80 + seat);

    /// <summary>Puts a ship with one passenger aboard on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a seat a loaded ship that the opening does not have.</para>
    /// <para>When to use: As, or inside, the <c>prepare</c> function of a harness.</para>
    /// <para>Expected outcome: The state with the ship and its infantry on the hex, aboard unless it is told otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The index of the seat.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="aboard">Whether the infantry is already aboard.</param>
    private static MatchState WithLoadedShip(MatchState state, int seat, HexCell cell, bool aboard = true)
    {
        MatchUnit home = state.Units.First(unit => unit.Owner == Owner.Of(state.Seats[seat].Id));
        var ship = new MatchUnit(ShipOf(state, seat), home.Owner, cell, home.Origin, 90 + seat);
        MatchUnit passenger = new MatchUnit(PassengerOf(state, seat), home.Owner, cell, home.Origin, 80 + seat) with { Carrier = aboard ? ship.Id : null };
        return state with { Units = [.. state.Units, ship, passenger] };
    }

    /// <summary>An AI seat's passenger goes ashore in one order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's AI needs no unloading step: its move takes the unit off its carrier.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The plan keeps the move, and the passenger is off its ship.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiPassengerGoesAshoreInOneOrder()
    {
        (HexCell harbor, HexCell land) = Harbor();
        SeatList seats = SessionTestHarness.SeatsFor("HAH");
        MatchState opening = WithLoadedShip(new HostedMatch(maps.Map, seats, 1, new SeededRandomSources()).State, 1, harbor);
        var hosted = new HostedMatch(maps.Map, opening, new SeededRandomSources());
        UnitId passenger = PassengerOf(opening, 1);
        var move = new UnitMove(passenger, land);

        OrderSet kept = hosted.ApplyAiPlan(opening.Seats[1].Id, [], OrderSet.Empty with { Moves = [move] });

        Assert.Equal([move], kept.Moves);
        Assert.Null(hosted.State.Units.First(unit => unit.Id == passenger).Carrier);
    }

    /// <summary>An AI seat's passenger on open water whose move is refused stays aboard its ship.</summary>
    /// <remarks>
    /// <para>Purpose: A unit leaves its carrier only when its move is allowed. The reference took it off before the move was checked and left it in the water.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The move is dropped, and the passenger is still aboard the same ship on the water hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiPassengerOnOpenWaterStaysAboardWhenItsMoveIsRefused()
    {
        HexCell water = maps.Map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Water).Select(hex => hex.Cell).Order().First();
        HexCell far = maps.Map.Hexes.Keys.Order().Last();
        SeatList seats = SessionTestHarness.SeatsFor("HAH");
        MatchState opening = WithLoadedShip(new HostedMatch(maps.Map, seats, 1, new SeededRandomSources()).State, 1, water);
        var hosted = new HostedMatch(maps.Map, opening, new SeededRandomSources());
        UnitId passenger = PassengerOf(opening, 1);
        var move = new UnitMove(passenger, far);
        Assert.NotNull(MoveRules.Check(maps.Map, opening with { Units = [.. opening.Units.Select(unit => unit.Id == passenger ? unit with { Carrier = null } : unit)] }, opening.Seats[1].Id, move));

        OrderSet kept = hosted.ApplyAiPlan(opening.Seats[1].Id, [], OrderSet.Empty with { Moves = [move] });

        MatchUnit left = hosted.State.Units.First(unit => unit.Id == passenger);
        Assert.Empty(kept.Moves);
        Assert.Equal(opening.Units.First(unit => unit.Id == passenger).Carrier, left.Carrier);
        Assert.NotNull(left.Carrier);
        Assert.Equal(water, left.Cell);
    }

    /// <summary>A human seat's Ready with a move for a passenger is refused until a slot edit unloads the unit.</summary>
    /// <remarks>
    /// <para>Purpose: A human must unload on a landing hex first, and the other human seat in the match is not told.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first Ready is refused as an invalid order, and after the edit the same Ready is accepted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHumansReadyWithAMoveForAPassengerIsRefusedUntilItIsUnloaded()
    {
        (HexCell harbor, HexCell land) = Harbor();
        await using var harness = new SessionTestHarness(maps.Map, "HHA", prepare: state => WithLoadedShip(state, 0, harbor));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        MatchView opening = (await first.WaitForViewAsync(_ => true)).View;
        UnitId ship = opening.Own.Units.First(unit => unit.Id.Type == UnitType.Naval && unit.Id.Ordinal == 90).Id;
        UnitId passenger = opening.Own.Units.First(unit => unit.Id.Type == UnitType.Infantry && unit.Id.Ordinal == 80).Id;
        var ready = new ReadyRequest(1, OrderSet.Empty with { Moves = [new UnitMove(passenger, land)] });

        await first.SendAsync(ready);
        RequestRejected refusal = await first.WaitForAsync<RequestRejected>(_ => true);
        await first.SendAsync(new EditRequest(1, new SetCargoSlotEdit(ship, 1, null)));
        SeatViewUpdate unloaded = await first.WaitForViewAsync(update => update.View.Own.Units.Any(unit => unit.Id == passenger && unit.Carrier is null));
        await first.SendAsync(ready);
        SeatViewUpdate accepted = await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);

        Assert.Equal(RejectionReason.InvalidOrders, refusal.Reason);
        Assert.Contains(MoveRules.Embarked, refusal.Detail, StringComparison.Ordinal);
        Assert.Equal(SeatPhase.Ready, SessionTestHarness.PhaseOf(accepted, 1));
        Assert.NotNull(unloaded);
    }

    /// <summary>Names the topologies that the session cases run over.</summary>
    /// <remarks>
    /// <para>Purpose: Each case runs in process and over a socket, as the other session cases do.</para>
    /// <para>When to use: As the member data of the cases below.</para>
    /// <para>Expected outcome: Two names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Topologies => ["inProcess", "socket"];

    /// <summary>Makes the topology that a name stands for.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case name its topology as data.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: A new topology.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name from <see cref="Topologies"/>.</param>
    private static ITestTopology TopologyOf(string name) => name == "socket" ? new SocketTopology() : new InProcessTopology();

    /// <summary>Sends a request that is always refused and waits for the answer.</summary>
    /// <remarks>
    /// <para>Purpose: A client's messages arrive in order, so the answer proves that every earlier message of its was sent.</para>
    /// <para>When to use: Before a case counts what a client received.</para>
    /// <para>Expected outcome: The client has received the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static async Task BarrierAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>A human loads a unit with a slot edit and sees it aboard, and the other human gets no new view.</summary>
    /// <remarks>
    /// <para>Purpose: The edit changes the state at once, is answered to its own seat, and is refused while the seat is Ready.</para>
    /// <para>When to use: Runs with the host tests, in process and over a socket.</para>
    /// <para>Expected outcome: The first seat's view shows the carrier. The second seat receives only the barrier's refusal. An edit while Ready is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="topology">The name of the topology.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ASlotEditLoadsAUnitForItsOwnSeatOnly(string topology)
    {
        (HexCell harbor, _) = Harbor();
        await using var harness = new SessionTestHarness(maps.Map, "HHA", topology: TopologyOf(topology), prepare: state => WithLoadedShip(state, 0, harbor, aboard: false));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        MatchView opening = (await first.WaitForViewAsync(_ => true)).View;
        // The AI seat's plan arrives as a change of status to every seat, so it is waited for before the count.
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Planning && SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Planning && SessionTestHarness.PhaseOf(update, 3) == SeatPhase.Ready);
        await BarrierAsync(second);
        int before = second.Received.Count;
        UnitId ship = opening.Own.Units.First(unit => unit.Id.Type == UnitType.Naval && unit.Id.Ordinal == 90).Id;
        UnitId passenger = opening.Own.Units.First(unit => unit.Id.Type == UnitType.Infantry && unit.Id.Ordinal == 80).Id;

        await first.SendAsync(new EditRequest(1, new SetCargoSlotEdit(ship, 1, passenger)));
        SeatViewUpdate loaded = await first.WaitForViewAsync(update => update.View.Own.Units.Any(unit => unit.Id == passenger && unit.Carrier == ship));
        await BarrierAsync(second);
        HostMessage[] received = [.. second.Received.Skip(before)];
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);
        await first.SendAsync(new EditRequest(1, new SetCargoSlotEdit(ship, 1, null)));
        RequestRejected refused = await first.WaitForAsync<RequestRejected>(_ => true);

        Assert.NotNull(loaded);
        Assert.IsType<RequestRejected>(Assert.Single(received));
        Assert.Equal(RejectionReason.SeatReady, refused.Reason);
    }

    /// <summary>A human boards by order with Ready, the turn resolves, and the next view shows the unit aboard.</summary>
    /// <remarks>
    /// <para>Purpose: A boarding order is part of the plan that Ready commits, and is applied when the turn opens.</para>
    /// <para>When to use: Runs with the host tests, in process and over a socket.</para>
    /// <para>Expected outcome: In the view of turn 2 the infantry has the ship as its carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="topology">The name of the topology.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ABoardingOrderIsAppliedWhenTheTurnOpens(string topology)
    {
        (HexCell harbor, _) = Harbor();
        await using var harness = new SessionTestHarness(maps.Map, "HHA", topology: TopologyOf(topology), prepare: state => WithLoadedShip(state, 0, harbor, aboard: false));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        MatchView opening = (await first.WaitForViewAsync(_ => true)).View;
        UnitId ship = opening.Own.Units.First(unit => unit.Id.Type == UnitType.Naval && unit.Id.Ordinal == 90).Id;
        UnitId passenger = opening.Own.Units.First(unit => unit.Id.Type == UnitType.Infantry && unit.Id.Ordinal == 80).Id;
        Assert.Null(opening.Own.Units.First(unit => unit.Id == passenger).Carrier);

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Boardings = [new BoardingOrder(passenger, ship)] }));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        SeatViewUpdate next = await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(ship, next.View.Own.Units.First(unit => unit.Id == passenger).Carrier);
    }

    /// <summary>Another seat that sees the hex never gets a carrier in its view.</summary>
    /// <remarks>
    /// <para>Purpose: A seat cannot see who is aboard a ship, so a seen unit has no carrier and the encoded view never names one.</para>
    /// <para>When to use: Runs with the host tests, in process and over a socket.</para>
    /// <para>Expected outcome: The second seat's view lists the ship as seen, and its encoded text holds no carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="topology">The name of the topology.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AnotherSeatThatSeesTheHexNeverGetsACarrier(string topology)
    {
        (HexCell harbor, _) = Harbor();
        await using var harness = new SessionTestHarness(maps.Map, "HHA", topology: TopologyOf(topology), prepare: state =>
        {
            MatchState loaded = WithLoadedShip(state, 0, harbor);
            MatchUnit home = loaded.Units.First(unit => unit.Owner == Owner.Of(loaded.Seats[1].Id));
            var watcher = new MatchUnit(new UnitId(loaded.Seats[1].Code, UnitType.Infantry, 85), home.Owner, harbor, home.Origin, 85);
            return loaded with { Units = [.. loaded.Units, watcher] };
        });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        SeatViewUpdate seen = await second.WaitForViewAsync(update => update.View.OtherUnits.Any(unit => unit.Cell == harbor && unit.Id.Type == UnitType.Naval));
        string text = Encoding.UTF8.GetString(MessageCodec.Encode(seen));

        Assert.DoesNotContain("\"carrier\":\"", text, StringComparison.Ordinal);
        Assert.NotNull(first);
    }
}
