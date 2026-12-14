using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Follows the standing orders of an owner for one turn.</summary>
/// <remarks>
/// <para>Purpose: Ports generateOrdersForStandingOrders without its ranged attacks. It refreshes first, then goes through the orders in text order of unit ID, plans each route from what the owner can see, and records the progress of each order.</para>
/// <para>When to use: When a turn is resolved, for every owner.</para>
/// <para>Expected outcome: A new state and the moves of the owner's units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StandingOrderActions
{
    /// <summary>Makes the moves of an owner's standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: A march that cannot be routed becomes Blocked and is not tried again. A patrol, pursuit or defend order whose route fails gives no move and is tried again next turn. After a move, the turns remaining are the route's turns less one.</para>
    /// <para>When to use: When a turn is resolved.</para>
    /// <para>Expected outcome: The changed state and the moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner whose orders to follow.</param>
    public static GeneratedOrders Generate(GameMap map, MatchState state, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Following the standing orders of {0}", owner);
        MatchState fresh = StandingOrderRefresh.Apply(map, state, owner);
        var routes = new OrderRoutes(map, fresh, owner);
        ImmutableSortedDictionary<UnitId, StandingOrder> orders = fresh.StandingOrders;
        List<UnitMove> moves = [];
        var fireContext = new FireContext(map, fresh, routes, SparedBy(fresh, owner));
        var fire = new FireLists();
        foreach (StandingOrder order in fresh.StandingOrders.Values.Where(candidate => candidate.Owner == owner).OrderBy(candidate => candidate.Unit.ToString(), StringComparer.Ordinal))
        {
            MatchUnit? unit = fresh.Units.FirstOrDefault(candidate => candidate.Id == order.Unit && candidate.Owner == owner);
            if (unit is null || order.Type == StandingOrderType.HoldFire || unit.Carrier is not null)
            {
                continue;
            }

            (StandingOrder? next, HexCell? move, FireKind kind, HexCell? target) = Follow(order, unit, routes);
            AutomaticFire.Add(fireContext, unit, kind, target, fire);
            orders = next is null ? orders.Remove(order.Unit) : orders.SetItem(order.Unit, next);
            if (move is { } to)
            {
                moves.Add(new UnitMove(order.Unit, to));
            }
        }

        return new GeneratedOrders(fresh with { StandingOrders = orders }, new OrderSet { Moves = [.. moves], RangedAttacks = [.. fire.Ranged], AirStrikes = [.. fire.Strikes] });
    }

    /// <summary>Follows one order.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the rule for the order type.</para>
    /// <para>When to use: By Generate.</para>
    /// <para>Expected outcome: The order after this turn, or null when it is removed, and the hex it moves to, if any.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="routes">The owner's routes.</param>
    private static (StandingOrder? Order, HexCell? Move, FireKind Fire, HexCell? Target) Follow(StandingOrder order, MatchUnit unit, OrderRoutes routes) =>
        order.Type switch
        {
            StandingOrderType.Defend => FollowDefend(order, unit, routes),
            StandingOrderType.March => FollowMarch(order, unit, routes),
            StandingOrderType.Pursue => FollowPursuit(order, unit, routes),
            _ => FollowPatrol(order, unit, routes),
        };

    /// <summary>Records that a route gives a move.</summary>
    /// <remarks>
    /// <para>Purpose: The move goes to the end of the first turn, and the order keeps the rest of the route.</para>
    /// <para>When to use: By the rules of each order type.</para>
    /// <para>Expected outcome: The order with its route and the move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="route">The route.</param>
    private static (StandingOrder? Order, HexCell? Move, FireKind Fire, HexCell? Target) Moving(StandingOrder order, Route route, FireKind fire = FireKind.None, HexCell? target = null) =>
        (OrderRoutes.WithRoute(order, route, Math.Max(0, route.Turns - 1)), route.NextMove, fire, target);

    /// <summary>Follows a defend order.</summary>
    /// <remarks>
    /// <para>Purpose: Walks back to the post when off it. A unit on its post, and aircraft, have no route.</para>
    /// <para>When to use: By Follow.</para>
    /// <para>Expected outcome: The order and its move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="routes">The owner's routes.</param>
    private static (StandingOrder? Order, HexCell? Move, FireKind Fire, HexCell? Target) FollowDefend(StandingOrder order, MatchUnit unit, OrderRoutes routes)
    {
        HexCell post = order.Target ?? unit.Cell;
        if (post == unit.Cell || unit.Type == UnitType.Air)
        {
            return (OrderRoutes.WithoutRoute(order), null, FireKind.Defend, null);
        }

        return routes.Plan(unit, post, false).Route is { Turns: > 0 } route ? Moving(order, route, FireKind.Defend) : (order, null, FireKind.Defend, null);
    }

    /// <summary>Follows a march order.</summary>
    /// <remarks>
    /// <para>Purpose: A route that fails blocks the order for good. A route with no steps removes it.</para>
    /// <para>When to use: By Follow.</para>
    /// <para>Expected outcome: The order and its move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="routes">The owner's routes.</param>
    private static (StandingOrder? Order, HexCell? Move, FireKind Fire, HexCell? Target) FollowMarch(StandingOrder order, MatchUnit unit, OrderRoutes routes)
    {
        if (order.Status == StandingOrderStatus.Blocked || order.Target is not { } destination)
        {
            return (order, null, FireKind.None, null);
        }

        RouteResult result = routes.Plan(unit, destination, order.AvoidsEnemies);
        if (result.Route is not { } route)
        {
            return (OrderRoutes.WithoutRoute(order with { Status = StandingOrderStatus.Blocked }), null, FireKind.None, null);
        }

        return route.Turns == 0 ? (null, null, FireKind.None, null) : Moving(order, route, order.EngagesEnRoute ? FireKind.March : FireKind.None);
    }

    /// <summary>Follows a pursuit.</summary>
    /// <remarks>
    /// <para>Purpose: Ends in TargetOutOfRange when the target is farther from the origin than the leash. Otherwise closes in on the target, going around other enemies.</para>
    /// <para>When to use: By Follow.</para>
    /// <para>Expected outcome: The order and its move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="routes">The owner's routes.</param>
    private static (StandingOrder? Order, HexCell? Move, FireKind Fire, HexCell? Target) FollowPursuit(StandingOrder order, MatchUnit unit, OrderRoutes routes)
    {
        if (order.TargetUnit is not { } targetId || routes.Find(targetId) is not { } target || target.Owner == order.Owner)
        {
            return (order, null, FireKind.None, null);
        }

        if (order.MaxDistance is { } leash && HexRange.Distance(order.Origin, target.Cell) is { } away && away > leash)
        {
            return (order with { Status = StandingOrderStatus.TargetOutOfRange }, null, FireKind.None, null);
        }

        if (routes.Plan(unit, target.Cell, true).Route is not { } route)
        {
            return (order, null, FireKind.None, null);
        }

        StandingOrder closing = order with { Status = StandingOrderStatus.Closing };
        return route.Turns > 0 ? Moving(closing, route, FireKind.Pursue, target.Cell) : (OrderRoutes.WithoutRoute(closing), null, FireKind.Pursue, target.Cell);
    }

    /// <summary>Follows a patrol.</summary>
    /// <remarks>
    /// <para>Purpose: Goes to the current waypoint, and on to the next one when the rest of the route takes a turn or less. Sets Contact when an enemy that the owner sees is exactly one hex away.</para>
    /// <para>When to use: By Follow.</para>
    /// <para>Expected outcome: The order and its move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="routes">The owner's routes.</param>
    private static (StandingOrder? Order, HexCell? Move, FireKind Fire, HexCell? Target) FollowPatrol(StandingOrder order, MatchUnit unit, OrderRoutes routes)
    {
        if (order.Waypoints.Length < 2)
        {
            return (order, null, FireKind.None, null);
        }

        int index = order.WaypointIndex % order.Waypoints.Length;
        if (routes.Plan(unit, order.Waypoints[index], false).Route is not { } route)
        {
            return (order, null, FireKind.None, null);
        }

        StandingOrder patrolling = order with { Status = StandingOrderStatus.Patrolling };
        int next = route.Turns <= 1 ? (index + 1) % order.Waypoints.Length : index;
        (StandingOrder? moved, HexCell? move, _, _) = route.Turns > 0 ? Moving(patrolling with { WaypointIndex = next }, route) : (OrderRoutes.WithoutRoute(patrolling with { WaypointIndex = next }), null, FireKind.None, null);
        bool contact = routes.Others.Any(other => HexRange.Distance(unit.Cell, other.Cell) == 1);
        return (contact && moved is not null ? moved with { Status = StandingOrderStatus.Contact } : moved, move, FireKind.None, null);
    }

    /// <summary>Lists the sides that an owner spares.</summary>
    /// <remarks>
    /// <para>Purpose: Automatic fire never picks a unit of a side that a model told the commander to spare.</para>
    /// <para>When to use: When fire is built for an owner.</para>
    /// <para>Expected outcome: The spared seats, or none for Neutral and for a seat with no list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="owner">The owner.</param>
    internal static IReadOnlySet<SeatId> SparedBy(MatchState state, Owner owner) =>
        owner.Seat is { } seat && state.Seats.FirstOrDefault(candidate => candidate.Id == seat) is { Memory.SparedSides.IsDefaultOrEmpty: false } own
            ? own.Memory.SparedSides.Select(spared => spared.Side).ToHashSet()
            : ImmutableHashSet<SeatId>.Empty;
}
