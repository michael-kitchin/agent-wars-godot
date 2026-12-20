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
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests giving and cancelling standing orders.</summary>
/// <remarks>
/// <para>Purpose: Ports the assignment cases of the reference and checks that no refusal or route uses what a seat cannot see.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StandingOrderAssignmentTests
{
    /// <summary>A unit that does not exist or belongs to another owner is not found.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the unit-not-found case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same text for both.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownOrForeignUnitIsRefused()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(3)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        UnitId theirs = state.Units[1].Id;
        Assert.Equal("Unit not found: h1-i9", StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(new UnitId(state.Seats[0].Code, UnitType.Infantry, 9), StandingOrderType.HoldFire)).Refusal);
        Assert.Equal($"Unit not found: {theirs}", StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(theirs, StandingOrderType.HoldFire)).Refusal);
    }

    /// <summary>Air units are refused movement orders with the reference text, and a defend order holds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the air rejection case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three refusals, and a holding defend order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirCannotMarchPursueOrPatrolButCanDefend()
    {
        GameMap map = OrderBoard.Map();
        MatchState state = OrderBoard.With(false, (1, UnitType.Air, 1, OrderBoard.Center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId air = state.Units[0].Id;
        foreach ((StandingOrderType type, string word) in new[] { (StandingOrderType.March, "march"), (StandingOrderType.Pursue, "pursue"), (StandingOrderType.Patrol, "patrol") })
        {
            Assert.Equal($"Air units cannot take a {word} standing order because they do not move hex by hex. Use an air strike to attack, a ferry order to reposition, or a defend order to keep striking targets in range.", StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(air, type)).Refusal);
        }

        StateChange defend = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(air, StandingOrderType.Defend) { Target = OrderBoard.Ring(3)[0] });
        Assert.Equal(StandingOrderStatus.Holding, OrderBoard.OrderOf(defend.State!, air).Status);
    }

    /// <summary>A missile takes only a hold fire order, and cannot cancel it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the missile rules for orders.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileOnlyHoldsFireAndItsOrderCannotBeCancelled()
    {
        GameMap map = OrderBoard.Map();
        MatchState state = OrderBoard.With(false, (1, UnitType.Missile, 1, OrderBoard.Center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId missile = state.Units[0].Id;
        Assert.Equal("Missiles cannot take a march standing order. A missile always holds; launch it with a missileLaunches entry.", StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(missile, StandingOrderType.March)).Refusal);
        MatchState held = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(missile, StandingOrderType.HoldFire)).State!;
        Assert.Equal("A missile always holds, so its order cannot be cancelled.", StandingOrderAssignment.Cancel(held, human, missile).Refusal);
    }

    /// <summary>A patrol is refused with fewer than two waypoints, a waypoint off the map and a waypoint on the wrong ground.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the patrol cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each refusal names the waypoint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APatrolNeedsTwoWaypointsOnGroundTheUnitCanStandOn()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(3)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        UnitId theirs = state.Units[1].Id;
        HexCell water = OrderBoard.Ring(5)[0];
        HexCell offMap = OrderBoard.Ring(7)[0];
        StandingOrderRequest patrol = new(mine, StandingOrderType.Patrol);
        Assert.Equal("Patrol requires at least 2 waypoints", StandingOrderAssignment.Assign(map, state, human, patrol with { Waypoints = [center] }).Refusal);
        Assert.Equal("Patrol waypoint 2 is off the operational map (coordinates do not resolve to a briefing cell).", StandingOrderAssignment.Assign(map, state, human, patrol with { Waypoints = [center, offMap] }).Refusal);
        Assert.Equal("Patrol waypoint 2 is impassable for infantry on the operational map.", StandingOrderAssignment.Assign(map, state, human, patrol with { Waypoints = [center, water] }).Refusal);
        StateChange ok = StandingOrderAssignment.Assign(map, state, human, patrol with { Waypoints = [center, OrderBoard.Ring(2)[0]] });
        Assert.Equal(StandingOrderStatus.Patrolling, OrderBoard.OrderOf(ok.State!, mine).Status);
    }

    /// <summary>A pursuit target that does not exist, is the owner's own, or is hidden by fog gets one and the same refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that no refusal reveals a hidden unit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: All three refusals are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APursuitNeedsAnEnemyTheOwnerCanSee()
    {
        GameMap map = OrderBoard.Map();
        HexCell far = OrderBoard.Ring(4)[0];
        MatchState state = OrderBoard.With(true, (1, UnitType.Infantry, 1, OrderBoard.Center), (1, UnitType.Infantry, 2, OrderBoard.Ring(1)[0]), (2, UnitType.Infantry, 1, far));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId hidden = state.Units[2].Id;
        UnitId own = state.Units[1].Id;
        UnitId none = new(state.Seats[1].Code, UnitType.Infantry, 9);
        string?[] refusals = [.. new[] { hidden, own, none }.Select(target => StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(state.Units[0].Id, StandingOrderType.Pursue) { TargetUnit = target }).Refusal)];
        Assert.All(refusals, refusal => Assert.StartsWith("Target unit not found: ", refusal, StringComparison.Ordinal));
        Assert.Equal(new[] { hidden, own, none }.Select(target => $"Target unit not found: {target}"), refusals);
        MatchState seen = state with { Settings = state.Settings with { FogOfWar = false } };
        StateChange pursuit = StandingOrderAssignment.Assign(map, seen, human, new StandingOrderRequest(state.Units[0].Id, StandingOrderType.Pursue) { TargetUnit = hidden });
        Assert.Equal(StandingOrderStatus.EnRoute, OrderBoard.OrderOf(pursuit.State!, state.Units[0].Id).Status);
        Assert.True(OrderBoard.OrderOf(pursuit.State!, state.Units[0].Id).AvoidsEnemies);
    }

    /// <summary>A march to the hex the unit stands on stores no order and removes any it had.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the march-to-current-hex case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No order remains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchToTheUnitsOwnHexRemovesItsOrder()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(3)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        UnitId theirs = state.Units[1].Id;
        MatchState holding = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.HoldFire)).State!;
        Assert.True(holding.StandingOrders.ContainsKey(mine));
        MatchState marched = StandingOrderAssignment.Assign(map, holding, human, new StandingOrderRequest(mine, StandingOrderType.March) { Target = center }).State!;
        Assert.False(marched.StandingOrders.ContainsKey(mine));
    }

    /// <summary>A human march does not avoid enemies unless asked, and an AI or Neutral march does.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the human default case, and proves that an AI seat and Neutral go around enemies.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The stored flag follows the owner and the request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchAvoidsEnemiesByDefaultOnlyForAiAndNeutral()
    {
        GameMap map = OrderBoard.Map();
        HexCell target = OrderBoard.Ring(3)[0];
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, OrderBoard.Center), (2, UnitType.Infantry, 1, OrderBoard.Center));
        StandingOrder Assigned(int seat, bool? avoid) =>
            OrderBoard.OrderOf(StandingOrderAssignment.Assign(map, state, OrderBoard.OwnerOf(state, seat), new StandingOrderRequest(state.Units[seat - 1].Id, StandingOrderType.March) { Target = target, AvoidsEnemies = avoid }).State!, state.Units[seat - 1].Id);
        Assert.False(Assigned(1, null).AvoidsEnemies);
        Assert.True(Assigned(1, true).AvoidsEnemies);
        Assert.True(Assigned(2, null).AvoidsEnemies);
        Assert.False(Assigned(2, false).AvoidsEnemies);
        Assert.True(StandingOrderAssignment.AvoidsEnemiesByDefault(Owner.Neutral, state));
    }

    /// <summary>A march stores the end of its first turn, the turn ends and the turns it needs.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the route data of an assigned march.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The next move is the first turn end and the turns equal the route's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchStoresItsRouteAndTurns()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(3)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        UnitId theirs = state.Units[1].Id;
        HexCell far = OrderBoard.Ring(4)[0];
        StandingOrder order = OrderBoard.OrderOf(StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.March) { Target = far }).State!, mine);
        Route route = RoutePlanner.Plan(new MovementGround(map, state.Infrastructure), new RouteRequest(UnitType.Infantry, center, far) { Range = OneTurnMoves.RangeOf(UnitType.Infantry) }).Route!;
        Assert.Equal(route.TurnEnds, order.TurnEnds);
        Assert.Equal(route.NextMove, order.NextMove);
        Assert.Equal(route.Turns, order.TurnsRemaining);
        Assert.Equal((StandingOrderStatus.EnRoute, center, 1, far), (order.Status, order.Origin, order.CreatedTurn, order.Target!.Value));
    }

    /// <summary>A defend post off the map or on the water is refused, the unit's own hex and no post hold, and a reachable post is en route.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the defend post cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The refusal texts and statuses of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefendPostMustBeOnTheMapAndReachable()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(3)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        UnitId theirs = state.Units[1].Id;
        StandingOrderRequest defend = new(mine, StandingOrderType.Defend);
        Assert.Equal("Defend requires defendHex coordinates that resolve to an on-map cell.", StandingOrderAssignment.Assign(map, state, human, defend with { Target = OrderBoard.Ring(7)[0] }).Refusal);
        Assert.StartsWith("Defend post is out of reach for this unit: ", StandingOrderAssignment.Assign(map, state, human, defend with { Target = OrderBoard.Ring(5)[0] }).Refusal, StringComparison.Ordinal);
        Assert.Equal(StandingOrderStatus.Holding, OrderBoard.OrderOf(StandingOrderAssignment.Assign(map, state, human, defend).State!, mine).Status);
        Assert.Equal(StandingOrderStatus.Holding, OrderBoard.OrderOf(StandingOrderAssignment.Assign(map, state, human, defend with { Target = center }).State!, mine).Status);
        StandingOrder walking = OrderBoard.OrderOf(StandingOrderAssignment.Assign(map, state, human, defend with { Target = OrderBoard.Ring(2)[0] }).State!, mine);
        Assert.Equal(StandingOrderStatus.EnRoute, walking.Status);
        Assert.Equal(OrderBoard.Ring(2)[0], walking.Target);
    }

    /// <summary>A land unit aboard a carrier may defend a post it cannot walk to.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's route check skips a land unit with a carrier, so its order is made and stays en route until it lands.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit aboard gets an en route order to a post that refuses the same unit on land.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitAboardACarrierMayDefendAPostItCannotWalkTo()
    {
        GameMap map = OrderBoard.Map();
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, OrderBoard.Center), (2, UnitType.Infantry, 1, OrderBoard.Ring(3)[0]), (3, UnitType.Armor, 1, OrderBoard.Center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        MatchState aboard = state with { Units = [.. state.Units.Select(unit => unit.Id == mine ? unit with { Carrier = state.Units[2].Id } : unit)] };
        StandingOrderRequest unreachable = new(mine, StandingOrderType.Defend) { Target = OrderBoard.Ring(5)[0] };
        Assert.NotNull(StandingOrderAssignment.Assign(map, state, human, unreachable).Refusal);
        Assert.Equal(StandingOrderStatus.EnRoute, OrderBoard.OrderOf(StandingOrderAssignment.Assign(map, aboard, human, unreachable).State!, mine).Status);
    }

    /// <summary>Cancel removes a unit's order and says so when it has none.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cancel cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The order is gone, and the second cancel is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CancelRemovesTheOrderAndRefusesWhenThereIsNone()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(3)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        UnitId theirs = state.Units[1].Id;
        Assert.Equal($"No standing order found for unit {mine}", StandingOrderAssignment.Cancel(state, human, mine).Refusal);
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.HoldFire)).State!;
        Assert.Equal($"No standing order found for unit {mine}", StandingOrderAssignment.Cancel(ordered, OrderBoard.OwnerOf(state, 3), mine).Refusal);
        MatchState cancelled = StandingOrderAssignment.Cancel(ordered, human, mine).State!;
        Assert.Empty(cancelled.StandingOrders);
    }

    /// <summary>Two human seats each keep their own orders.</summary>
    /// <remarks>
    /// <para>Purpose: Several humans play at once.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both orders exist, with their own owners, and cancelling one leaves the other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoHumanSeatsCanHaveOrdersAtOnce()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(3)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        UnitId theirs = state.Units[1].Id;
        Owner other = OrderBoard.OwnerOf(state, 3);
        UnitId armor = state.Units[2].Id;
        HexCell far = OrderBoard.Ring(3)[0];
        MatchState first = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.March) { Target = far }).State!;
        MatchState both = StandingOrderAssignment.Assign(map, first, other, new StandingOrderRequest(armor, StandingOrderType.March) { Target = far }).State!;
        Assert.Equal(human, both.StandingOrders[mine].Owner);
        Assert.Equal(other, both.StandingOrders[armor].Owner);
        Assert.Equal($"No standing order found for unit {armor}", StandingOrderAssignment.Cancel(both, human, armor).Refusal);
        Assert.Single(StandingOrderAssignment.Cancel(both, human, mine).State!.StandingOrders);
    }

    /// <summary>With fog on, an enemy the seat cannot see on the way changes nothing about the route, while a visible enemy does when the march avoids enemies.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that hidden units do not leak into routes.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The route is the same with and without the hidden enemy, and differs for a visible one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHiddenEnemyChangesNeitherARouteNorARefusal()
    {
        GameMap map = OrderBoard.Map();
        HexCell far = OrderBoard.Ring(4)[0];
        HexCell[] direct = RoutePlanner.Plan(new MovementGround(map, ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty), new RouteRequest(UnitType.Infantry, OrderBoard.Center, far) { Range = OneTurnMoves.RangeOf(UnitType.Infantry) }).Route!.Cells.ToArray();
        HexCell blocker = direct[3];
        MatchState alone = OrderBoard.With(true, (1, UnitType.Infantry, 1, OrderBoard.Center));
        MatchState hidden = OrderBoard.With(true, (1, UnitType.Infantry, 1, OrderBoard.Center), (2, UnitType.Infantry, 1, blocker));
        Owner human = OrderBoard.OwnerOf(alone, 1);
        StandingOrderRequest march = new(alone.Units[0].Id, StandingOrderType.March) { Target = far, AvoidsEnemies = true };
        StandingOrder withoutEnemy = OrderBoard.OrderOf(StandingOrderAssignment.Assign(map, alone, human, march).State!, march.Unit);
        StandingOrder withHidden = OrderBoard.OrderOf(StandingOrderAssignment.Assign(map, hidden, human, march).State!, march.Unit);
        Assert.Equal(withoutEnemy.TurnEnds, withHidden.TurnEnds);
        Assert.Equal((withoutEnemy.NextMove, withoutEnemy.TurnsRemaining), (withHidden.NextMove, withHidden.TurnsRemaining));
        MatchState visible = hidden with { Settings = hidden.Settings with { FogOfWar = false } };
        StandingOrder withVisible = OrderBoard.OrderOf(StandingOrderAssignment.Assign(map, visible, human, march).State!, march.Unit);
        Assert.NotEqual(withoutEnemy.TurnEnds, withVisible.TurnEnds);
    }
}
