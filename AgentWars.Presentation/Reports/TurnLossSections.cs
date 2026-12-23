using System.Collections.Immutable;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Reports;

/// <summary>Builds one section for each side that lost something or has something to report.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>turnLossSections.ts</c>. A section holds a side's cause lines, then its destroyed-in-battle sentence, its strike and fortification sentences, and its hex sentences. The viewer's section comes first and is called Your Losses, the other sides follow in seat order, and Neutral comes last.</para>
/// <para>When to use: When a turn's report is built.</para>
/// <para>Expected outcome: The sections, with no empty ones.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TurnLossSections
{
    /// <summary>Builds the sections.</summary>
    /// <remarks>
    /// <para>Purpose: Joins each side's lines in the reference's order.</para>
    /// <para>When to use: Once for each report.</para>
    /// <para>Expected outcome: One section for each side with at least one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summaries">Each side's losses.</param>
    /// <param name="viewer">The viewing seat, or null for an observer.</param>
    /// <param name="seatOrder">The seats in order.</param>
    /// <param name="sideName">Names a side for its section title.</param>
    /// <param name="extra">Each side's further lines, in the order they follow the cause lines.</param>
    public static ImmutableArray<ReportSection> Build(IReadOnlyDictionary<Owner, PlayerLossSummary> summaries, SeatId? viewer, IReadOnlyList<SeatId> seatOrder, Func<Owner, string> sideName, IReadOnlyDictionary<Owner, ImmutableArray<ReportLine>> extra)
    {
        ArgumentNullException.ThrowIfNull(summaries);
        ArgumentNullException.ThrowIfNull(seatOrder);
        ArgumentNullException.ThrowIfNull(sideName);
        ArgumentNullException.ThrowIfNull(extra);
        HashSet<Owner> ids = [.. summaries.Keys, .. extra.Keys];
        List<Owner> ordered = [];
        Owner? own = viewer is { } seat ? Owner.Of(seat) : null;
        if (own is { } mine && ids.Contains(mine))
        {
            ordered.Add(mine);
        }

        ordered.AddRange(ids.Where(id => id != own && id != Owner.Neutral).OrderBy(id => id.Seat is { } s ? seatOrder.ToList().IndexOf(s) : int.MaxValue).ThenBy(id => id.ToString(), StringComparer.Ordinal));
        if (ids.Contains(Owner.Neutral))
        {
            ordered.Add(Owner.Neutral);
        }

        ImmutableArray<ReportSection>.Builder sections = ImmutableArray.CreateBuilder<ReportSection>();
        foreach (Owner id in ordered)
        {
            ImmutableArray<ReportLine> lines = [.. LossLines.CauseLines(summaries.GetValueOrDefault(id, PlayerLossSummary.Empty)), .. extra.GetValueOrDefault(id, [])];
            if (lines.IsEmpty)
            {
                continue;
            }

            string title = id == own ? "Your Losses" : id == Owner.Neutral ? "Neutral Losses" : sideName(id) + " Losses";
            sections.Add(new ReportSection(title, id, lines) { FlagSeat = id == own ? null : id.Seat });
        }

        return sections.ToImmutable();
    }
}
