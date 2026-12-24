using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Orders;

/// <summary>Works out the lines that the map draws for this seat's orders.</summary>
/// <remarks>
/// <para>Purpose: Turns standing orders and drafts into <see cref="OrderLineSpec"/> values: a march is solid to where this turn ends and dashed beyond, a ferry is solid, a ranged attack is crimson and solid, a strike dashed and a launch dotted. An air drop is drawn as a strike. Only the seat's own orders appear.</para>
/// <para>When to use: When a view arrives or the drafts change, never on every frame.</para>
/// <para>Expected outcome: Plain lists. A ferry joins the unit and its destination directly, because the planner does not keep the stored airport path.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrderLines
{
    /// <summary>Lists the lines of the standing marches and the drafts.</summary>
    /// <remarks>
    /// <para>Purpose: The lines of every order this seat has given this turn.</para>
    /// <para>When to use: After each view and each change of the drafts.</para>
    /// <para>Expected outcome: Marches first, then ferries, ranged attacks, strikes, drops and launches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="drafts">The drafted orders.</param>
    public static ImmutableArray<OrderLineSpec> Of(MatchView view, OrderDrafts drafts)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(drafts);
        Dictionary<UnitId, HexCell> cells = view.Own.Units.ToDictionary(unit => unit.Id, unit => unit.Cell);
        ImmutableArray<OrderLineSpec>.Builder lines = ImmutableArray.CreateBuilder<OrderLineSpec>();
        foreach (StandingOrder order in view.Own.StandingOrders.Where(order => order.Type == StandingOrderType.March && cells.ContainsKey(order.Unit)))
        {
            lines.AddRange(March(cells[order.Unit], order, preview: false));
        }

        void Add(OrderLineStyle style, UnitId unit, HexCell target, bool flows = false, bool arcs = false)
        {
            if (cells.TryGetValue(unit, out HexCell from) && from != target)
            {
                lines.Add(new OrderLineSpec(style, [from, target], true, Flows: flows, Arcs: arcs));
            }
        }

        foreach (FerryOrder order in drafts.Ferries)
        {
            Add(OrderLineStyle.MovementSolid, order.Unit, order.Destination, flows: true, arcs: true);
        }

        foreach (RangedAttack order in drafts.RangedAttacks)
        {
            Add(OrderLineStyle.AttackSolid, order.Unit, order.Target);
        }

        foreach (AirStrike order in drafts.AirStrikes)
        {
            Add(OrderLineStyle.AttackDashed, order.Unit, order.Target, arcs: true);
        }

        foreach (AirDropOrder order in drafts.AirDrops)
        {
            Add(OrderLineStyle.AttackDashed, order.Unit, order.Target, arcs: true);
        }

        foreach (MissileLaunch order in drafts.MissileLaunches)
        {
            Add(OrderLineStyle.AttackDotted, order.Unit, order.Target, arcs: true);
        }

        return lines.ToImmutable();
    }

    /// <summary>Gives the line or lines of one march.</summary>
    /// <remarks>
    /// <para>Purpose: A march runs from the unit along the route it will take, hex by hex, as in the reference, and then through any waypoints the route has not reached. Without a stored route it runs straight through the waypoints. The part up to the first turn's end is solid and the rest dashed, and the arrowhead sits at the end.</para>
    /// <para>When to use: By <see cref="Of"/> for standing orders, and for the hover preview of an order that has not been given.</para>
    /// <para>Expected outcome: One or two lines. None when the order has no path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The hex that the unit stands in.</param>
    /// <param name="order">The standing order, given or only worked out.</param>
    /// <param name="preview">Whether the lines are a hover preview.</param>
    public static ImmutableArray<OrderLineSpec> March(HexCell from, StandingOrder order, bool preview)
    {
        ArgumentNullException.ThrowIfNull(order);
        List<HexCell> path = RouteFrom(from, order);
        int start = Math.Clamp(order.WaypointIndex, 0, order.Waypoints.Length);
        IEnumerable<HexCell> waypoints = order.Waypoints.Skip(start);
        if (path.Count > 1)
        {
            // A patrol's route reaches the next waypoint, and the later ones follow it straight.
            int reached = order.Waypoints.IndexOf(path[^1], start);
            waypoints = reached < 0 ? [] : order.Waypoints.Skip(reached + 1);
        }

        foreach (HexCell cell in waypoints)
        {
            if (cell != path[^1])
            {
                path.Add(cell);
            }
        }

        if (path.Count < 2 && order.Target is { } target && target != from)
        {
            path.Add(target);
        }

        if (path.Count < 2)
        {
            return [];
        }

        // The first turn ends at the first stored turn end that lies ahead on the line.
        int firstEnd = order.TurnEnds.IsDefaultOrEmpty ? -1 : order.TurnEnds.Select(end => path.IndexOf(end, 1)).Where(index => index > 0).DefaultIfEmpty(-1).First();
        int solid = order.TurnEnds.IsDefaultOrEmpty ? path.Count - 1 : Math.Max(firstEnd, 1);
        if (solid >= path.Count - 1)
        {
            return [new OrderLineSpec(OrderLineStyle.MovementSolid, [.. path], true, preview, Flows: !preview)];
        }

        return
        [
            new OrderLineSpec(OrderLineStyle.MovementSolid, [.. path.Take(solid + 1)], false, preview, Flows: !preview),
            new OrderLineSpec(OrderLineStyle.MovementDashed, [.. path.Skip(solid)], true, preview, Flows: !preview),
        ];
    }

    /// <summary>Gives the hexes of the stored route from the unit's hex on.</summary>
    /// <remarks>
    /// <para>Purpose: The route's turns hold every hex that the march crosses, starting where the route began, so the line follows the path the unit will take and not a straight line between its ends.</para>
    /// <para>When to use: By <see cref="March"/>.</para>
    /// <para>Expected outcome: The unit's hex and the route's hexes after it, without repeats in a row. Only the unit's hex when no stored route passes through it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The hex that the unit stands in.</param>
    /// <param name="order">The standing order.</param>
    private static List<HexCell> RouteFrom(HexCell from, StandingOrder order)
    {
        List<HexCell> route = [];
        foreach (HexCell cell in order.RouteSegments.IsDefault ? [] : order.RouteSegments.SelectMany(cells => cells))
        {
            if (route.Count == 0 || cell != route[^1])
            {
                route.Add(cell);
            }
        }

        int here = route.LastIndexOf(from);
        return here < 0 ? [from] : route.GetRange(here, route.Count - here);
    }
}
