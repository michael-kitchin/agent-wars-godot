using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Orders;

/// <summary>Works out the hover route of a whole selection.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's hover route preview. Every selected unit is tried against the hovered hex as a double-click would try it. When all can take the order, one route is drawn for each hex that selected units stand on (every unit's own route when land and naval units are mixed), and the stack that moves least in a turn sets where the solid part ends. When any cannot, nothing is drawn and the hovered hex gets an X. Missiles, which cannot move, show nothing.</para>
/// <para>When to use: Whenever the pointer enters a hex with units selected and no aim on.</para>
/// <para>Expected outcome: A <see cref="HoverRoute"/>. The rules are the ones that the double-click uses, so the preview never promises an order that the host would refuse.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HoverRoutes
{
    /// <summary>Builds the route of a selection to a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the reference's grouping to the lines that the order rules give.</para>
    /// <para>When to use: When the hovered hex or the selection changes while planning.</para>
    /// <para>Expected outcome: Lines for a possible order, an invalid hex for an impossible one, and nothing when the selection is empty, holds a missile, is not on the planning state, or is all on the hovered hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state of the seat.</param>
    /// <param name="seat">The seat that plans.</param>
    /// <param name="selection">The selected units.</param>
    /// <param name="hover">The hovered hex.</param>
    public static HoverRoute For(GameMap map, MatchState state, SeatId seat, ImmutableArray<UnitId> selection, HexCell hover)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        if (selection.IsDefaultOrEmpty || selection.Any(unit => unit.Type == UnitType.Missile))
        {
            return HoverRoute.None;
        }

        MatchUnit?[] units = [.. selection.Select(id => state.Units.FirstOrDefault(candidate => candidate.Id == id))];
        if (units.Any(unit => unit is null) || units.All(unit => unit!.Cell == hover))
        {
            return HoverRoute.None;
        }

        bool anyAir = selection.Any(unit => unit.Type == UnitType.Air);
        if (anyAir && selection.Any(unit => unit.Type != UnitType.Air))
        {
            return Invalid(hover, OrderPlanner.MixedAirRefusal);
        }

        List<(MatchUnit Unit, ImmutableArray<OrderLineSpec> Lines)> routes = [];
        foreach (MatchUnit unit in units.OfType<MatchUnit>())
        {
            (ImmutableArray<OrderLineSpec>? lines, string? refusal) = anyAir ? Ferry(map, state, seat, unit, hover) : March(map, state, seat, unit, hover);
            if (lines is null)
            {
                return Invalid(hover, refusal);
            }

            routes.Add((unit, lines.Value));
        }

        bool mixedLandAndNaval = selection.Any(unit => unit.Type == UnitType.Naval) && selection.Any(unit => unit.Type is UnitType.Infantry or UnitType.Armor);
        IEnumerable<ImmutableArray<OrderLineSpec>> drawn = mixedLandAndNaval
            ? routes.Select(route => route.Lines)
            : routes.GroupBy(route => route.Unit.Cell).Select(group => group.OrderBy(route => SolidLength(route.Lines)).First().Lines);
        ImmutableArray<HexCell> armorHexes = [.. routes.Where(route => route.Unit.Type == UnitType.Armor).SelectMany(route => route.Lines.SelectMany(line => line.Hexes).Where(cell => cell != route.Unit.Cell)).Distinct()];
        return new HoverRoute([.. drawn.SelectMany(lines => lines)], null) { ArmorHexes = armorHexes };
    }

    /// <summary>Gives the number of hexes that a route covers in its first turn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference caps the solid part at the slowest selected unit of a stack, so the route with the shortest solid part stands for the stack.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: The length of the solid line when the route is cut into a solid and a dashed line, or int.MaxValue when it fits in one turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The route's lines.</param>
    private static int SolidLength(ImmutableArray<OrderLineSpec> lines) => lines.Length > 1 ? lines[0].Hexes.Length : int.MaxValue;

    /// <summary>Wraps the invalid hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the X for an order that cannot be given.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: A route with no lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hover">The hovered hex.</param>
    private static HoverRoute Invalid(HexCell hover, string? refusal) => new([], hover) { Refusal = refusal };

    /// <summary>Tries a march for one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the same assignment as a double-click, so the preview and the order agree.</para>
    /// <para>When to use: By <see cref="For"/> for land and naval units.</para>
    /// <para>Expected outcome: The unit's preview lines, an empty list for a unit that already stands on the hex, or null when the order is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="hover">The hovered hex.</param>
    private static (ImmutableArray<OrderLineSpec>? Lines, string? Refusal) March(GameMap map, MatchState state, SeatId seat, MatchUnit unit, HexCell hover)
    {
        StateChange change = StandingOrderAssignment.Assign(map, state, Owner.Of(seat), new StandingOrderRequest(unit.Id, StandingOrderType.March) { Target = hover });
        if (change.State is not { } after)
        {
            return (null, change.Refusal);
        }

        return (after.StandingOrders.TryGetValue(unit.Id, out StandingOrder? order) ? OrderLines.March(unit.Cell, order, preview: true) : [], null);
    }

    /// <summary>Tries a ferry for one air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Air routes are a straight solid line with an arrow. A unit that is already based at the destination draws nothing and does not make the order invalid.</para>
    /// <para>When to use: By <see cref="For"/> when the selection is air units.</para>
    /// <para>Expected outcome: The line, an empty list for a unit that is already there, or null when the order is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="hover">The hovered hex.</param>
    private static (ImmutableArray<OrderLineSpec>? Lines, string? Refusal) Ferry(GameMap map, MatchState state, SeatId seat, MatchUnit unit, HexCell hover)
    {
        string? problem = AirRules.Check(map, state, seat, new FerryOrder(unit.Id, hover));
        if (problem is null)
        {
            return ([new OrderLineSpec(OrderLineStyle.MovementSolid, [unit.Cell, hover], true, true, Arcs: true)], null);
        }

        return string.Equals(problem, FerryRoutes.AlreadyBased, StringComparison.Ordinal) ? ([], null) : (null, problem);
    }
}
