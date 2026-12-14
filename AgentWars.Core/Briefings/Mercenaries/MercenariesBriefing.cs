using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Mercenaries;

/// <summary>Writes the Mercenaries section of the briefing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingSectionsMercenaries.ts</c>: the treasury, the seat's mercenaries, the firing risk, the Neutral units it could rehire and the hexes where it could raise new ones.</para>
/// <para>When to use: Once for each briefing of a strategic consultation.</para>
/// <para>Expected outcome: The section text with a first level heading, or an empty text when the seat has nothing to say about mercenaries.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MercenariesBriefing
{
    private const string NoOneToRehire = "Treasury: 0 credits. No one to rehire.";

    private const int EnemyRadius = 2;

    private const string EmptyDash = "—";

    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's order of parts. Without production only the treasury and the seat's own mercenaries show.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The text, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="productionEnabled">True when the production group is on.</param>
    /// <param name="campaignTarget">The campaign's target hex, or null.</param>
    public static string Build(ConsultWorkspace workspace, bool productionEnabled, HexCell? campaignTarget)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        MatchState state = workspace.State;
        SeatId seat = workspace.Seat;
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        Owner owner = Owner.Of(seat);
        MatchUnit[] mercenaries = [.. state.Units.Where(unit => unit.Owner == owner && unit.IsMercenary)];
        if (!productionEnabled && mercenaries.Length == 0)
        {
            return string.Empty;
        }

        HashSet<UnitId> orderedRehires = [.. own.HireOrders.Where(order => order.Kind == HireKind.Rehire).Select(order => order.NeutralUnit).OfType<UnitId>()];
        if (productionEnabled && own.Credits == 0 && mercenaries.Length == 0 && Rehires(workspace, orderedRehires).Count == 0 && RaiseOptionRows.For(workspace, campaignTarget).Count == 0)
        {
            return $"{HeadingText.TopLevel(SectionHeadings.Mercenaries)}\n\n{NoOneToRehire}";
        }

        TreasuryForecast forecast = TreasuryForecast.For(workspace.Map, state, seat);
        bool deep = productionEnabled && forecast.IsDeep(state.Settings.Size);
        string sentence = forecast.Sentence(deep);
        (int upkeep, int count) = HireFees.Upkeep(workspace.Map, state, seat);
        List<string> lines = [HeadingText.TopLevel(SectionHeadings.Mercenaries), string.Empty, MercenaryRuleText.FundsLine(own.Credits, upkeep, count, own.HireOrders.Sum(order => order.ReservedCredits))];
        if (sentence.Length > 0)
        {
            lines.AddRange([string.Empty, sentence]);
        }

        if (forecast.CoverTurns == 0)
        {
            lines.AddRange([string.Empty, productionEnabled ? $"{MercenaryRuleText.FundsWarning} {MercenaryRuleText.FundsWarningAction}" : MercenaryRuleText.FundsWarning]);
        }

        if (mercenaries.Length > 0)
        {
            lines.AddRange([string.Empty, HeadingText.Sub(SectionHeadings.YourMercenaries), string.Empty, MercenaryTable(workspace, mercenaries)]);
        }

        if (productionEnabled && mercenaries.Length > 0 && MercenaryFiringRisk.Build(workspace) is { Length: > 0 } firing)
        {
            lines.AddRange([string.Empty, firing]);
        }

        if (!productionEnabled)
        {
            return string.Join('\n', lines);
        }

        lines.AddRange([string.Empty, HeadingText.Sub(SectionHeadings.RehireCandidates), string.Empty, RehireTable(workspace, orderedRehires)]);
        lines.AddRange([string.Empty, HeadingText.Sub(SectionHeadings.RaiseOptions), string.Empty, RaiseTable(workspace, campaignTarget)]);
        return string.Join('\n', lines);
    }

    private static string MercenaryTable(ConsultWorkspace workspace, MatchUnit[] mercenaries)
    {
        MatchState state = workspace.State;
        bool techOn = state.Settings.Bonuses.Tech != BonusLevel.Off;
        var rows = mercenaries
            .Where(unit => MercenaryPrices.IsHireable(unit.Type))
            .Select(unit => (Id: Storage.StoredText.Of(unit.Id), Type: Storage.StoredText.Of(unit.Type), unit.Cell, Upkeep: MercenaryPrices.Upkeep(unit.Type, techOn && TechRules.IsAdvanced(workspace.Map, unit.Origin.StrategicCell))))
            .OrderBy(row => row.Id, ReferenceOrder.Comparer)
            .ToList();
        var shown = rows.Take(MercenaryFiringRisk.MaxRows * 2).ToList();
        string table = string.Join('\n', MarkdownTables.Lines(["Unit ID", "Type", "Hex", "Upkeep"], [.. shown.Select(row => (IReadOnlyList<object?>)[row.Id, row.Type, workspace.View.Codes.Code(row.Cell), row.Upkeep])], [EmptyDash, EmptyDash, EmptyDash, EmptyDash]));
        int hidden = rows.Count - shown.Count;
        return hidden > 0 ? string.Create(CultureInfo.InvariantCulture, $"{table}\n…and {hidden} more.") : table;
    }

    private static List<(HexCell Cell, RehireCandidate Candidate)> Rehires(ConsultWorkspace workspace, IReadOnlySet<UnitId> orderedRehires)
    {
        MatchState state = workspace.State;
        List<(HexCell, RehireCandidate)> candidates = [];
        foreach (HexCell cell in workspace.View.Units.Where(unit => unit.Owner == Owner.Neutral).Select(unit => unit.Cell).Distinct())
        {
            HexHire? hire = HireRules.Evaluate(workspace.Map, state, workspace.Seat, cell, workspace.View.Perspective);
            if (hire is null)
            {
                continue;
            }

            candidates.AddRange(hire.Rehires.Where(candidate => !orderedRehires.Contains(candidate.Unit) && !IsLoadedOrCargo(state, candidate.Unit)).Select(candidate => (cell, candidate)));
        }

        return candidates;
    }

    private static bool IsLoadedOrCargo(MatchState state, UnitId unit) =>
        state.Units.Any(candidate => candidate.Id == unit && candidate.Carrier is not null) || state.Units.Any(candidate => candidate.Carrier == unit);

    private static string RehireTable(ConsultWorkspace workspace, IReadOnlySet<UnitId> orderedRehires)
    {
        List<(HexCell Cell, RehireCandidate Candidate)> candidates = Rehires(workspace, orderedRehires);
        if (candidates.Count == 0)
        {
            return MercenaryRuleText.NoRehireCandidatesLine;
        }

        List<HexCell> ownCells = [.. workspace.State.Units.Where(unit => unit.Owner == Owner.Of(workspace.Seat)).Select(unit => unit.Cell)];
        var shown = candidates
            .OrderBy(row => RaiseOptionRows.NearestOwn(row.Cell, ownCells), Comparer<double>.Create(RaiseOptionRows.CompareOwn))
            .ThenBy(row => Storage.StoredText.Of(row.Candidate.Unit), ReferenceOrder.Comparer)
            .Take(MercenaryFiringRisk.MaxRows)
            .ToList();
        return string.Join('\n', MarkdownTables.Lines(["Unit ID", "Type", "Hex", "Fee", "Upkeep"], [.. shown.Select(row => (IReadOnlyList<object?>)[Storage.StoredText.Of(row.Candidate.Unit), Storage.StoredText.Of(row.Candidate.Type), workspace.View.Codes.Code(row.Cell), row.Candidate.Fee, row.Candidate.Upkeep])], [EmptyDash, EmptyDash, EmptyDash, EmptyDash, EmptyDash]));
    }

    private static string RaiseTable(ConsultWorkspace workspace, HexCell? campaignTarget)
    {
        IReadOnlyList<RaiseOptionRow> rows = RaiseOptionRows.For(workspace, campaignTarget);
        if (rows.Count == 0)
        {
            return MercenaryRuleText.NoRaiseOptionsLine;
        }

        MatchState state = workspace.State;
        Owner own = Owner.Of(workspace.Seat);
        var shown = rows.Take(MercenaryFiringRisk.MaxRows).ToList();
        IEnumerable<IReadOnlyList<object?>> cells = shown.Select(row =>
        {
            int enemies = workspace.View.Units.Count(unit => unit.Owner != own && unit.Owner != Owner.Neutral && HexRange.IsWithin(row.Cell, unit.Cell, EnemyRadius));
            int open = AssessHexTool.CountNeighbors(workspace.Map, row.Cell, false).Open;
            string distance = campaignTarget is { } target && HexRange.Distance(row.Cell, target) is { } hops ? hops.ToString(CultureInfo.InvariantCulture) : EmptyDash;
            string options = string.Join("; ", row.Options.Select(option => string.Create(CultureInfo.InvariantCulture, $"{Storage.StoredText.Of(option.Type)} (fee {option.Fee}, upkeep {option.Upkeep})")));
            return (IReadOnlyList<object?>)[workspace.View.Codes.Code(row.Cell), distance, enemies, open <= 3 ? "yes" : "no", row.CapacityLeft, row.Resumes ? "yes" : "no", options];
        });
        return string.Join('\n', MarkdownTables.Lines(["Hex", "To Campaign Target", $"Enemy Units Within {EnemyRadius}", "Chokepoint", "Capacity", "Resumes building", "Options"], [.. cells], [EmptyDash, EmptyDash, EmptyDash, EmptyDash, EmptyDash, EmptyDash, EmptyDash]));
    }
}
