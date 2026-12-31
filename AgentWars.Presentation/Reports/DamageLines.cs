using System.Collections.Immutable;
using AgentWars.Core.Losses;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>Writes the lines about damaged units, under the side that each unit belongs to.</summary>
/// <remarks>
/// <para>Purpose: With step losses on, a unit can be hit or worn by weather without being destroyed. The reference has no such thing. Each side's loss section says which of its units were damaged and which the weather wore down.</para>
/// <para>When to use: When a turn's report is built.</para>
/// <para>Expected outcome: Up to two lines for each side, and none with step losses off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DamageLines
{
    /// <summary>Gives each side's lines.</summary>
    /// <remarks>
    /// <para>Purpose: The report holds the seat's own damage and the enemy damage that it may know, so both are read as they are. A unit counts once, in the order of its first hit, and a unit that was also lost is left to the losses. A unit that was hit and then worn is on both lines.</para>
    /// <para>When to use: Once for each report.</para>
    /// <para>Expected outcome: A "Damaged" line and a "Worn by weather" line for each side that has one.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="report">The report.</param>
    /// <param name="name">Gives a unit's display name.</param>
    public static ImmutableDictionary<Owner, ImmutableArray<ReportLine>> ByOwner(TurnReport report, Func<UnitId, string> name)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(name);
        HashSet<UnitId> lost = [.. report.Combat.OwnLosses.Concat(report.Combat.EnemyLosses).Select(loss => loss.Unit)];
        Dictionary<Owner, ImmutableArray<ReportLine>> lines = [];
        Add(lines, "Damaged", report.Combat.OwnDamage.Concat(report.Combat.EnemyDamage).Select(row => (row.Owner, row.Unit)));
        Add(lines, "Worn by weather", report.Weathered.Select(row => (row.Owner, row.Unit)));
        return lines.ToImmutableDictionary();

        void Add(Dictionary<Owner, ImmutableArray<ReportLine>> into, string label, IEnumerable<(Owner Owner, UnitId Unit)> rows)
        {
            foreach (IGrouping<Owner, UnitId> side in rows.Where(row => !lost.Contains(row.Unit)).GroupBy(row => row.Owner, row => row.Unit))
            {
                into[side.Key] = [.. into.GetValueOrDefault(side.Key, []), LossLines.UnitLine(label, [.. side.Distinct().Select(unit => new LostUnit(unit.Type, name(unit), unit))])];
            }
        }
    }
}
