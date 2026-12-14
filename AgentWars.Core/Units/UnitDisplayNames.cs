using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Units;

/// <summary>The label that players see for each unit, such as "I Infantry".</summary>
/// <remarks>
/// <para>Purpose: The reference numbers the units of one side and type by their display order, and numbers any without one after the highest.</para>
/// <para>When to use: Called when a tool or a table names units.</para>
/// <para>Expected outcome: A lookup from unit to label.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitDisplayNames
{
    /// <summary>Builds the labels of a list of units.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the units by the side of their ID and their type, as the reference does.</para>
    /// <para>When to use: Called when a tool names a unit it lists.</para>
    /// <para>Expected outcome: The label of each unit.</para>
    /// <para>Exceptions: An argument null exception when the list is missing.</para>
    /// </remarks>
    /// <param name="units">The units to label</param>
    public static IReadOnlyDictionary<UnitId, string> Lookup(IEnumerable<MatchUnit> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        GameLog.Trace("Labelling units");
        Dictionary<UnitId, string> labels = [];
        foreach (IGrouping<(SideCode Side, UnitType Type), MatchUnit> group in units.GroupBy(unit => (unit.Id.Side, unit.Id.Type)))
        {
            ImmutableArray<MatchUnit> persisted = [.. group.Where(unit => unit.DisplayOrder > 0).OrderBy(unit => unit.DisplayOrder).ThenBy(unit => unit.Id)];
            foreach (MatchUnit unit in persisted)
            {
                labels[unit.Id] = UnitLabels.Of(unit.Id, unit.DisplayOrder);
            }

            int next = persisted.Select(unit => unit.DisplayOrder).DefaultIfEmpty(0).Max();
            foreach (MatchUnit unit in group.Where(unit => unit.DisplayOrder <= 0).OrderBy(unit => unit.Id))
            {
                next++;
                labels[unit.Id] = UnitLabels.Of(unit.Id, next);
            }
        }

        return labels;
    }
}
