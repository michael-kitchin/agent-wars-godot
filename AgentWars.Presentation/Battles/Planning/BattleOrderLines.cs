using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>The lines the map draws for the drafts of a battle.</summary>
/// <remarks>
/// <para>Purpose: Gives the same line specs as the world map, so one drawing layer serves both: a solid march for this beat, a dashed one for the beats after it, and shots, strikes, drops and ferries.</para>
/// <para>When to use: Every time the drafts or the selection of a battle change.</para>
/// <para>Expected outcome: One march route for each origin stack, and one line for each other order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleOrderLines
{
    /// <summary>Gives the lines of every draft.</summary>
    /// <param name="planning">The battle as the rules see it.</param>
    /// <param name="drafts">The drafts.</param>
    public static ImmutableArray<OrderLineSpec> Of(BattlePlanning planning, BattleDrafts drafts)
    {
        ArgumentNullException.ThrowIfNull(planning);
        ArgumentNullException.ThrowIfNull(drafts);
        ImmutableArray<OrderLineSpec>.Builder lines = ImmutableArray.CreateBuilder<OrderLineSpec>();
        lines.AddRange(Marches(planning, drafts.Moves, preview: false).Lines);
        void Add(OrderLineStyle style, SubUnitId unit, HexCell target, bool flows = false)
        {
            if (planning.Find(unit) is { } row && row.Cell != target)
            {
                lines.Add(new OrderLineSpec(style, [row.Cell, target], true, Flows: flows, Arcs: style != OrderLineStyle.AttackSolid));
            }
        }

        foreach (BeatFerry order in drafts.Ferries)
        {
            Add(OrderLineStyle.MovementSolid, order.Unit, order.Destination, flows: true);
        }

        foreach (BeatFire order in drafts.Ranged)
        {
            Add(OrderLineStyle.AttackSolid, order.Unit, order.Target);
        }

        foreach (BeatStrike order in drafts.Strikes)
        {
            Add(OrderLineStyle.AttackDashed, order.Unit, order.Target);
        }

        foreach (BeatDrop order in drafts.Drops)
        {
            Add(OrderLineStyle.AttackDashed, order.Unit, order.Target);
        }

        return lines.ToImmutable();
    }

    /// <summary>Gives the march routes of some moves, one for each origin stack.</summary>
    /// <remarks>
    /// <para>Purpose: Plans the moves as Ready would. The way to the first stop is solid. The rest, when a march needs more beats, is dashed and straight, because the core keeps no more of the way.</para>
    /// <para>Expected outcome: The refusal text and no lines when a move is illegal.</para>
    /// </remarks>
    /// <param name="planning">The battle.</param>
    /// <param name="moves">The moves.</param>
    /// <param name="preview">Whether the lines are a hover preview.</param>
    public static (ImmutableArray<OrderLineSpec> Lines, string? Failure) Marches(BattlePlanning planning, IReadOnlyList<BeatMove> moves, bool preview)
    {
        ArgumentNullException.ThrowIfNull(planning);
        ArgumentNullException.ThrowIfNull(moves);
        HumanMarchPlan plan = HumanMarches.Plan(planning.Context, planning.Cache, planning.Player, moves);
        if (plan.Failure is { } failure)
        {
            return ([], failure);
        }

        Dictionary<SubUnitId, BeatMove> ordered = moves.ToDictionary(move => move.Unit);
        HashSet<SubUnitId> later = [.. plan.Continuations.Select(move => move.Unit)];
        List<OrderLineSpec> lines = [];
        foreach (IGrouping<HexCell, MarchLeg> origin in plan.Legs.GroupBy(leg => leg.From))
        {
            MarchLeg longest = origin.OrderByDescending(leg => leg.Path?.Length ?? 2).First();
            ImmutableArray<HexCell> way = longest.Path is { Length: >= 2 } path ? path : [longest.From, longest.Stop];
            bool goesOn = later.Contains(longest.Unit) && ordered[longest.Unit].To != longest.Stop;
            lines.Add(new OrderLineSpec(OrderLineStyle.MovementSolid, way, !goesOn, preview, Flows: !preview));
            if (goesOn)
            {
                lines.Add(new OrderLineSpec(OrderLineStyle.MovementDashed, [longest.Stop, ordered[longest.Unit].To], true, preview, Flows: !preview));
            }
        }

        return ([.. lines], null);
    }
}
