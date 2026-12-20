using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Keeps the standing orders of an owner true to the match.</summary>
/// <remarks>
/// <para>Purpose: Removes the orders that are done or void, refreshes the posts of defend orders, and moves the next step on when the unit already stands there. It ports expireAndUpdateStatus.</para>
/// <para>When to use: At the start of planning and before the moves of standing orders are made.</para>
/// <para>Expected outcome: A state whose orders of the owner are all live. A route is kept as the hexes where each turn ends, which replaces the reference's cached segments.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StandingOrderRefresh
{
    /// <summary>Refreshes the orders of one owner.</summary>
    /// <remarks>
    /// <para>Purpose: Removes the order of a unit that is gone, of an air unit with an order it cannot have, of a march that has arrived, and of a pursuit whose target the owner cannot see. A target that goes out of sight ends the pursuit.</para>
    /// <para>When to use: Before the orders of the owner are followed or shown.</para>
    /// <para>Expected outcome: The new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner whose orders to refresh.</param>
    public static MatchState Apply(GameMap map, MatchState state, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Refreshing the standing orders of {0}", owner);
        StandingOrder[] orders = [.. state.StandingOrders.Values.Where(order => order.Owner == owner)];
        if (orders.Length == 0)
        {
            return state;
        }

        var routes = new OrderRoutes(map, state, owner);
        ImmutableSortedDictionary<UnitId, StandingOrder> changed = state.StandingOrders;
        foreach (StandingOrder order in orders)
        {
            MatchUnit? unit = state.Units.FirstOrDefault(candidate => candidate.Id == order.Unit && candidate.Owner == owner);
            StandingOrder? kept = unit is null ? null : Refresh(order, unit, (routes, owner));
            changed = kept is null ? changed.Remove(order.Unit) : changed.SetItem(order.Unit, kept);
        }

        return state with { StandingOrders = changed };
    }

    /// <summary>Refreshes one order.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the removal rules, then the rule for a defend post, then moves the next step on.</para>
    /// <para>When to use: By Apply.</para>
    /// <para>Expected outcome: The order, or null when it is removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="unit">The unit of the order.</param>
    /// <param name="context">The owner's routes and the owner.</param>
    private static StandingOrder? Refresh(StandingOrder order, MatchUnit unit, (OrderRoutes Routes, Owner Owner) context)
    {
        // A land unit aboard a carrier holds its order untouched until it lands, as the reference's refresh skips it first.
        if (unit.Carrier is not null && unit.Type is UnitType.Infantry or UnitType.Armor)
        {
            return order;
        }

        if (unit.Type == UnitType.Air && order.Type is StandingOrderType.March or StandingOrderType.Pursue or StandingOrderType.Patrol)
        {
            return null;
        }

        return order.Type switch
        {
            StandingOrderType.Defend => RefreshPost(order, unit, context.Routes),
            StandingOrderType.March when order.Target == unit.Cell => null,
            StandingOrderType.Pursue when !(order.TargetUnit is { } target && context.Routes.Find(target) is { } found && found.Owner != context.Owner) => null,
            _ => AdvanceNextMove(order, unit),
        };
    }

    /// <summary>Refreshes the post of a defend order.</summary>
    /// <remarks>
    /// <para>Purpose: A unit on its post holds. A unit off its post walks back and is en route, and a unit that cannot reach it makes its own hex the post and holds. Aircraft are left alone.</para>
    /// <para>When to use: By Refresh.</para>
    /// <para>Expected outcome: The order with its status and route set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="routes">The owner's routes.</param>
    private static StandingOrder RefreshPost(StandingOrder order, MatchUnit unit, OrderRoutes routes)
    {
        if (unit.Type == UnitType.Air || order.Target is not { } post)
        {
            return order;
        }

        if (unit.Cell == post)
        {
            return OrderRoutes.WithoutRoute(order with { Status = StandingOrderStatus.Holding });
        }

        return routes.Plan(unit, post, false).Route is { Turns: > 0 } route
            ? OrderRoutes.WithRoute(order with { Status = StandingOrderStatus.EnRoute }, route, route.Turns)
            : OrderRoutes.WithoutRoute(order with { Target = unit.Cell, Status = StandingOrderStatus.Holding });
    }

    /// <summary>Moves the next step on when the unit already stands on it.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that was stopped on a turn end does not have to walk there again, so the next step is the end of the following turn.</para>
    /// <para>When to use: By Refresh.</para>
    /// <para>Expected outcome: The order, with its next move changed when the unit stands on it and a later turn end exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="unit">The unit.</param>
    private static StandingOrder AdvanceNextMove(StandingOrder order, MatchUnit unit)
    {
        if (order.TurnsRemaining <= 0 || order.NextMove != unit.Cell || order.TurnEnds.Length < 2)
        {
            return order;
        }

        int index = order.TurnEnds.IndexOf(unit.Cell);
        return index < 0 || index + 1 >= order.TurnEnds.Length || order.TurnEnds[index + 1] == unit.Cell ? order : order with { NextMove = order.TurnEnds[index + 1] };
    }
}
