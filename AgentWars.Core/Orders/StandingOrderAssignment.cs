using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Gives a unit a standing order, or takes it away.</summary>
/// <remarks>
/// <para>Purpose: Checks a request in the order the reference does, so the first failure decides the text, plans the route from what the owner can see, and returns a new state or a refusal.</para>
/// <para>When to use: When a seat or an AI assigns or cancels an order.</para>
/// <para>Expected outcome: A changed state, or a refusal text that reveals nothing the owner cannot see.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StandingOrderAssignment
{
    /// <summary>Tells whether a march goes around enemies by default.</summary>
    /// <remarks>
    /// <para>Purpose: A human seat does not, and an AI seat and Neutral do. This is the one place that says so.</para>
    /// <para>When to use: When a march request does not say.</para>
    /// <para>Expected outcome: True when enemies are avoided.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner of the order.</param>
    /// <param name="state">The match state.</param>
    public static bool AvoidsEnemiesByDefault(Owner owner, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return !state.IsHuman(owner);
    }

    /// <summary>Gives a unit a standing order.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces any order the unit has. A march to the unit's own hex removes the order instead. A pursuit and a march plan their route now.</para>
    /// <para>When to use: When a seat or an AI assigns an order.</para>
    /// <para>Expected outcome: The new state, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner of the unit.</param>
    /// <param name="request">The order asked for.</param>
    public static StateChange Assign(GameMap map, MatchState state, Owner owner, StandingOrderRequest request)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(request);
        GameLog.Debug("Assigning a {0} order to {1}", request.Type, request.Unit);
        MatchUnit? unit = state.Units.FirstOrDefault(candidate => candidate.Id == request.Unit && candidate.Owner == owner);
        if (unit is null)
        {
            return StateChange.Refused(StandingOrderMessages.UnitNotFound(request.Unit));
        }

        if (TypeRefusal(unit, request.Type) is { } typeRefusal)
        {
            return StateChange.Refused(typeRefusal);
        }

        var routes = new OrderRoutes(map, state, owner);
        string? refusal = request.Type switch
        {
            StandingOrderType.Patrol => PatrolRefusal(map, unit, request),
            StandingOrderType.Pursue => PursueRefusal(routes, owner, request),
            StandingOrderType.March => request.Target is null ? StandingOrderMessages.MarchNeedsDestination : null,
            StandingOrderType.Defend => DefendRefusal(map, routes, unit, request),
            _ => null,
        };
        if (refusal is not null)
        {
            return StateChange.Refused(refusal);
        }

        return Build(map, state, owner, (unit, request, routes));
    }

    /// <summary>Takes away a unit's standing order.</summary>
    /// <remarks>
    /// <para>Purpose: A missile's hold order cannot be cancelled.</para>
    /// <para>When to use: When a seat or an AI cancels an order.</para>
    /// <para>Expected outcome: The new state, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner of the unit.</param>
    /// <param name="unit">The unit.</param>
    public static StateChange Cancel(MatchState state, Owner owner, UnitId unit)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Cancelling the order of {0}", unit);
        if (!state.StandingOrders.TryGetValue(unit, out StandingOrder? order) || order.Owner != owner)
        {
            return StateChange.Refused(StandingOrderMessages.NoOrder(unit));
        }

        return unit.Type == UnitType.Missile
            ? StateChange.Refused(StandingOrderMessages.MissileCannotBeCancelled)
            : StateChange.Applied(state with { StandingOrders = state.StandingOrders.Remove(unit) });
    }

    /// <summary>Refuses an order type that the unit cannot take.</summary>
    /// <remarks>
    /// <para>Purpose: Air cannot march, pursue or patrol, and a missile can only hold fire.</para>
    /// <para>When to use: Before anything else about the order is checked.</para>
    /// <para>Expected outcome: A refusal text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="type">The order type.</param>
    private static string? TypeRefusal(MatchUnit unit, StandingOrderType type) =>
        unit.Type == UnitType.Air && type is StandingOrderType.March or StandingOrderType.Pursue or StandingOrderType.Patrol
            ? StandingOrderMessages.AirCannot(type)
            : unit.Type == UnitType.Missile && type != StandingOrderType.HoldFire ? StandingOrderMessages.MissileCannot(type) : null;

    /// <summary>Checks the waypoints of a patrol.</summary>
    /// <remarks>
    /// <para>Purpose: There must be two, each on the map and on ground the unit can stand on.</para>
    /// <para>When to use: When a patrol is assigned.</para>
    /// <para>Expected outcome: A refusal text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="request">The request.</param>
    private static string? PatrolRefusal(GameMap map, MatchUnit unit, StandingOrderRequest request)
    {
        if ((request.WaypointCount ?? request.Waypoints.Length) < 2)
        {
            return StandingOrderMessages.PatrolNeedsTwoWaypoints;
        }

        var ground = new MovementGround(map, ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty);
        for (int index = 0; index < request.Waypoints.Length; index++)
        {
            HexCell waypoint = request.Waypoints[index];
            if (!map.Hexes.ContainsKey(waypoint))
            {
                return StandingOrderMessages.WaypointOffMap(index + 1);
            }

            if (!(unit.Type == UnitType.Naval ? NavalMovement.IsOpen(ground, waypoint) : LandMovement.CanOccupy(ground, waypoint)))
            {
                return StandingOrderMessages.WaypointImpassable(index + 1, unit.Type);
            }
        }

        if (request.UnplacedWaypoint is { } unplaced)
        {
            return StandingOrderMessages.WaypointNotAPlace(unplaced + 1);
        }

        return null;
    }

    /// <summary>Checks the target of a pursuit.</summary>
    /// <remarks>
    /// <para>Purpose: The target must be a unit of another owner that the owner can see. A unit that is hidden, that is the owner's own or that does not exist gets the same text.</para>
    /// <para>When to use: When a pursuit is assigned.</para>
    /// <para>Expected outcome: A refusal text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="routes">The owner's routes.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="request">The request.</param>
    private static string? PursueRefusal(OrderRoutes routes, Owner owner, StandingOrderRequest request)
    {
        if (request.TargetUnit is not { } target)
        {
            return StandingOrderMessages.PursueNeedsTarget;
        }

        return routes.Find(target) is { } found && found.Owner != owner ? null : StandingOrderMessages.TargetNotFound(target);
    }

    /// <summary>Checks the post of a defend order.</summary>
    /// <remarks>
    /// <para>Purpose: The post must be on the map, and the unit must be able to route to it.</para>
    /// <para>When to use: When a defend order with a post is assigned.</para>
    /// <para>Expected outcome: A refusal text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="routes">The owner's routes.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="request">The request.</param>
    private static string? DefendRefusal(GameMap map, OrderRoutes routes, MatchUnit unit, StandingOrderRequest request)
    {
        if (request.Target is not { } post)
        {
            return null;
        }

        if (!map.Hexes.ContainsKey(post))
        {
            return StandingOrderMessages.DefendOffMap;
        }

        // Air units hold station and a land unit aboard a carrier holds until it lands, so neither ever walks back (defendPostRouteProblem).
        if (unit.Type == UnitType.Air || unit.Cell == post || unit.Carrier is not null && unit.Type is UnitType.Infantry or UnitType.Armor)
        {
            return null;
        }

        return routes.Plan(unit, post, false).Problem is { } problem ? StandingOrderMessages.PostOutOfReach(problem) : null;
    }

    /// <summary>Makes the order and puts it in the state.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the status and the route that the order type calls for. A march to the unit's own hex only removes the unit's order.</para>
    /// <para>When to use: When every check has passed.</para>
    /// <para>Expected outcome: The new state, or a refusal when a route cannot be planned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="parts">The unit, the request and the owner's routes.</param>
    private static StateChange Build(GameMap map, MatchState state, Owner owner, (MatchUnit Unit, StandingOrderRequest Request, OrderRoutes Routes) parts)
    {
        (MatchUnit unit, StandingOrderRequest request, OrderRoutes routes) = parts;
        bool avoids = request.Type switch
        {
            StandingOrderType.March => request.AvoidsEnemies ?? AvoidsEnemiesByDefault(owner, state),
            StandingOrderType.Pursue => true,
            _ => false,
        };
        var order = new StandingOrder
        {
            Unit = unit.Id,
            Owner = owner,
            Type = request.Type,
            Status = request.Type switch
            {
                StandingOrderType.Patrol => StandingOrderStatus.Patrolling,
                StandingOrderType.HoldFire => StandingOrderStatus.Holding,
                StandingOrderType.Defend when unit.Type == UnitType.Air || request.Target is null || request.Target == unit.Cell => StandingOrderStatus.Holding,
                _ => StandingOrderStatus.EnRoute,
            },
            Origin = unit.Cell,
            CreatedTurn = state.TurnNumber,
            Target = request.Type == StandingOrderType.Defend ? request.Target ?? unit.Cell : request.Type == StandingOrderType.March ? request.Target : null,
            TargetUnit = request.Type == StandingOrderType.Pursue ? request.TargetUnit : null,
            MaxDistance = request.Type == StandingOrderType.Pursue ? request.MaxDistance : null,
            AvoidsEnemies = avoids,
            EngagesEnRoute = request.Type == StandingOrderType.March && request.EngagesEnRoute == true,
            Waypoints = request.Type == StandingOrderType.Patrol ? request.Waypoints : [],
            WaypointIndex = 0,
            TurnEnds = [],
            TurnsRemaining = 0,
            NextMove = null,
        };
        if (request.Type == StandingOrderType.March)
        {
            return request.Target is { } destination
                ? Route(map, state, (unit, order, routes), unit.Cell == destination, destination)
                : StateChange.Refused(StandingOrderMessages.MarchNeedsDestination);
        }

        if (request.Type == StandingOrderType.Pursue)
        {
            return request.TargetUnit is { } pursued && routes.Find(pursued) is { } target
                ? Route(map, state, (unit, order, routes), false, target.Cell)
                : StateChange.Refused(StandingOrderMessages.PursueNeedsTarget);
        }

        return StateChange.Applied(state with { StandingOrders = state.StandingOrders.SetItem(unit.Id, order) });
    }

    /// <summary>Plans the route of a march or a pursuit and stores the order.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses with the planner's text when no route exists. A march that is already at its destination removes the unit's order.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The new state, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="parts">The unit, the order and the owner's routes.</param>
    /// <param name="arrived">Whether the unit is already at the destination of a march.</param>
    /// <param name="goal">Where to route to: a march's destination or the hex of a pursued unit.</param>
    private static StateChange Route(GameMap map, MatchState state, (MatchUnit Unit, StandingOrder Order, OrderRoutes Routes) parts, bool arrived, HexCell goal)
    {
        (MatchUnit unit, StandingOrder order, OrderRoutes routes) = parts;
        if (!map.Hexes.ContainsKey(goal))
        {
            return StateChange.Refused(StandingOrderMessages.MarchOffMap);
        }

        if (arrived)
        {
            return StateChange.Applied(state with { StandingOrders = state.StandingOrders.Remove(unit.Id) });
        }

        RouteResult result = routes.Plan(unit, goal, order.AvoidsEnemies);
        return result.Route is { } route
            ? StateChange.Applied(state with { StandingOrders = state.StandingOrders.SetItem(unit.Id, OrderRoutes.WithRoute(order, route, route.Turns)) })
            : StateChange.Refused(result.Problem ?? string.Empty);
    }
}
