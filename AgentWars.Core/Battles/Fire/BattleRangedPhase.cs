using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Fire;

/// <summary>Resolves the ranged engagements of a beat.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>runRangedPhase</c> and <c>resolveOneRangedEngagement</c> as a battle calls them: with the cover of the target cell, return fire that follows the terrain rules, and the fortification soak.</para>
/// <para>When to use: By the air and ranged phase of a beat, for the orders that have an enemy on their target cell.</para>
/// <para>Expected outcome: Attackers of one target and one side fight together. Groups run in the order of target cell and then side text. The dice come in the reference's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleRangedPhase
{
    /// <summary>Fights every group of ranged orders.</summary>
    /// <remarks>
    /// <para>Purpose: The ranged phase of a battle beat.</para>
    /// <para>When to use: After air strikes and drops, with the sub-units as they stand now.</para>
    /// <para>Expected outcome: The units lost and the kills of each ledger. The fortification soak holds the hits it absorbed.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle with the sub-units as they stand, and the live match state.</param>
    /// <param name="orders">The ranged orders to fight.</param>
    /// <param name="roll">The dice of the phase and the fortification soak that spends hits.</param>
    public static RangedOutcome Run(BattleContext context, IReadOnlyList<BeatFire> orders, (BattleDice Dice, FortificationSoak Soak) roll)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(orders);
        GameLog.Debug("Running the ranged phase of battle {0} with {1} orders", context.Battle.Id, orders.Count);
        List<SubUnit> field = [.. context.Battle.SubUnits.Where(unit => !ReturnFire.IsEmbarkedLandExcluded(context.Terrain, context.Battle.SubUnits, unit))];
        List<ShotLine> lines = ShotLines.Direct(orders, field);
        HashSet<SubUnitId> removed = [];
        List<SubUnitId> removedInOrder = [];
        List<BattleKill> byDirect = [];
        List<BattleKill> byReturn = [];
        bool fought = false;
        foreach ((HexCell target, Owner owner, List<SubUnitId> attackerIds) in Groups(context, orders, field))
        {
            List<SubUnit> attackers = [.. attackerIds.Where(id => !removed.Contains(id)).Select(id => field.First(unit => unit.Id == id))];
            List<SubUnit> defenders = [.. field.Where(unit => !removed.Contains(unit.Id) && unit.Cell == target && unit.Owner != owner)];
            if (attackers.Count == 0 || defenders.Count == 0)
            {
                continue;
            }

            fought = true;
            lines.AddRange(ShotLines.ReturnLines(context, target, attackers.Select(unit => unit.Cell).Distinct(), defenders));
            (List<SubUnit> lostDefenders, List<SubUnit> lostAttackers) = Engage(context, (attackers, defenders, target), roll);
            ImmutableArray<SubUnitId> attackerKillers = [.. attackers.Select(unit => unit.Id)];
            ImmutableArray<SubUnitId> defenderKillers = [.. defenders.Select(unit => unit.Id)];
            foreach (SubUnit lost in lostDefenders)
            {
                Lose(lost.Id, removed, removedInOrder);
                byDirect.Add(new BattleKill(lost.Id, attackerKillers));
            }

            foreach (SubUnit lost in lostAttackers)
            {
                Lose(lost.Id, removed, removedInOrder);
                byReturn.Add(new BattleKill(lost.Id, defenderKillers));
            }
        }

        return new RangedOutcome([.. removedInOrder], [.. byDirect], [.. byReturn], fought ? [.. ShotLines.Dedupe(lines)] : []);
    }

    /// <summary>Records one lost sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the loss order and the lookup in step.</para>
    /// <para>When to use: For every sub-unit an engagement removes.</para>
    /// <para>Expected outcome: The id is in both collections once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The lost sub-unit.</param>
    /// <param name="removed">The lookup of lost sub-units.</param>
    /// <param name="inOrder">The losses in order.</param>
    private static void Lose(SubUnitId id, HashSet<SubUnitId> removed, List<SubUnitId> inOrder)
    {
        if (removed.Add(id))
        {
            inOrder.Add(id);
        }
    }

    /// <summary>Groups the orders by target cell and side, in the order the reference fights them.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildRangedEngagementGroups</c>.</para>
    /// <para>When to use: Once per ranged phase.</para>
    /// <para>Expected outcome: Groups sorted by target cell and then by side text, each with its shooters in order of first appearance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle, for the seat texts.</param>
    /// <param name="orders">The ranged orders.</param>
    /// <param name="field">The sub-units that may take part.</param>
    private static IEnumerable<(HexCell Target, Owner Owner, List<SubUnitId> Attackers)> Groups(BattleContext context, IReadOnlyList<BeatFire> orders, List<SubUnit> field)
    {
        List<(HexCell Target, Owner Owner, List<SubUnitId> Attackers)> groups = [];
        foreach (BeatFire order in orders)
        {
            if (field.FirstOrDefault(unit => unit.Id == order.Unit) is not { } unit)
            {
                continue;
            }

            int found = groups.FindIndex(group => group.Target == order.Target && group.Owner == unit.Owner);
            if (found < 0)
            {
                groups.Add((order.Target, unit.Owner, [unit.Id]));
            }
            else if (!groups[found].Attackers.Contains(unit.Id))
            {
                groups[found].Attackers.Add(unit.Id);
            }
        }

        return groups.OrderBy(group => group.Target).ThenBy(group => OwnerTexts.Of(context.State, group.Owner), StringComparer.Ordinal);
    }

    /// <summary>Rolls one engagement and says who is lost.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>resolveOneRangedEngagement</c>: attackers roll, defenders return fire where they may, defenders take the attackers' hits in casualty order, and attackers take the return hits.</para>
    /// <para>When to use: For each group that has attackers and defenders.</para>
    /// <para>Expected outcome: The defenders and the attackers that were lost. A hit on a fortified cell of the controller is spent instead.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with the live state.</param>
    /// <param name="sides">The attackers, the defenders and the defenders' cell.</param>
    /// <param name="roll">The dice and the soak.</param>
    private static (List<SubUnit> Defenders, List<SubUnit> Attackers) Engage(BattleContext context, (List<SubUnit> Attackers, List<SubUnit> Defenders, HexCell Cell) sides, (BattleDice Dice, FortificationSoak Soak) roll)
    {
        (List<SubUnit> attackers, List<SubUnit> defenders, HexCell cell) = sides;
        (BattleDice dice, FortificationSoak soak) = roll;
        int attackerHits = 0;
        foreach (SubUnit unit in attackers.Where(row => CombatValues.RollsInCombat(row.Type)))
        {
            int cover = BattleCover.Of(context.Terrain, cell, unit.Type == UnitType.Air ? TerrainCoverShooter.Air : TerrainCoverShooter.Surface);
            if (dice.Roll(DieRollKind.Ranged, unit.Owner, unit.Type, unit.Cell, BattleHitNumbers.Ranged(context, unit, cover)))
            {
                attackerHits++;
            }
        }

        int defenderHits = 0;
        IEnumerable<HexCell> attackerCells = attackers.Select(unit => unit.Cell).Distinct();
        foreach (SubUnit unit in defenders.Where(row => CombatValues.RollsInCombat(row.Type)))
        {
            if (ReturnFire.CanFireAtAny(context, unit, attackerCells) && dice.Roll(DieRollKind.ReturnFire, unit.Owner, unit.Type, unit.Cell, BattleHitNumbers.Ranged(context, unit)))
            {
                defenderHits++;
            }
        }

        List<SubUnit> ordered = [.. defenders.OrderBy(unit => unit, Casualties)];
        List<SubUnit> lostDefenders = TakeHits(ordered, attackerHits, soak);
        List<SubUnit> lostAttackers = [];
        for (int hit = 0; hit < defenderHits; hit++)
        {
            List<SubUnit> alive = [.. attackers.Where(unit => !lostAttackers.Contains(unit))];
            IGrouping<HexCell, SubUnit>? best = alive.GroupBy(unit => unit.Cell).OrderByDescending(group => group.Count()).ThenBy(group => group.Key).FirstOrDefault();
            if (best is null)
            {
                break;
            }

            SubUnit victim = best.OrderBy(unit => unit, Casualties).First();
            if (!soak.Absorb(victim.Owner, victim.Cell))
            {
                lostAttackers.Add(victim);
            }
        }

        return (lostDefenders, lostAttackers);
    }

    /// <summary>Spends hits on a sorted list, one victim at a time.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>takeHitsInCasualtyOrder</c>. A hit that a fortified cell absorbs leaves the victim in place.</para>
    /// <para>When to use: For the hits of one side in one engagement.</para>
    /// <para>Expected outcome: The victims in the order they were lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sorted">The candidates in casualty order.</param>
    /// <param name="hits">The number of hits.</param>
    /// <param name="soak">The fortification soak.</param>
    private static List<SubUnit> TakeHits(List<SubUnit> sorted, int hits, FortificationSoak soak)
    {
        List<SubUnit> lost = [];
        int index = 0;
        for (int hit = 0; hit < hits && index < sorted.Count; hit++)
        {
            SubUnit victim = sorted[index];
            if (soak.Absorb(victim.Owner, victim.Cell))
            {
                continue;
            }

            lost.Add(victim);
            index++;
        }

        return lost;
    }

    /// <summary>Orders sub-units by who is lost first.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>compareCasualtyOrder</c>, compared by type.</para>
    /// <para>When to use: In every sort of casualties. The sort must be stable, so use <c>OrderBy</c>.</para>
    /// <para>Expected outcome: Negative when the left unit is lost first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Comparer<SubUnit> Casualties = Comparer<SubUnit>.Create((left, right) => CombatValues.CompareCasualtyOrder(left.Type, right.Type));
}
