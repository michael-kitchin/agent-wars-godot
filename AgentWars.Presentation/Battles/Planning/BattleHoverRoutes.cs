using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>The route from the selected units to the pointer's cell.</summary>
/// <remarks>
/// <para>Purpose: Shows a preview of the march or ferry that a double-click would plan, or a crossed hex with the reason when it would be refused.</para>
/// <para>When to use: When the pointer moves over a hex of the battle with units selected and no aim on.</para>
/// <para>Expected outcome: A <see cref="HoverRoute"/>, empty when there is nothing to show.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleHoverRoutes
{
    /// <summary>Gives the route for the selection and the hovered cell.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="drafts">The drafts so far.</param>
    /// <param name="selection">The selected stand-in ids.</param>
    /// <param name="hover">The hovered cell.</param>
    public static HoverRoute Of(BattlePlanning planning, BattleDrafts drafts, ImmutableArray<UnitId> selection, HexCell hover)
    {
        ArgumentNullException.ThrowIfNull(planning);
        ArgumentNullException.ThrowIfNull(drafts);
        if (selection.IsDefaultOrEmpty || !planning.Context.Area.Contains(hover))
        {
            return HoverRoute.None;
        }

        SubUnit[] units = [.. selection.Select(planning.Find).OfType<SubUnit>().Where(unit => unit.Owner == planning.Player)];
        if (units.Length == 0 || units.Any(unit => unit.Type == UnitType.Missile) || units.All(unit => unit.Cell == hover))
        {
            return HoverRoute.None;
        }

        bool anyAir = units.Any(unit => unit.Type == UnitType.Air);
        if (anyAir && units.Any(unit => unit.Type != UnitType.Air))
        {
            return Invalid(hover, BattleOrderTexts.MixedAir);
        }

        if (anyAir)
        {
            SubUnit[] moving = [.. units.Where(unit => unit.Cell != hover)];
            BattleCheck check = FerryAirportRules.ValidateGroup(planning.Battle, planning.Context.Cells, moving.Select(unit => unit.Id), hover, planning.Player);
            return check.IsValid
                ? new HoverRoute([.. moving.Select(unit => new OrderLineSpec(OrderLineStyle.MovementSolid, [unit.Cell, hover], true, true, Arcs: true))], null)
                : Invalid(hover, check.Reason);
        }

        BattleDrafts trial = units.Aggregate(drafts, (so, unit) => so.With(new BeatMove(unit.Id, hover)));
        (ImmutableArray<OrderLineSpec> lines, string? failure) = BattleOrderLines.Marches(planning, trial.Moves.Where(move => units.Any(unit => unit.Id == move.Unit)).ToList(), preview: true);
        if (failure is not null)
        {
            return Invalid(hover, failure);
        }

        ImmutableArray<HexCell> armor = [.. units.Where(unit => unit.Type == UnitType.Armor).Select(unit => unit.Cell).Distinct()];
        return new HoverRoute(lines, null) { ArmorHexes = armor };
    }

    /// <summary>Makes a refused route.</summary>
    /// <param name="hover">The hovered cell.</param>
    /// <param name="refusal">The reason.</param>
    private static HoverRoute Invalid(HexCell hover, string? refusal) => new([], hover) { Refusal = refusal };
}
