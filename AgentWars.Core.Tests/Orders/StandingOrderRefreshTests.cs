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

/// <summary>Tests the refresh of standing orders.</summary>
/// <remarks>
/// <para>Purpose: Ports the expiry, defend post and next move cases of the reference.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StandingOrderRefreshTests
{
    /// <summary>An order whose unit no longer exists is removed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the expiry of orders of lost units.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The order is gone and other owners' orders stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOrderOfAGoneUnitIsRemoved()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.HoldFire)).State!;
        MatchState other = StandingOrderAssignment.Assign(map, ordered, OrderBoard.OwnerOf(state, 3), new StandingOrderRequest(state.Units[2].Id, StandingOrderType.HoldFire)).State!;
        MatchState lost = other with { Units = [.. other.Units.Skip(1)] };
        MatchState refreshed = StandingOrderRefresh.Apply(map, lost, human);
        Assert.Equal([state.Units[2].Id], refreshed.StandingOrders.Keys);
    }

    /// <summary>A march whose unit stands on its destination is removed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the removal of an arrived march.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The order is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchThatHasArrivedIsRemoved()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        HexCell far = OrderBoard.Ring(2)[0];
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.March) { Target = far }).State!;
        MatchState there = ordered with { Units = [.. ordered.Units.Select(unit => unit.Id == mine ? unit with { Cell = far } : unit)] };
        Assert.Empty(StandingOrderRefresh.Apply(map, there, human).StandingOrders);
        Assert.Single(StandingOrderRefresh.Apply(map, ordered, human).StandingOrders);
    }

    /// <summary>An air unit that somehow holds a march order loses it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the air ineligible check of the refresh.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The order is removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirLosesAMovementOrderItCannotHave()
    {
        GameMap map = OrderBoard.Map();
        MatchState state = OrderBoard.With(false, (1, UnitType.Air, 1, OrderBoard.Center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        StandingOrder order = new() { Unit = state.Units[0].Id, Owner = human, Type = StandingOrderType.March, Status = StandingOrderStatus.EnRoute, Origin = OrderBoard.Center, CreatedTurn = 1, Target = OrderBoard.Ring(2)[0], TargetUnit = null, MaxDistance = null, AvoidsEnemies = false, Waypoints = [], WaypointIndex = 0, TurnEnds = [], TurnsRemaining = 0, NextMove = null };
        MatchState forced = state with { StandingOrders = state.StandingOrders.Add(order.Unit, order) };
        Assert.Empty(StandingOrderRefresh.Apply(map, forced, human).StandingOrders);
    }

    /// <summary>A pursuit is removed when the target is no longer in the owner's view.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the pursuit end rule: a target out of sight ends the pursuit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The order stays while the target is seen and goes when it is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APursuitEndsWhenItsTargetGoesOutOfSight()
    {
        GameMap map = OrderBoard.Map();
        HexCell near = OrderBoard.Ring(1)[0];
        MatchState state = OrderBoard.With(true, (1, UnitType.Infantry, 1, OrderBoard.Center), (2, UnitType.Infantry, 1, near));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId target = state.Units[1].Id;
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(state.Units[0].Id, StandingOrderType.Pursue) { TargetUnit = target }).State!;
        Assert.Single(StandingOrderRefresh.Apply(map, ordered, human).StandingOrders);
        MatchState away = ordered with { Units = [ordered.Units[0], ordered.Units[1] with { Cell = OrderBoard.Ring(4)[0] }] };
        Assert.Empty(StandingOrderRefresh.Apply(map, away, human).StandingOrders);
        MatchState gone = ordered with { Units = [ordered.Units[0]] };
        Assert.Empty(StandingOrderRefresh.Apply(map, gone, human).StandingOrders);
    }

    /// <summary>A defend order on its post holds with no route, off its post it is en route with a route, and a post that cannot be reached moves to the unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the defend post cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Statuses, routes and posts as in the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefendOrderWalksBackToItsPostOrHolds()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        HexCell post = OrderBoard.Ring(2)[0];
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.Defend) { Target = post }).State!;
        StandingOrder walking = OrderBoard.OrderOf(StandingOrderRefresh.Apply(map, ordered, human), mine);
        Assert.Equal((StandingOrderStatus.EnRoute, post), (walking.Status, walking.Target!.Value));
        Assert.True(walking.TurnsRemaining > 0);
        Assert.NotNull(walking.NextMove);
        MatchState onPost = ordered with { Units = [.. ordered.Units.Select(unit => unit.Id == mine ? unit with { Cell = post } : unit)] };
        StandingOrder holding = OrderBoard.OrderOf(StandingOrderRefresh.Apply(map, onPost, human), mine);
        Assert.Equal((StandingOrderStatus.Holding, 0, (HexCell?)null), (holding.Status, holding.TurnsRemaining, holding.NextMove));
        StandingOrder unreachable = OrderBoard.OrderOf(StandingOrderRefresh.Apply(map, ordered with { StandingOrders = ordered.StandingOrders.SetItem(mine, ordered.StandingOrders[mine] with { Target = OrderBoard.Ring(5)[0] }) }, human), mine);
        Assert.Equal((StandingOrderStatus.Holding, center), (unreachable.Status, unreachable.Target!.Value));
    }

    /// <summary>A land unit aboard a carrier keeps its order as it is.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's refresh skips a land unit with a carrier before any other rule, so a defend order aboard stays en route with no route, and a march to the unit's own hex is not removed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both orders are unchanged by the refresh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOrderOfAUnitAboardACarrierIsLeftAlone()
    {
        GameMap map = OrderBoard.Map();
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, OrderBoard.Center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, OrderBoard.Center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.Defend) { Target = OrderBoard.Ring(2)[0] }).State!;
        MatchState aboard = ordered with { Units = [.. ordered.Units.Select(unit => unit.Id == mine ? unit with { Carrier = state.Units[2].Id } : unit)] };
        Assert.Equal(aboard.StandingOrders[mine], StandingOrderRefresh.Apply(map, aboard, human).StandingOrders[mine]);
        Assert.NotEqual(aboard.StandingOrders[mine], OrderBoard.OrderOf(StandingOrderRefresh.Apply(map, ordered, human), mine));
    }

    /// <summary>The refresh leaves the post of an air unit alone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the air defender case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The post and status are unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirDefenderKeepsItsPost()
    {
        GameMap map = OrderBoard.Map();
        MatchState state = OrderBoard.With(false, (1, UnitType.Air, 1, OrderBoard.Center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        MatchState ordered = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(state.Units[0].Id, StandingOrderType.Defend) { Target = OrderBoard.Ring(3)[0] }).State!;
        StandingOrder order = OrderBoard.OrderOf(StandingOrderRefresh.Apply(map, ordered, human), state.Units[0].Id);
        Assert.Equal((StandingOrderStatus.Holding, OrderBoard.Ring(3)[0]), (order.Status, order.Target!.Value));
    }

    /// <summary>When the unit stands on the next move, it moves on to the end of the following turn, and an upcoming next move is not skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the next move cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The next move changes only when the unit stands on it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNextMoveSkipsAStepTheUnitAlreadyStandsOn()
    {
        GameMap map = OrderBoard.Map();
        HexCell center = OrderBoard.Center;
        MatchState state = OrderBoard.With(false, (1, UnitType.Infantry, 1, center), (2, UnitType.Infantry, 1, OrderBoard.Ring(4)[0]), (3, UnitType.Armor, 1, center));
        Owner human = OrderBoard.OwnerOf(state, 1);
        UnitId mine = state.Units[0].Id;
        HexCell[] ends = [OrderBoard.Ring(1)[0], OrderBoard.Ring(2)[0], OrderBoard.Ring(3)[0]];
        StandingOrder order = new() { Unit = mine, Owner = human, Type = StandingOrderType.March, Status = StandingOrderStatus.EnRoute, Origin = center, CreatedTurn = 1, Target = ends[2], TargetUnit = null, MaxDistance = null, AvoidsEnemies = false, Waypoints = [], WaypointIndex = 0, TurnEnds = [.. ends], TurnsRemaining = 3, NextMove = ends[0] };
        MatchState forced = state with { StandingOrders = state.StandingOrders.Add(mine, order) };
        MatchState standing = forced with { Units = [.. forced.Units.Select(unit => unit.Id == mine ? unit with { Cell = ends[0] } : unit)] };
        Assert.Equal(ends[1], StandingOrderRefresh.Apply(map, standing, human).StandingOrders[mine].NextMove);
        Assert.Equal(ends[0], StandingOrderRefresh.Apply(map, forced, human).StandingOrders[mine].NextMove);
    }
}
