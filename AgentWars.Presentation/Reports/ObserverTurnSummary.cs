using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Production;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>Sums up the reports of every side for an observer of all sides.</summary>
/// <remarks>
/// <para>Purpose: Electron's turn toast of an all-AI match names what happened on the whole map, from one result. The port's host keeps one report for each seat, so the client merges them into one before it writes the summary.</para>
/// <para>When to use: When an observer views every side and the host sent each seat's last report.</para>
/// <para>Expected outcome: One <see cref="ReportText"/> in the form of <see cref="TurnSummary"/>. A loss that two seats' reports both list counts once, and so does a missile strike, a fortification note or a lost hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ObserverTurnSummary
{
    /// <summary>Merges the reports and writes the summary.</summary>
    /// <remarks>
    /// <para>Purpose: The merged turn summary for an observer.</para>
    /// <para>When to use: Once for each turn, with the context of an observer of every side.</para>
    /// <para>Expected outcome: The summary, or null when nothing happened or no report was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reports">Every seat's last report.</param>
    /// <param name="context">What the summary needs to name things.</param>
    public static ReportText? Build(IReadOnlyList<TurnReport> reports, TurnSummaryContext context)
    {
        ArgumentNullException.ThrowIfNull(reports);
        ArgumentNullException.ThrowIfNull(context);
        return reports.Count == 0 ? null : TurnSummary.Build(Merge(reports), context with { Viewer = null });
    }

    /// <summary>Makes one report out of several.</summary>
    /// <remarks>
    /// <para>Purpose: What was built, hired, lost and struck, over every side.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Counts are added up. Lists are joined without repeats, and every loss goes in the list of enemy losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reports">The reports.</param>
    internal static TurnReport Merge(IReadOnlyList<TurnReport> reports)
    {
        ImmutableSortedDictionary<UnitType, int> built = ImmutableSortedDictionary.CreateRange(
            reports.SelectMany(report => report.Production.Built).GroupBy(pair => pair.Key).Select(group => KeyValuePair.Create(group.Key, group.Sum(pair => pair.Value))));
        var production = new ProductionReport(
            reports[0].Production.Seat,
            built,
            [.. reports.SelectMany(report => report.Production.CapReached).Distinct()],
            reports.Sum(report => report.Production.Fortifications),
            reports.Sum(report => report.Production.CreditsAdded),
            []);
        return new TurnReport(
            reports[0].Seat,
            production,
            reports.Sum(report => report.Hired),
            reports.Sum(report => report.HiresUnfilled),
            reports.Sum(report => report.Refunded),
            [.. reports.SelectMany(report => report.Deserted).Distinct()],
            [.. reports.SelectMany(report => report.Gained).Distinct()],
            [.. reports.SelectMany(report => report.Lost).Distinct()])
        {
            Repaired = [.. reports.SelectMany(report => report.Repaired).Distinct()],
            Weathered = [.. reports.SelectMany(report => report.Weathered).Distinct()],
            Combat = new CombatReport
            {
                EnemyDamage = Damage(reports),
                EnemyLosses = [.. reports.SelectMany(report => report.Combat.OwnLosses.Concat(report.Combat.EnemyLosses)).DistinctBy(loss => loss.Unit)],
                Infrastructure = [.. reports.SelectMany(report => report.Combat.Infrastructure).Distinct()],
                MissileStrikes = Strikes([.. reports.SelectMany(report => report.Combat.MissileStrikes)]),
                Fortifications = [.. reports.SelectMany(report => report.Combat.Fortifications).Distinct()],
            },
        };
    }

    /// <summary>Joins the damage of several reports.</summary>
    /// <remarks>
    /// <para>Purpose: Two hits on one unit from one source are two equal rows, and every report that knows them holds both, so a row counts as often as the report with the most copies holds it.</para>
    /// <para>When to use: By <see cref="Merge"/>.</para>
    /// <para>Expected outcome: Each step once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reports">The reports.</param>
    private static ImmutableArray<UnitDamage> Damage(IReadOnlyList<TurnReport> reports) =>
    [
        .. reports.SelectMany(report => report.Combat.OwnDamage.Concat(report.Combat.EnemyDamage).GroupBy(row => row).Select(group => (Row: group.Key, Count: group.Count())))
            .GroupBy(held => held.Row)
            .SelectMany(group => Enumerable.Repeat(group.Key, group.Max(held => held.Count))),
    ];

    /// <summary>Joins the missile strikes of several reports.</summary>
    /// <remarks>
    /// <para>Purpose: The launching side's report names the missile and its launch hex, and the reports of the others do not, so the same strike is two different records.</para>
    /// <para>When to use: By <see cref="Merge"/>.</para>
    /// <para>Expected outcome: A strike that names its missile stands for the copies of it that do not, and a strike nobody else named stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strikes">Every strike of every report.</param>
    private static ImmutableArray<MissileStrikeReport> Strikes(List<MissileStrikeReport> strikes)
    {
        List<MissileStrikeReport> named = [.. strikes.Where(strike => strike.Missile is not null).DistinctBy(strike => strike.Missile)];
        IEnumerable<MissileStrikeReport> others = strikes.Where(strike => strike.Missile is null && !named.Any(known => known.Owner == strike.Owner && known.Target == strike.Target)).Distinct();
        return [.. named, .. others];
    }
}
