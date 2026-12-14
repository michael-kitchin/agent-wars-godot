using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Reports;

/// <summary>Writes the sentences about hexes that changed hands.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>turnReportLines.ts</c> and <c>turnReportHexCodes.ts</c>: "You lost 2 hexes to Red and Blue." The viewer is "You" as a subject and "you" in a list.</para>
/// <para>When to use: When a turn's report is built.</para>
/// <para>Expected outcome: One sentence for each side that lost a hex, keyed by that side. Nothing keeps state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HexChangeLines
{
    /// <summary>Writes the sentences.</summary>
    /// <remarks>
    /// <para>Purpose: Counts each side's lost hexes by who took them.</para>
    /// <para>When to use: Once for each report.</para>
    /// <para>Expected outcome: A sentence for each loser.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="transitions">The hexes that changed hands.</param>
    /// <param name="viewer">The viewing seat, or null for an observer.</param>
    /// <param name="seatOrder">The seats in order.</param>
    /// <param name="sideName">Names a side.</param>
    public static ImmutableDictionary<Owner, ImmutableArray<ReportLine>> Of(IEnumerable<HexTransition> transitions, SeatId? viewer, IReadOnlyList<SeatId> seatOrder, Func<Owner, string> sideName)
    {
        ArgumentNullException.ThrowIfNull(transitions);
        ArgumentNullException.ThrowIfNull(seatOrder);
        ArgumentNullException.ThrowIfNull(sideName);
        Dictionary<Owner, Dictionary<Owner, int>> lostTo = [];
        foreach (HexTransition row in transitions)
        {
            if (row.From is not { } from || row.To is not { } to || from == to)
            {
                continue;
            }

            if (!lostTo.TryGetValue(from, out Dictionary<Owner, int>? counts))
            {
                counts = [];
                lostTo[from] = counts;
            }

            counts[to] = counts.GetValueOrDefault(to) + 1;
        }

        Owner? own = viewer is { } seat ? Owner.Of(seat) : null;
        string Label(Owner owner, bool subject) => owner == own ? (subject ? "You" : "you") : sideName(owner);
        int Order(Owner owner) => owner.Seat is { } s && seatOrder.ToList().IndexOf(s) is var index and >= 0 ? index : 9000;
        ImmutableDictionary<Owner, ImmutableArray<ReportLine>>.Builder lines = ImmutableDictionary.CreateBuilder<Owner, ImmutableArray<ReportLine>>();
        foreach ((Owner loser, Dictionary<Owner, int> counts) in lostTo)
        {
            int total = counts.Values.Sum();
            string[] names = [.. counts.Keys
                .OrderBy(key => key == own ? 0 : 1)
                .ThenBy(key => sideName(key), StringComparer.OrdinalIgnoreCase)
                .ThenBy(Order)
                .Select(key => Label(key, false))];
            lines[loser] = [ReportLine.Of($"{Label(loser, true)} lost {ReportText.Count(total, "hex", "hexes")} to {ReportText.Join(names)}.")];
        }

        return lines.ToImmutable();
    }
}
