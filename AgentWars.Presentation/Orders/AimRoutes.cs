using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Orders;

/// <summary>Works out the line that an aim draws while the pointer rests on a hex.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's hover preview of a ranged attack, an air strike, an air drop and a missile launch. Every selected unit is tried against the hovered hex as the double-click would try it. When all can take the order, one crimson arrow runs from each hex that selected units stand on to the target, drawn as a queued order of that kind is: solid, dashed or dotted. When any cannot, nothing is drawn and the hovered hex gets an X. A hex that is the target of its own stack draws no arrow.</para>
/// <para>When to use: Whenever the pointer enters a hex with units selected and an aim on.</para>
/// <para>Expected outcome: A <see cref="HoverRoute"/>. The rules are the planner's, so the preview never promises an order that the double-click would refuse.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AimRoutes
{
    /// <summary>Builds the aim's line for a selection and a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the planner about the whole selection and turns its answer into preview lines.</para>
    /// <para>When to use: When the hovered hex, the selection or the aim changes.</para>
    /// <para>Expected outcome: Arrows for a legal order, an invalid hex with the reason for a refused one, and nothing when the selection is empty or no aim is on.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state of the seat.</param>
    /// <param name="seat">The seat that plans.</param>
    /// <param name="request">The selection, the hovered hex and the aim.</param>
    public static HoverRoute For(GameMap map, MatchState state, SeatId seat, PlanRequest request)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(request);
        if (request.Mode == AimMode.None || request.Selection.IsDefaultOrEmpty)
        {
            return HoverRoute.None;
        }

        OrderPlan plan = new OrderPlanner(map, state, seat).Plan(OrderDrafts.Empty, request);
        if (plan.Kind == PlanKind.Refused)
        {
            return new HoverRoute([], request.Target) { Refusal = plan.Refusal };
        }

        if (plan.Drafts is not { } drafts)
        {
            return HoverRoute.None;
        }

        Dictionary<UnitId, HexCell> cells = state.Units.ToDictionary(unit => unit.Id, unit => unit.Cell);
        IEnumerable<(UnitId Unit, HexCell Target)> orders = request.Mode switch
        {
            AimMode.Ranged => drafts.RangedAttacks.Select(order => (order.Unit, order.Target)),
            AimMode.Strike => drafts.AirStrikes.Select(order => (order.Unit, order.Target)),
            AimMode.Drop => drafts.AirDrops.Select(order => (order.Unit, order.Target)),
            _ => drafts.MissileLaunches.Select(order => (order.Unit, order.Target)),
        };
        return new HoverRoute(Arrows(request.Mode, orders.Where(order => cells.ContainsKey(order.Unit)).Select(order => (cells[order.Unit], order.Target))), null);
    }

    /// <summary>Makes one arrow for each hex that the shooters stand on.</summary>
    /// <remarks>
    /// <para>Purpose: Shooters that stand together share one arrow, as in the reference, and a shooter on the target's hex has none.</para>
    /// <para>When to use: By the strategic and the battle aim.</para>
    /// <para>Expected outcome: The arrows in the order of their first shooter, each with the stroke and the arc of a queued order of the aim's kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The aim.</param>
    /// <param name="shots">The origin and the target of each shooter.</param>
    public static ImmutableArray<OrderLineSpec> Arrows(AimMode mode, IEnumerable<(HexCell From, HexCell Target)> shots)
    {
        ArgumentNullException.ThrowIfNull(shots);
        (OrderLineStyle style, bool arcs) = mode switch
        {
            AimMode.Ranged => (OrderLineStyle.AttackSolid, false),
            AimMode.Launch => (OrderLineStyle.AttackDotted, true),
            _ => (OrderLineStyle.AttackDashed, true),
        };
        return
        [
            .. shots.Where(shot => shot.From != shot.Target)
                .DistinctBy(shot => shot.From)
                .Select(shot => new OrderLineSpec(style, [shot.From, shot.Target], true, true, Arcs: arcs)),
        ];
    }
}
