using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Fire;

/// <summary>Builds and merges the lines of fire of a ranged exchange.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>rangedResolutionShotLines.ts</c> for a battle.</para>
/// <para>When to use: By the ranged phase of a beat, to give the playback its connectors.</para>
/// <para>Expected outcome: Lists in the order of first appearance, without a repeated pair of cells.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ShotLines
{
    /// <summary>Drops repeated lines and lets a ground style win over an air style.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>dedupeRangedResolutionShotLines</c>.</para>
    /// <para>When to use: After lines from several sources were joined.</para>
    /// <para>Expected outcome: One line for each pair of cells, at the place of its first appearance.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="lines">The lines to merge.</param>
    public static List<ShotLine> Dedupe(IEnumerable<ShotLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        List<ShotLine> merged = [];
        foreach (ShotLine line in lines)
        {
            int found = merged.FindIndex(prior => prior.From == line.From && prior.To == line.To);
            if (found < 0)
            {
                merged.Add(line);
            }
            else if (line.Style == ShotLineStyle.Ranged)
            {
                merged[found] = merged[found] with { Style = ShotLineStyle.Ranged };
            }
        }

        return merged;
    }

    /// <summary>Gives one ranged line for each order whose shooter is still on the field.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>directShotLinesFromOrders</c>.</para>
    /// <para>When to use: Before the ranged phase, over the orders that survived the terrain check.</para>
    /// <para>Expected outcome: Lines in order, from each shooter's own cell.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="orders">The ranged orders.</param>
    /// <param name="units">The sub-units on the field.</param>
    public static List<ShotLine> Direct(IEnumerable<BeatFire> orders, IReadOnlyList<SubUnit> units)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(units);
        return [.. orders.Select(order => (order, unit: units.FirstOrDefault(row => row.Id == order.Unit))).Where(pair => pair.unit is not null).Select(pair => new ShotLine(pair.unit!.Cell, pair.order.Target, ShotLineStyle.Ranged))];
    }

    /// <summary>Gives the return-fire lines of one engagement.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>returnFireShotLinesForEngagement</c>.</para>
    /// <para>When to use: For each engagement with defenders, before its dice roll.</para>
    /// <para>Expected outcome: One line from the defenders' cell to each attacker cell that some defender could answer, ranged when a ground defender could.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle, for the return-fire rules.</param>
    /// <param name="defenderCell">The cell the defenders stand on.</param>
    /// <param name="attackerCells">The cells the attackers stand on.</param>
    /// <param name="defenders">The defending sub-units.</param>
    public static List<ShotLine> ReturnLines(BattleContext context, HexCell defenderCell, IEnumerable<HexCell> attackerCells, IReadOnlyList<SubUnit> defenders)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(attackerCells);
        ArgumentNullException.ThrowIfNull(defenders);
        GameLog.Trace("Building the return-fire lines of {0}", defenderCell);
        List<ShotLine> lines = [];
        if (defenders.Count == 0)
        {
            return lines;
        }

        foreach (HexCell attacker in attackerCells.Where(cell => cell != defenderCell))
        {
            bool ground = false;
            bool air = false;
            foreach (SubUnit defender in defenders.Where(unit => ReturnFire.CanFireAt(context, unit, attacker)))
            {
                ground |= defender.Type != UnitType.Air;
                air |= defender.Type == UnitType.Air;
            }

            if (ground || air)
            {
                lines.Add(new ShotLine(defenderCell, attacker, ground ? ShotLineStyle.Ranged : ShotLineStyle.AirStrike));
            }
        }

        return lines;
    }
}
