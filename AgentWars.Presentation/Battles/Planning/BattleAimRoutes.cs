using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>Works out the line that an aim draws in a battle while the pointer rests on a cell.</summary>
/// <remarks>
/// <para>Purpose: Gives a battle the same preview as the world map: one crimson arrow from each cell that the selected units stand on to the target when every unit can take the order, and an X with the reason when any cannot.</para>
/// <para>When to use: When the pointer moves over a cell of the battle with units selected and an aim on.</para>
/// <para>Expected outcome: A <see cref="HoverRoute"/>, empty when there is nothing to show, for instance outside the battle's footprint.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleAimRoutes
{
    /// <summary>Gives the aim's line for the selection and the hovered cell.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="request">The selection, the hovered cell and the aim.</param>
    public static HoverRoute For(BattlePlanning planning, PlanRequest request)
    {
        ArgumentNullException.ThrowIfNull(planning);
        ArgumentNullException.ThrowIfNull(request);
        if (request.Mode == AimMode.None)
        {
            return HoverRoute.None;
        }

        BattlePlanResult plan = BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, request);
        if (plan.Kind == PlanKind.Refused)
        {
            return new HoverRoute([], request.Target) { Refusal = plan.Refusal };
        }

        if (plan.Drafts is not { } drafts)
        {
            return HoverRoute.None;
        }

        IEnumerable<(SubUnitId Unit, HexCell Target)> orders = request.Mode switch
        {
            AimMode.Ranged => drafts.Ranged.Select(order => (order.Unit, order.Target)),
            AimMode.Strike => drafts.Strikes.Select(order => (order.Unit, order.Target)),
            _ => drafts.Drops.Select(order => (order.Unit, order.Target)),
        };
        ImmutableArray<OrderLineSpec> arrows = AimRoutes.Arrows(request.Mode, orders.Select(order => (Unit: planning.Find(order.Unit), order.Target)).Where(shot => shot.Unit is not null).Select(shot => (shot.Unit!.Cell, shot.Target)));
        return new HoverRoute(arrows, null);
    }
}
