using System.Collections.Immutable;
using AgentWars.Core.Losses;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Presentation.Reports;

/// <summary>Sums up a resolved turn as a report.</summary>
/// <remarks>
/// <para>Purpose: Builds what the turn toast and the Reports tab show, in the order of the reference's Reports tab: one section for each side with its cause lines, strike and fortification sentences and hex sentences, then Updates, which ends with strikes on hexes that nobody holds and the sentence about unseen battles. The destroyed-in-battle sentence waits for tactical battles.</para>
/// <para>When to use: Once for each turn that a seat's view reports.</para>
/// <para>Expected outcome: A report, or null when the turn changed nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TurnSummary
{
    /// <summary>Builds the summary.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the line builders.</para>
    /// <para>When to use: When a turn resolves.</para>
    /// <para>Expected outcome: Sections and Updates, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The viewing seat's report of the turn.</param>
    /// <param name="context">Names, codes and holders.</param>
    public static ReportText? Build(TurnReport report, TurnSummaryContext context)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(context);
        bool own = context.Viewer == report.Seat;
        var summaries = LossLines.Summaries([.. report.Combat.OwnLosses, .. report.Combat.EnemyLosses], context.UnitName);
        List<ReportLine> updates = [];
        // The damage lines come first, so they follow each side's cause lines.
        Dictionary<Owner, ImmutableArray<ReportLine>> extra = new(DamageLines.ByOwner(report, context.UnitName));
        foreach ((Owner? who, ReportLine line) in StrikeLines.Missiles(report.Combat.MissileStrikes, report.Combat.OwnLosses.Concat(report.Combat.EnemyLosses), context.ControllerOf, context.Codes))
        {
            if (who is { } seat && seat != Owner.Neutral)
            {
                Add(extra, seat, line);
            }
            else
            {
                updates.Add(line);
            }
        }

        foreach ((Owner? who, ReportLine line) in StrikeLines.Fortifications(report.Combat.Fortifications, context.Codes))
        {
            if (who is { } seat)
            {
                Add(extra, seat, line);
            }
            else
            {
                updates.Add(line);
            }
        }

        foreach ((Owner owner, ImmutableArray<ReportLine> lines) in HexChangeLines.Of([.. TransitionsOf(report, context.Viewer), .. context.MoreTransitions], context.Viewer, context.SeatOrder, context.SideName))
        {
            extra[owner] = [.. extra.GetValueOrDefault(owner, []), .. lines];
        }

        foreach ((Owner owner, string line) in context.DestroyedInBattle)
        {
            extra[owner] = [.. extra.GetValueOrDefault(owner, []), ReportLine.Of(line)];
        }

        ImmutableArray<ReportSection>.Builder sections = ImmutableArray.CreateBuilder<ReportSection>();
        sections.AddRange(TurnLossSections.Build(summaries, context.Viewer, context.SeatOrder, context.SideName, extra));
        List<ReportLine> head = [.. UpdateLines.Primary(report, own), .. UpdateLines.Repaired(report, context.UnitName)];
        if (own)
        {
            head.AddRange(UpdateLines.Pauses(report.Production.NewlyPaused, context.Codes));
        }

        head.AddRange(updates);
        if (!string.IsNullOrWhiteSpace(context.UnseenBattles))
        {
            head.Add(ReportLine.Of(context.UnseenBattles.Trim()));
        }

        if (!head.IsEmpty())
        {
            sections.Add(new ReportSection("Updates", null, [.. head]));
        }

        return sections.Count == 0 ? null : new ReportText(sections.ToImmutable());
    }

    /// <summary>Reads the hexes that the viewer lost from its own report.</summary>
    /// <remarks>
    /// <para>Purpose: A report names the hexes its seat lost and who took them. The hexes it gained have no known former holder, so the sentences leave them out.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: One transition for each lost hex that someone took.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The report.</param>
    /// <param name="viewer">The viewing seat.</param>
    private static IEnumerable<HexTransition> TransitionsOf(TurnReport report, AgentWars.Core.Seats.SeatId? viewer) =>
        viewer == report.Seat ? report.Lost.Select(lost => new HexTransition(Owner.Of(report.Seat), lost.TakenBy)) : [];

    /// <summary>Appends a line to a side's extra lines.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps lines in the order they came.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The line is added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="extra">The lines so far.</param>
    /// <param name="owner">The side.</param>
    /// <param name="line">The line.</param>
    private static void Add(Dictionary<Owner, ImmutableArray<ReportLine>> extra, Owner owner, ReportLine line) =>
        extra[owner] = [.. extra.GetValueOrDefault(owner, []), line];

    /// <summary>Tells whether a list has no entry.</summary>
    /// <remarks>
    /// <para>Purpose: Reads better than a negated Any.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: True for an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="list">The list.</param>
    private static bool IsEmpty(this List<ReportLine> list) => list.Count == 0;
}
