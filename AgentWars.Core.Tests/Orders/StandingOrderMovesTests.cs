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

/// <summary>Tests the moves that standing orders give.</summary>
/// <remarks>
/// <para>Purpose: Ports the generation cases of the reference.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StandingOrderMovesTests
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
        GeneratedMoves generated = StandingOrderMoves.Generate(map, ordered, human);
        StandingOrder order = generated.State.StandingOrders[mine];
        UnitMove move = Assert.Single(generated.Moves);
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
        GeneratedMoves first = StandingOrderMoves.Generate(map, cut, human);
        Assert.Empty(first.Moves);
        Assert.Equal((StandingOrderStatus.Blocked, 0), (first.State.StandingOrders[mine].Status, first.State.StandingOrders[mine].TurnsRemaining));
        MatchState reachable = first.State with { StandingOrders = first.State.StandingOrders.SetItem(mine, first.State.StandingOrders[mine] with { Target = far }) };
        GeneratedMoves second = StandingOrderMoves.Generate(map, reachable, human);
        Assert.Empty(second.Moves);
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
        GeneratedMoves first = StandingOrderMoves.Generate(map, ordered, human);
        Assert.Equal(new UnitMove(mine, near), Assert.Single(first.Moves));
        Assert.Equal((StandingOrderStatus.Patrolling, 1), (first.State.StandingOrders[mine].Status, first.State.StandingOrders[mine].WaypointIndex));
        MatchState watched = ordered with { Units = [.. ordered.Units.Select(unit => unit.Id == state.Units[1].Id ? unit with { Cell = OrderBoard.Ring(1)[3] } : unit)] };
        Assert.Equal(StandingOrderStatus.Contact, StandingOrderMoves.Generate(map, watched, human).State.StandingOrders[mine].Status);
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
        GeneratedMoves closing = StandingOrderMoves.Generate(map, ordered, human);
        Assert.Single(closing.Moves);
        Assert.Equal(StandingOrderStatus.Closing, closing.State.StandingOrders[mine].Status);
        MatchState leashed = ordered with { StandingOrders = ordered.StandingOrders.SetItem(mine, ordered.StandingOrders[mine] with { MaxDistance = 1 }) };
        GeneratedMoves stopped = StandingOrderMoves.Generate(map, leashed, human);
        Assert.Empty(stopped.Moves);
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
        Assert.Single(StandingOrderMoves.Generate(map, defending, human).Moves);
        MatchState holding = StandingOrderAssignment.Assign(map, state, human, new StandingOrderRequest(mine, StandingOrderType.HoldFire)).State!;
        Assert.Empty(StandingOrderMoves.Generate(map, holding, human).Moves);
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

        GeneratedMoves one = StandingOrderMoves.Generate(map, ordered, first);
        GeneratedMoves two = StandingOrderMoves.Generate(map, ordered, second);
        Assert.Equal(["h1-i10", "h1-i2"], one.Moves.Select(move => move.Unit.ToString()));
        Assert.Equal(["h2-t1"], two.Moves.Select(move => move.Unit.ToString()));
        Assert.Equal(ordered.StandingOrders[state.Units[2].Id], one.State.StandingOrders[state.Units[2].Id]);
    }
}
