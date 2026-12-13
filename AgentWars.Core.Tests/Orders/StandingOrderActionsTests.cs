using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Movement;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the moves that standing orders give.</summary>
/// <remarks>
/// <para>Purpose: Ports the generation cases of the reference.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StandingOrderActionsTests
{
    /// <summary>A march gives one move, to the end of its first turn, and the turns remaining are the route's less one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the generation of a march move.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The move, the turns remaining and the status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchGivesAMoveToTheEndOfItsFirstTurn()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        HexCell far = OrderBoard.Ring(4)[0];
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.March) { Target = far }).State!;
        GeneratedOrders generated = StandingOrderActions.Generate(map, ordered, human);
        StandingOrder order = generated.State.StandingOrders[mine];
        UnitMove move = Assert.Single(generated.Orders.Moves);
        Assert.Equal(new UnitMove(mine, ordered.StandingOrders[mine].NextMove!.Value), move);
        Assert.Equal(ordered.StandingOrders[mine].TurnsRemaining - 1, order.TurnsRemaining);
        Assert.Equal(StandingOrderStatus.EnRoute, order.Status);
    }

    /// <summary>A march that cannot be routed becomes blocked with no turns, and is skipped afterwards.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the blocked march case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No move, the status Blocked, and the same on the next turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABlockedMarchGivesNoMoveAndIsNotTriedAgain()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        HexCell far = OrderBoard.Ring(4)[0];
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.March) { Target = far }).State!;
        MatchState cut = ordered with { StandingOrders = ordered.StandingOrders.SetItem(mine, ordered.StandingOrders[mine] with { Target = OrderBoard.Ring(5)[0] }) };
        GeneratedOrders first = StandingOrderActions.Generate(map, cut, human);
        Assert.Empty(first.Orders.Moves);
        Assert.Equal((StandingOrderStatus.Blocked, 0), (first.State.StandingOrders[mine].Status, first.State.StandingOrders[mine].TurnsRemaining));
        MatchState reachable = first.State with { StandingOrders = first.State.StandingOrders.SetItem(mine, first.State.StandingOrders[mine] with { Target = far }) };
        GeneratedOrders second = StandingOrderActions.Generate(map, reachable, human);
        Assert.Empty(second.Orders.Moves);
        Assert.Equal(StandingOrderStatus.Blocked, second.State.StandingOrders[mine].Status);
    }

    /// <summary>A patrol heads for its waypoint, moves on to the next when it arrives within the turn, and shows contact when an enemy is one hex away.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the patrol generation.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The status, the waypoint index and the contact status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APatrolVisitsItsWaypointsAndSetsContact()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        HexCell near = OrderBoard.Ring(1)[0];
        HexCell farther = OrderBoard.Ring(3)[0];
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.Patrol) { Waypoints = [near, farther] }).State!;
        GeneratedOrders first = StandingOrderActions.Generate(map, ordered, human);
        Assert.Equal(new UnitMove(mine, near), Assert.Single(first.Orders.Moves));
        Assert.Equal((StandingOrderStatus.Patrolling, 1), (first.State.StandingOrders[mine].Status, first.State.StandingOrders[mine].WaypointIndex));
        MatchState watched = ordered with { Units = [.. ordered.Units.Select(unit => unit.Id == state.Units[1].Id ? unit with { Cell = OrderBoard.Ring(1)[3] } : unit)] };
        Assert.Equal(StandingOrderStatus.Contact, StandingOrderActions.Generate(map, watched, human).State.StandingOrders[mine].Status);
    }

    /// <summary>A pursuit closes in on its target, and stops with TargetOutOfRange when the target is beyond the leash.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the pursuit generation.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A move and the status Closing, then no move and TargetOutOfRange.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APursuitClosesInAndEndsOutOfRange()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        UnitId target = state.Units[1].Id;
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.Pursue) { TargetUnit = target }).State!;
        GeneratedOrders closing = StandingOrderActions.Generate(map, ordered, human);
        Assert.Single(closing.Orders.Moves);
        Assert.Equal(StandingOrderStatus.Closing, closing.State.StandingOrders[mine].Status);
        MatchState leashed = ordered with { StandingOrders = ordered.StandingOrders.SetItem(mine, ordered.StandingOrders[mine] with { MaxDistance = 1 }) };
        GeneratedOrders stopped = StandingOrderActions.Generate(map, leashed, human);
        Assert.Empty(stopped.Orders.Moves);
        Assert.Equal(StandingOrderStatus.TargetOutOfRange, stopped.State.StandingOrders[mine].Status);
    }

    /// <summary>A defend order off its post gives a move toward it, and a hold fire order gives none.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the defend generation.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One move for the defender and none for the holder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefendOrderWalksBackAndHoldFireMoves()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        HexCell post = OrderBoard.Ring(3)[0];
        MatchState defending = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.Defend) { Target = post }).State!;
        Assert.Single(StandingOrderActions.Generate(map, defending, human).Orders.Moves);
        MatchState holding = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.HoldFire)).State!;
        Assert.Empty(StandingOrderActions.Generate(map, holding, human).Orders.Moves);
    }

    /// <summary>Each human seat gets only the moves of its own orders, and the moves of one seat come in text order of unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Several humans give orders at once.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each seat's moves name its own units, in text order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoHumanSeatsFollowTheirOrdersApartAndInTextOrder()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 2, center), (1, UnitType.Infantry, 10, center), (3, UnitType.Armor, 1, center));
        Owner first = OrderBoard.OwnerOf(state, 1);
        Owner second = OrderBoard.OwnerOf(state, 3);
        HexCell far = OrderBoard.Ring(3)[0];
        MatchState ordered = state;
        foreach (MatchUnit unit in state.Units)
        {
            ordered = StandingOrderAssignment.Assign(map, ordered, unit.Owner, new StandingOrderRequest(unit.Id, StandingOrderType.March) { Target = far }).State!;
        }

        GeneratedOrders one = StandingOrderActions.Generate(map, ordered, first);
        GeneratedOrders two = StandingOrderActions.Generate(map, ordered, second);
        Assert.Equal(["h1-i10", "h1-i2"], one.Orders.Moves.Select(move => move.Unit.ToString()));
        Assert.Equal(["h2-t1"], two.Orders.Moves.Select(move => move.Unit.ToString()));
        Assert.Equal(ordered.StandingOrders[state.Units[2].Id], one.State.StandingOrders[state.Units[2].Id]);
    }

    /// <summary>A defending armor unit fires at an enemy in range, a hidden enemy draws no fire, and a march fires only when asked.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the firing cases of the reference's standing order tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One ranged attack at the near enemy, none at an enemy beyond sight, and a march engages only with the flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefendFiresMarchFiresWhenAskedAndAnUnseenEnemyDrawsNoFire()
    {
        OrderFixture fixture = OrderFixture.Start(true);
        (OrderFixture withArmor, MatchUnit armor) = fixture.WithOwn(fixture.Base, UnitType.Armor, 63);
        Owner mine = Owner.Of(OrderFixture.One);
        HexCell near = withArmor.Map.Hexes.Keys.First(cell => HexLines.Distance(fixture.Base, cell) == 1);
        HexCell beyond = withArmor.Map.Hexes.Keys.First(cell => HexLines.Distance(fixture.Base, cell) is >= 3 and <= 4);
        var routes = new OrderRoutes(withArmor.Map, withArmor.State, mine);
        HexCell far = withArmor.Map.Hexes.Keys.First(cell => HexLines.Distance(fixture.Base, cell) is >= 2 and <= 12 && routes.Plan(armor, cell, false).Route is { Turns: > 0 });

        MatchState defending = Assigned(withArmor.Map, withArmor.WithEnemy(beyond).State, mine, new StandingOrderRequest(armor.Id, StandingOrderType.Defend));
        Assert.Empty(StandingOrderActions.Generate(withArmor.Map, defending, mine).Orders.RangedAttacks);
        MatchState close = Assigned(withArmor.Map, withArmor.WithEnemy(near).State, mine, new StandingOrderRequest(armor.Id, StandingOrderType.Defend));
        Assert.Equal([new RangedAttack(armor.Id, near)], StandingOrderActions.Generate(withArmor.Map, close, mine).Orders.RangedAttacks);

        OrderFixture enemyNear = withArmor.WithEnemy(near);
        MatchState quiet = Assigned(enemyNear.Map, enemyNear.State, mine, new StandingOrderRequest(armor.Id, StandingOrderType.March) { Target = far, AvoidsEnemies = false });
        Assert.Empty(StandingOrderActions.Generate(enemyNear.Map, quiet, mine).Orders.RangedAttacks);
        MatchState engaging = Assigned(enemyNear.Map, enemyNear.State, mine, new StandingOrderRequest(armor.Id, StandingOrderType.March) { Target = far, AvoidsEnemies = false, EngagesEnRoute = true });
        Assert.Equal([new RangedAttack(armor.Id, near)], StandingOrderActions.Generate(enemyNear.Map, engaging, mine).Orders.RangedAttacks);
    }

    /// <summary>Assigns an order and fails the case with the refusal when there is one.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a refused assignment readable in the case above.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: The state with the order.</para>
    /// <para>Exceptions: Fails the assertion when the order is refused.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="request">The request.</param>
    private static MatchState Assigned(GameMap map, MatchState state, Owner owner, StandingOrderRequest request)
    {
        StateChange change = StandingOrderAssignment.Assign(map, state, owner, request);
        Assert.True(change.Refusal is null, change.Refusal);
        return change.State!;
    }
}
