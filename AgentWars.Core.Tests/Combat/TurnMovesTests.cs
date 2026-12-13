using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks how the turn makes the moves of its units.</summary>
/// <remarks>
/// <para>Purpose: Ports the stacking cases of the reference, and covers cargo that follows a ship and a passenger that goes ashore.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Units may share a hex, cargo follows its carrier and a passenger with its own move leaves the carrier.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnMovesTests
{
    /// <summary>Moves units with no head-on contact.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the movement step on a state.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The ledger after the moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The fixture.</param>
    /// <param name="state">The state.</param>
    /// <param name="moves">The moves.</param>
    private static CombatLedger Move(OrderFixture fixture, MatchState state, params UnitMove[] moves)
    {
        var ledger = new CombatLedger(fixture.Map, state, new ScriptedRandomSource(0.5));
        TurnMovement.Resolve(ledger, moves, [], new SeededRandomSources());
        return ledger;
    }

    /// <summary>Finds a hex that the unit may legally enter in one move.</summary>
    /// <remarks>
    /// <para>Purpose: A destination for the moves of a case.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The lowest neighbor of the unit's hex that the move rules accept.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when none exists.</para>
    /// </remarks>
    /// <param name="fixture">The fixture whose state holds the unit.</param>
    /// <param name="unit">The unit.</param>
    private static HexCell LegalStep(OrderFixture fixture, MatchUnit unit) =>
        fixture.Map.Hexes.Keys.Order().First(cell => cell != unit.Cell && HexRange.IsWithin(unit.Cell, cell, 1) && MoveRules.Check(fixture.Map, fixture.State, OrderFixture.One, new UnitMove(unit.Id, cell)) is null);

    /// <summary>A unit may enter a hex that a friend already holds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first stacking case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both stand in the hex, and the move rules accept the order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitMayJoinAFriendInAHex()
    {
        OrderFixture start = OrderFixture.Start(false);
        (OrderFixture probe, MatchUnit join) = start.WithOwn(start.Base, UnitType.Infantry, 72);
        HexCell next = LegalStep(probe, join);
        (OrderFixture one, MatchUnit stay) = start.WithOwn(next, UnitType.Infantry, 71);
        (OrderFixture two, _) = one.WithOwn(start.Base, UnitType.Infantry, 72);
        Assert.Null(MoveRules.Check(two.Map, two.State, OrderFixture.One, new UnitMove(join.Id, next)));
        CombatLedger ledger = Move(two, two.State, new UnitMove(join.Id, next));
        Assert.Equal(next, ledger.State.Units.First(unit => unit.Id == join.Id).Cell);
        Assert.Equal(next, ledger.State.Units.First(unit => unit.Id == stay.Id).Cell);
    }

    /// <summary>Two units may share one destination.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second stacking case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both end in the destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoUnitsMayShareADestination()
    {
        OrderFixture start = OrderFixture.Start(false);
        (OrderFixture one, MatchUnit first) = start.WithOwn(start.Base, UnitType.Infantry, 71);
        (OrderFixture two, MatchUnit second) = one.WithOwn(start.Base, UnitType.Armor, 72);
        HexCell next = LegalStep(two, first);
        CombatLedger ledger = Move(two, two.State, new UnitMove(first.Id, next), new UnitMove(second.Id, next));
        Assert.All([first.Id, second.Id], id => Assert.Equal(next, ledger.State.Units.First(unit => unit.Id == id).Cell));
        Assert.Equal(next, ledger.Traversed[Owner.Of(OrderFixture.One)].Max);
    }

    /// <summary>Builds a ship with a rider and a walker aboard for one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Both cases of the two kinds of seat start from the same loaded ship.</para>
    /// <para>When to use: By the two cases that follow.</para>
    /// <para>Expected outcome: The fixture, the state with both passengers aboard, the three units and a legal land hex and a sea hex nearby.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that owns the ship, 1 for the human seat and 2 for the AI seat.</param>
    private static (OrderFixture Fixture, MatchState State, MatchUnit Ship, MatchUnit Rider, MatchUnit Walker, HexCell Land, HexCell Sea) LoadedShip(int seat)
    {
        OrderFixture start = OrderFixture.Start(false);
        (OrderFixture probe, MatchUnit scout) = start.WithOwn(start.Base, UnitType.Infantry, 75);
        HexCell land = LegalStep(probe, scout);
        HexCell sea = start.Map.Hexes.Values.Where(hex => hex.Terrain == AgentWars.Core.Terrain.TerrainKind.Water).Select(hex => hex.Cell).Order().First();
        MatchUnit Make(UnitType type, int number) => MercenaryFixture.Unit(start.State, Owner.Of(new SeatId(seat)), start.State.Seats[seat - 1].Code, type, start.Base, number);
        MatchUnit ship = Make(UnitType.Naval, 71);
        MatchUnit rider = Make(UnitType.Infantry, 72) with { Carrier = ship.Id };
        MatchUnit walker = Make(UnitType.Infantry, 73) with { Carrier = ship.Id };
        MatchState state = start.State with { Units = [.. start.State.Units, ship, rider, walker] };
        return (start, state, ship, rider, walker, land, sea);
    }

    /// <summary>Cargo follows its ship, and a human seat's passenger with a move stays aboard.</summary>
    /// <remarks>
    /// <para>Purpose: A human seat must unload on a landing hex first, so the check refuses the move, and a march that was merged before the unit boarded does not take it off.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both passengers end on the ship's hex with the ship as carrier, and the check refuses the move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CargoFollowsItsShipAndAHumansPassengerWithAMoveStaysAboard()
    {
        (OrderFixture fixture, MatchState state, MatchUnit ship, MatchUnit rider, MatchUnit walker, HexCell land, HexCell sea) = LoadedShip(1);
        Assert.Equal(MoveRules.Embarked, MoveRules.Check(fixture.Map, state, OrderFixture.One, new UnitMove(walker.Id, land)));
        Assert.Null(MoveRules.Check(fixture.Map, state, OrderFixture.One, new UnitMove(walker.Id, fixture.Base)));
        CombatLedger ledger = Move(fixture, state, new UnitMove(ship.Id, sea), new UnitMove(walker.Id, land));
        Assert.Equal(sea, ledger.State.Units.First(unit => unit.Id == ship.Id).Cell);
        Assert.All([rider.Id, walker.Id], id =>
        {
            MatchUnit aboard = ledger.State.Units.First(unit => unit.Id == id);
            Assert.Equal((sea, ship.Id), (aboard.Cell, aboard.Carrier));
        });
    }

    /// <summary>Cargo follows its ship, and an AI seat's passenger with a move goes ashore.</summary>
    /// <remarks>
    /// <para>Purpose: An AI seat's move takes the unit off its carrier, as in the reference, and the check accepts it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The rider follows the ship, and the walker ends on its destination with no carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CargoFollowsItsShipAndAnAiPassengerWithAMoveGoesAshore()
    {
        (OrderFixture fixture, MatchState state, MatchUnit ship, MatchUnit rider, MatchUnit walker, HexCell land, HexCell sea) = LoadedShip(2);
        var seat = new SeatId(2);
        Assert.Null(MoveRules.Check(fixture.Map, state, seat, new UnitMove(walker.Id, land)));
        CombatLedger ledger = Move(fixture, state, new UnitMove(ship.Id, sea), new UnitMove(walker.Id, land));
        Assert.Equal(sea, ledger.State.Units.First(unit => unit.Id == ship.Id).Cell);
        MatchUnit followed = ledger.State.Units.First(unit => unit.Id == rider.Id);
        Assert.Equal((sea, ship.Id), (followed.Cell, followed.Carrier));
        MatchUnit ashore = ledger.State.Units.First(unit => unit.Id == walker.Id);
        Assert.Equal(land, ashore.Cell);
        Assert.Null(ashore.Carrier);
    }
}
