using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.Text;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>Writes the lines of the Updates section.</summary>
/// <remarks>
/// <para>Purpose: Ports the "Updates" part of <c>consolidatedTurnUpdateToast.ts</c> and <c>queuePauseUpdateLines.ts</c>: units deployed, city cells fortified, credits added, mercenaries hired, units deserted, hire orders not filled, the unit caps that were reached, and the queues that paused.</para>
/// <para>When to use: When a turn's report is built.</para>
/// <para>Expected outcome: Plain sentences in the reference's order. Nothing keeps state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UpdateLines
{
    /// <summary>The order of the types in the deployed line.</summary>
    private static readonly UnitType[] DeployedOrder = [UnitType.Armor, UnitType.Infantry, UnitType.Naval, UnitType.Air, UnitType.Missile];

    /// <summary>The order of the types in the cap line.</summary>
    private static readonly UnitType[] CapOrder = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];

    /// <summary>Writes the primary lines.</summary>
    /// <remarks>
    /// <para>Purpose: What the turn's production and hiring did for the seat.</para>
    /// <para>When to use: For the viewer's own report. The cap line shows only then.</para>
    /// <para>Expected outcome: The lines in order, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The seat's report.</param>
    /// <param name="own">Whether the report is the viewer's own.</param>
    public static ImmutableArray<ReportLine> Primary(TurnReport report, bool own)
    {
        ArgumentNullException.ThrowIfNull(report);
        List<string> lines = [];
        string[] built = [.. DeployedOrder.Select(type => (type, count: report.Production.Built.GetValueOrDefault(type))).Where(pair => pair.count > 0).Select(pair => string.Create(CultureInfo.InvariantCulture, $"{pair.count:N0} {TypeWord(pair.type)}"))];
        if (built.Length > 0)
        {
            int total = DeployedOrder.Sum(type => report.Production.Built.GetValueOrDefault(type));
            lines.Add($"{ProseList.WithSerialComma(built)} {Counted.Word(total, "unit", "units")} deployed");
        }

        AddCount(lines, report.Production.Fortifications, "1 city cell fortified.", " city cells fortified.");
        AddCount(lines, report.Production.CreditsAdded, "1 credit added to the treasury.", " credits added to the treasury.");
        AddCount(lines, report.Hired, "1 mercenary hired.", " mercenaries hired.");
        AddCount(lines, report.Deserted.Length, "1 unit deserted for lack of pay.", " units deserted for lack of pay.");
        AddCount(lines, report.HiresUnfilled, "1 hire order could not be filled, so it was not charged.", " hire orders could not be filled, so they were not charged.");
        UnitType[] capped = [.. CapOrder.Where(report.Production.CapReached.Contains)];
        if (own && capped.Length > 0)
        {
            lines.Add($"Maximum human {ProseList.WithSerialComma(capped.Select(TypeWord))} units deployed.");
        }

        return [.. lines.Select(ReportLine.Of)];
    }

    /// <summary>The lines about damaged, repaired and worn units.</summary>
    /// <remarks>
    /// <para>Purpose: Each unit counts once, however many hits it took, and a damaged unit that was also lost is left to the losses.</para>
    /// <para>When to use: After the primary lines.</para>
    /// <para>Expected outcome: Nothing with step losses off, because the report's lists are then empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The report.</param>
    /// <param name="own">Whether it is the viewer's own report, and not the merged report of an observer.</param>
    /// <param name="name">The name of a unit.</param>
    public static ImmutableArray<ReportLine> Strength(TurnReport report, bool own, Func<UnitId, string> name)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(name);
        HashSet<UnitId> lost = [.. report.Combat.OwnLosses.Concat(report.Combat.EnemyLosses).Select(loss => loss.Unit)];
        IEnumerable<UnitDamage> damage = own ? report.Combat.OwnDamage : report.Combat.OwnDamage.Concat(report.Combat.EnemyDamage);
        List<ReportLine> lines = [];
        AddUnits(lines, damage.Select(row => row.Unit).Where(unit => !lost.Contains(unit)), "damaged", name);
        AddUnits(lines, report.Repaired.Select(row => row.Unit), "repaired", name);
        AddUnits(lines, report.Weathered.Select(row => row.Unit), "worn by weather", name);
        return [.. lines];
    }

    /// <summary>Adds a line that counts and names units, when there are any.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for the three lines.</para>
    /// <para>When to use: By <see cref="Strength"/>.</para>
    /// <para>Expected outcome: Such as "2 units damaged: 1st Armor and 3rd Infantry."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines.</param>
    /// <param name="units">The units, which may repeat.</param>
    /// <param name="what">What happened to them.</param>
    /// <param name="name">The name of a unit.</param>
    private static void AddUnits(List<ReportLine> lines, IEnumerable<UnitId> units, string what, Func<UnitId, string> name)
    {
        string[] names = [.. units.Distinct().Select(name)];
        if (names.Length > 0)
        {
            lines.Add(ReportLine.Of(string.Create(CultureInfo.InvariantCulture, $"{names.Length:N0} {Counted.Word(names.Length, "unit", "units")} {what}: {ProseList.WithSerialComma(names)}.")));
        }
    }

    /// <summary>Writes the lines about queues that paused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatQueuePausedLines</c>: one sentence for each set of reasons, in the order of the reason sets.</para>
    /// <para>When to use: For the viewer's own report.</para>
    /// <para>Expected outcome: "Queues paused at AA and C2: occupying units or fortifications required."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pauses">The queues that paused this turn.</param>
    /// <param name="codes">The code of each hex.</param>
    public static ImmutableArray<ReportLine> Pauses(IEnumerable<QueuePause> pauses, IReadOnlyDictionary<HexCell, string> codes)
    {
        ArgumentNullException.ThrowIfNull(pauses);
        ArgumentNullException.ThrowIfNull(codes);
        QueuePauseReason[] order = [QueuePauseReason.Occupation, QueuePauseReason.AllCellsFortified, QueuePauseReason.UnitCap];
        List<(string Key, QueuePauseReason[] Reasons, List<string?> Codes)> groups = [];
        foreach (QueuePause pause in pauses)
        {
            QueuePauseReason[] reasons = [.. order.Where(pause.Reasons.Contains)];
            if (reasons.Length == 0)
            {
                continue;
            }

            string key = string.Join(',', reasons.Select(reason => Array.IndexOf(order, reason)));
            (string Key, QueuePauseReason[] Reasons, List<string?> Codes) group = groups.FirstOrDefault(entry => entry.Key == key);
            if (group.Codes is null)
            {
                group = (key, reasons, []);
                groups.Add(group);
            }

            group.Codes.Add(codes.GetValueOrDefault(pause.Cell));
        }

        return [.. groups.OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => ReportLine.Of($"{Counted.Word(group.Codes.Count, "Queue", "Queues")} paused at {ProseList.Hexes(group.Codes)}: {ProseList.WithSerialComma(group.Reasons.Select(QueuePauseText.Of))}."))];
    }

    /// <summary>Adds a sentence for a count.</summary>
    /// <remarks>
    /// <para>Purpose: The reference has a singular sentence and a plural one.</para>
    /// <para>When to use: By <see cref="Primary"/>.</para>
    /// <para>Expected outcome: Nothing for zero, the singular for one, the count and the plural ending otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines so far.</param>
    /// <param name="count">The count.</param>
    /// <param name="one">The sentence for one.</param>
    /// <param name="many">The sentence for more, after the count.</param>
    private static void AddCount(List<string> lines, int count, string one, string many)
    {
        if (count == 1)
        {
            lines.Add(one);
        }
        else if (count > 1)
        {
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"{count}{many}"));
        }
    }

    /// <summary>Gives the word of a unit type in these lines.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes the type's own name in lower case.</para>
    /// <para>When to use: In the deployed and cap lines.</para>
    /// <para>Expected outcome: "armor", "infantry", "naval", "air" or "missile".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    private static string TypeWord(UnitType type) => type.ToString().ToLowerInvariant();
}
