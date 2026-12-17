using System.Collections.Immutable;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Keeps the land units aboard a carrier on the carrier's cell.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>syncEmbarkedLandToNavalHex</c>. A land unit aboard a ship or an air unit has no cell of its own, so every move of a carrier moves its cargo.</para>
/// <para>When to use: After the sub-units of a battle have moved, been ferried or placed.</para>
/// <para>Expected outcome: A pure function of the list.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EmbarkedCargo
{
    /// <summary>Moves each embarked land unit to the cell of its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: A unit whose carrier is missing, or is neither a ship nor an air unit, stays where it is.</para>
    /// <para>When to use: After a move.</para>
    /// <para>Expected outcome: The same sub-units in the same order, with the cargo's cells updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The sub-units of a battle.</param>
    public static ImmutableArray<SubUnit> Sync(ImmutableArray<SubUnit> units) =>
        [.. units.Select(unit => unit.EmbarkedOn is { } carrierId && units.FirstOrDefault(candidate => candidate.Id == carrierId) is { Type: UnitType.Naval or UnitType.Air } carrier ? unit with { Cell = carrier.Cell } : unit)];

    /// <summary>Lists the land sub-units that ride on any of the given carriers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>embarkedLandIdsForCarriers</c>. A carrier that is lost takes its cargo with it.</para>
    /// <para>When to use: When a naval or air sub-unit is removed.</para>
    /// <para>Expected outcome: The ids in unit order. Empty when there are no carriers.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="units">The sub-units of the battle.</param>
    /// <param name="carriers">The carriers' ids.</param>
    public static ImmutableArray<SubUnitId> AboardAny(IEnumerable<SubUnit> units, IReadOnlyCollection<SubUnitId> carriers)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(carriers);
        return carriers.Count == 0 ? [] : [.. units.Where(unit => unit.EmbarkedOn is { } carrier && carriers.Contains(carrier)).Select(unit => unit.Id)];
    }

    /// <summary>Gives a kill edge to each passenger of a carrier that a phase destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>cargoKillEdgesForRemovedCarriers</c>. A passenger dies with its carrier and takes the same killers.</para>
    /// <para>When to use: After a ranged or melee phase removed carriers, for each kill ledger.</para>
    /// <para>Expected outcome: One edge for each passenger that was not already a victim, in the order of the edges and then of the units.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="units">The sub-units before the phase.</param>
    /// <param name="edges">The kill edges of the phase.</param>
    /// <param name="carriers">The carriers the phase removed.</param>
    /// <param name="alreadyVictims">The sub-units that already count as victims.</param>
    public static ImmutableArray<BattleKill> KillsForCarriers(IReadOnlyList<SubUnit> units, IEnumerable<BattleKill> edges, IReadOnlyCollection<SubUnitId> carriers, IReadOnlySet<SubUnitId> alreadyVictims)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(carriers);
        ArgumentNullException.ThrowIfNull(alreadyVictims);
        List<BattleKill> extra = [];
        if (carriers.Count == 0)
        {
            return [];
        }

        HashSet<SubUnitId> claimed = [.. alreadyVictims];
        foreach (BattleKill edge in edges.Where(row => carriers.Contains(row.Victim)))
        {
            foreach (SubUnitId passenger in AboardAny(units, [edge.Victim]).Where(claimed.Add))
            {
                extra.Add(new BattleKill(passenger, edge.Killers));
            }
        }

        return [.. extra];
    }

    /// <summary>Finds the place of a sub-unit in a list.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalFindSubUnitIndexById</c>.</para>
    /// <para>When to use: Before a phase replaces one sub-unit of an immutable list.</para>
    /// <para>Expected outcome: The index, or -1 when no sub-unit has the id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The sub-units.</param>
    /// <param name="id">The id to find.</param>
    public static int IndexOf(ImmutableArray<SubUnit> units, SubUnitId id)
    {
        for (int index = 0; index < units.Length; index++)
        {
            if (units[index].Id == id)
            {
                return index;
            }
        }

        return -1;
    }
}
