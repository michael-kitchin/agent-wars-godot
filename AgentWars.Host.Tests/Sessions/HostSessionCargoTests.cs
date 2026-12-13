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
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that every kind of seat loads, sails and unloads through the host by its own rule for going ashore.</summary>
/// <remarks>
/// <para>Purpose: A human seat unloads on a landing hex before it moves, and an AI seat's move takes the unit off its carrier, also where the move is then refused.</para>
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
    /// <para>Expected outcome: The state with the ship and its infantry aboard on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The index of the seat.</param>
    /// <param name="cell">The hex.</param>
    private static MatchState WithLoadedShip(MatchState state, int seat, HexCell cell)
    {
        MatchUnit home = state.Units.First(unit => unit.Owner == Owner.Of(state.Seats[seat].Id));
        var ship = new MatchUnit(ShipOf(state, seat), home.Owner, cell, home.Origin, 90 + seat);
        MatchUnit passenger = new MatchUnit(PassengerOf(state, seat), home.Owner, cell, home.Origin, 80 + seat) with { Carrier = ship.Id };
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

    /// <summary>An AI seat's passenger on open water whose move is refused is off its ship and still on the water.</summary>
    /// <remarks>
    /// <para>Purpose: Copies a bug of the reference on purpose: the unit leaves its carrier before the move is checked.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The move is dropped, and the passenger has no carrier and stands on the water hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiPassengerOnOpenWaterIsLeftOffItsShipWhenItsMoveIsRefused()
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
        Assert.Null(left.Carrier);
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
}
