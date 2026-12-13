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

    /// <summary>Cargo follows its ship, and a passenger with a move of its own goes ashore first.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the internal entry that an AI's embarked unit uses. The checks refuse such a move for every seat.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ship's cargo ends on the ship's hex, the passenger that moves ends on its destination with no carrier, and the check refuses its order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CargoFollowsItsShipAndAPassengerWithAMoveGoesAshore()
    {
        OrderFixture start = OrderFixture.Start(false);
        (OrderFixture probe, MatchUnit scout) = start.WithOwn(start.Base, UnitType.Infantry, 75);
        HexCell land = LegalStep(probe, scout);
        HexCell sea = start.Map.Hexes.Values.Where(hex => hex.Terrain == AgentWars.Core.Terrain.TerrainKind.Water).Select(hex => hex.Cell).Order().First();
        (OrderFixture withShip, MatchUnit ship) = start.WithOwn(start.Base, UnitType.Naval, 71);
        (OrderFixture withRider, MatchUnit rider) = withShip.WithOwn(start.Base, UnitType.Infantry, 72);
        (OrderFixture withWalker, MatchUnit walker) = withRider.WithOwn(start.Base, UnitType.Infantry, 73);
        MatchState state = withWalker.State with { Units = [.. withWalker.State.Units.Select(unit => unit.Id == rider.Id || unit.Id == walker.Id ? unit with { Carrier = ship.Id } : unit)] };
        Assert.Equal(MoveRules.Embarked, MoveRules.Check(withWalker.Map, state, OrderFixture.One, new UnitMove(walker.Id, land)));
        Assert.Null(MoveRules.Check(withWalker.Map, state, OrderFixture.One, new UnitMove(walker.Id, start.Base)));
        CombatLedger ledger = Move(withWalker, state, new UnitMove(ship.Id, sea), new UnitMove(walker.Id, land));
        Assert.Equal(sea, ledger.State.Units.First(unit => unit.Id == ship.Id).Cell);
        MatchUnit followed = ledger.State.Units.First(unit => unit.Id == rider.Id);
        Assert.Equal(sea, followed.Cell);
        Assert.Equal(ship.Id, followed.Carrier);
        MatchUnit ashore = ledger.State.Units.First(unit => unit.Id == walker.Id);
        Assert.Equal(land, ashore.Cell);
        Assert.Null(ashore.Carrier);
    }
}
