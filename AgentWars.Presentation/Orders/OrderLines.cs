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
    /// <para>Purpose: A march runs from the unit through the rest of its waypoints. The part up to the first turn's end is solid and the rest dashed, and the arrowhead sits at the end.</para>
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
        List<HexCell> path = [from];
        int start = Math.Clamp(order.WaypointIndex, 0, order.Waypoints.Length);
        foreach (HexCell cell in order.Waypoints.Skip(start))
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

        int solid = order.TurnEnds.IsDefaultOrEmpty ? path.Count - 1 : Math.Max(path.IndexOf(order.TurnEnds[0]), 1);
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
}
