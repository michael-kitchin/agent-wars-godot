using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Air;

/// <summary>The air drops of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalAirDrop.ts</c>. An air unit with infantry aboard drops all of it on a cell of the battle that is not its own, not fortified for the other side and not ground that infantry cannot enter. Every enemy there that can fire at air may shoot the drop down, each with a die from 1 to 20 against its hit number.</para>
/// <para>When to use: In the air phase, after the strikes and before ranged fire, and when a human or an AI checks a drop order.</para>
/// <para>Expected outcome: The reference's refusal texts, and a result that keeps the order of its ledgers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleAirDrops
{
    /// <summary>The refusal for a cell that the drop's infantry cannot enter.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>TACTICAL_DESTINATION_BLOCKS_ENTRY_REASON</c>.</para>
    /// <para>When to use: In the target check of a drop.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BlocksEntry = "This unit cannot enter that terrain.";

    /// <summary>The refusal for an air unit with no infantry aboard.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentence.</para>
    /// <para>When to use: In the drop check.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NeedsInfantry = "Air drop needs infantry aboard.";

    /// <summary>Gives the reason that a cell cannot take a drop from an air unit, or none.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalAirDropTargetRefusal</c>.</para>
    /// <para>When to use: Before a drop order is accepted and when it is played.</para>
    /// <para>Expected outcome: The first reason in the reference's order: outside the battle, the air unit's own cell, a cell fortified by another side, ground that infantry cannot enter.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="owner">The air unit's owner.</param>
    /// <param name="origin">The air unit's cell.</param>
    /// <param name="target">The cell to drop on.</param>
    public static string? TargetRefusal(BattleContext context, Owner owner, HexCell origin, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Checking the target of an air drop from {0}", origin);
        if (!context.Cells.Contains(target))
        {
            return "Target is outside the tactical battle.";
        }

        if (target == origin)
        {
            return "Air drop cannot target the air unit's own hex.";
        }

        if (MarchSet.BlockedByFortification(context.Battle, target, owner))
        {
            return FerryAirportRules.FortifiedCellBlocked;
        }

        return MovementEffects.Blocks(UnitType.Infantry, MovementEffects.InputOf(context.Terrain, target), false) ? BlocksEntry : null;
    }

    /// <summary>Gives the reason that an air unit cannot drop on a cell, or none.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalAirDropRefusal</c>.</para>
    /// <para>When to use: Before a drop order is accepted and when it is played.</para>
    /// <para>Expected outcome: Unknown unit, not an air unit, no infantry aboard, or the target's reason.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="unit">The air sub-unit.</param>
    /// <param name="target">The cell to drop on.</param>
    public static string? Refusal(BattleContext context, SubUnitId unit, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Find(unit) is not { } air)
        {
            return "Unknown unit";
        }

        if (air.Type != UnitType.Air)
        {
            return "Only air units can air drop";
        }

        if (!context.Battle.SubUnits.Any(row => row.Type == UnitType.Infantry && row.EmbarkedOn == unit))
        {
            return NeedsInfantry;
        }

        return TargetRefusal(context, air.Owner, air.Cell, target);
    }

    /// <summary>Checks a group of drop orders from one side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>validateTacticalAirDropGroup</c>.</para>
    /// <para>When to use: When a human gives a drop order to selected air units.</para>
    /// <para>Expected outcome: Valid, or the first reason. Repeated ids count once.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="units">The selected air sub-units.</param>
    /// <param name="target">The cell to drop on.</param>
    /// <param name="allowed">The side that gives the order.</param>
    public static BattleCheck ValidateGroup(BattleContext context, IEnumerable<SubUnitId> units, HexCell target, Owner allowed)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(units);
        GameLog.Debug("Checking a drop group of a battle for {0}", allowed);
        List<SubUnitId> unique = [.. units.Distinct()];
        if (unique.Count == 0)
        {
            return BattleCheck.Invalid("No selected units for air drop");
        }

        foreach (SubUnitId id in unique)
        {
            if (context.Find(id) is not { } unit || unit.Owner != allowed)
            {
                return BattleCheck.Invalid("That unit is not yours.");
            }

            if (Refusal(context, id, target) is { } reason)
            {
                return BattleCheck.Invalid(reason);
            }
        }

        return BattleCheck.Valid;
    }

    /// <summary>Drops the ferry orders of air units that drop in the same beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>withoutFerryForDroppedUnits</c>. An air unit that drops does not also ferry, unless it strikes in the same beat.</para>
    /// <para>When to use: Before the ferry phase of a beat.</para>
    /// <para>Expected outcome: The ferry orders in their order, without those of the dropping units.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="ferries">The ferry orders.</param>
    /// <param name="drops">The drop orders.</param>
    /// <param name="striking">The air units that strike in the beat.</param>
    public static ImmutableArray<BeatFerry> WithoutFerryForDroppedUnits(ImmutableArray<BeatFerry> ferries, ImmutableArray<BeatDrop> drops, IReadOnlySet<SubUnitId> striking)
    {
        ArgumentNullException.ThrowIfNull(striking);
        if (ferries.IsDefaultOrEmpty)
        {
            return ferries;
        }

        HashSet<SubUnitId> dropping = [.. (drops.IsDefault ? [] : drops).Where(order => !striking.Contains(order.Unit)).Select(order => order.Unit)];
        return dropping.Count == 0 ? ferries : [.. ferries.Where(order => !dropping.Contains(order.Unit))];
    }

    /// <summary>Plays the drop orders of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>resolveTacticalAirDrops</c>. Each drop is checked again against the units as they stand, skipped when its air unit strikes or was lost, and shot at by every enemy on the target cell that can fire at air, one die each until the air unit is destroyed.</para>
    /// <para>When to use: After the strikes of the beat, with the live sub-units.</para>
    /// <para>Expected outcome: A shot-down air unit and its infantry are removed. Otherwise every infantry sub-unit aboard lands on the target and the air unit stays.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle, with the live sub-units.</param>
    /// <param name="orders">The drop orders in order.</param>
    /// <param name="striking">The air units that strike in the beat.</param>
    /// <param name="dice">The beat's air dice.</param>
    /// <param name="hits">The ledger of the steps lost.</param>
    public static AirDropResult Resolve(BattleContext context, IEnumerable<BeatDrop> orders, IReadOnlySet<SubUnitId> striking, BattleDice dice, SubUnitHits hits)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(striking);
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(hits);
        GameLog.Debug("Playing the air drops of a battle, {0} striking", striking.Count);
        ImmutableArray<SubUnit> units = context.Battle.SubUnits;
        List<SubUnit> removed = [];
        List<AirDropMove> moves = [];
        List<BattleKill> kills = [];
        foreach (BeatDrop order in orders)
        {
            if (striking.Contains(order.Unit) || removed.Any(row => row.Id == order.Unit))
            {
                continue;
            }

            BattleContext now = context with { Battle = context.Battle with { SubUnits = units } };
            if (Refusal(now, order.Unit, order.Target) is not null || now.Find(order.Unit) is not { } attacker)
            {
                continue;
            }

            if (ShotDown(now, attacker, order.Target, (dice, hits), kills) is { Length: > 0 } lost)
            {
                removed.AddRange(lost.Select(id => units.First(row => row.Id == id)));
                units = [.. units.Where(row => !lost.Contains(row.Id))];
                moves.Add(new AirDropMove(attacker.Id, attacker.Owner, attacker.Cell, order.Target, false, []));
                continue;
            }

            ImmutableArray<SubUnitId> infantry = [.. units.Where(row => row.Type == UnitType.Infantry && row.EmbarkedOn == attacker.Id).Select(row => row.Id).Order()];
            if (infantry.IsEmpty)
            {
                continue;
            }

            units = [.. units.Select(row => infantry.Contains(row.Id) ? row with { Cell = order.Target, EmbarkedOn = null } : row)];
            moves.Add(new AirDropMove(attacker.Id, attacker.Owner, attacker.Cell, order.Target, true, infantry));
        }

        return new AirDropResult(units, [.. removed], [.. moves], [.. kills]);
    }

    /// <summary>Finds out whether anti-air fire shoots a drop down.</summary>
    /// <remarks>
    /// <para>Purpose: One die for each enemy on the target that can fire at air, until the aircraft is destroyed. Each success costs it one hit.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The air unit and its cargo when shot down, and none otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<SubUnitId> ShotDown(BattleContext now, SubUnit attacker, HexCell target, (BattleDice Dice, SubUnitHits Hits) roll, List<BattleKill> kills)
    {
        (BattleDice dice, SubUnitHits hits) = roll;
        IReadOnlyList<SubUnit> live = now.Battle.SubUnits;
        IEnumerable<SubUnit> defenders = live.Where(row => row.Cell == target && row.Owner != attacker.Owner && (!EnterCosts.IsLand(row.Type) || !ReturnFire.IsEmbarkedLandExcluded(now.Terrain, live, row)));
        foreach (SubUnit defender in defenders.Where(row => BattleRanges.HasRangedBaseline(row.Type)))
        {
            if (!dice.Roll(DieRollKind.AntiAir, defender.Owner, defender.Type, target, BattleHitNumbers.Ranged(now, defender)))
            {
                continue;
            }

            if (!hits.Hit(attacker, attacker.Cell))
            {
                continue;
            }

            var casualties = new AirCasualties();
            casualties.MarkByReturnFire(live, attacker.Id, [defender.Id]);
            kills.AddRange(casualties.ByReturnFire);
            return [.. casualties.ToRemove];
        }

        return [];
    }
}
