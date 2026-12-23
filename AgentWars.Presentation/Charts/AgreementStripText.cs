using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.Text;

namespace AgentWars.Presentation.Charts;

/// <summary>One line of an agreement tooltip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's AgreementTooltipLine.</para>
/// <para>When to use: In <see cref="AgreementTooltip.Lines"/>.</para>
/// <para>Expected outcome: A heading line of an agreement has a lead and is emphasized, and a detail is a bullet.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The text.</param>
/// <param name="Lead">A bold lead before the text, or null.</param>
/// <param name="Bullet">Whether it is a bullet.</param>
/// <param name="Emphasis">Whether it is emphasized.</param>
public sealed record AgreementTooltipLine(string Text, string? Lead, bool Bullet, bool Emphasis);

/// <summary>The tooltip of an agreement cell.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's AgreementTooltip.</para>
/// <para>When to use: When the pointer is over a cell.</para>
/// <para>Expected outcome: A heading and lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Heading">The heading.</param>
/// <param name="Lines">The lines.</param>
public sealed record AgreementTooltip(string Heading, ImmutableArray<AgreementTooltipLine> Lines);

/// <summary>The words of the agreement strip.</summary>
/// <remarks>
/// <para>Purpose: Ports agreementCellLabel, agreementCellShortLabel and agreementCellTooltip of the reference. The terms and reasons come from the host's own match, never from a recording.</para>
/// <para>When to use: By the charts dialog.</para>
/// <para>Expected outcome: Pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementStripText
{
    /// <summary>The label drawn in a wide cell.</summary>
    /// <remarks>
    /// <para>Purpose: The active count, the proposed count after a plus sign, and an exclamation mark for a breach.</para>
    /// <para>When to use: When a cell is wide enough.</para>
    /// <para>Expected outcome: Empty for a cell with no agreement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <returns>The label.</returns>
    public static string CellLabel(AgreementCell cell)
    {
        ArgumentNullException.ThrowIfNull(cell);
        return cell.ActiveCount == 0 && cell.ProposedCount == 0
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $"{cell.ActiveCount}{(cell.ProposedCount > 0 ? "+" + cell.ProposedCount.ToString(CultureInfo.InvariantCulture) : string.Empty)}{(cell.Breached ? "!" : string.Empty)}");
    }

    /// <summary>The label drawn in a narrow cell.</summary>
    /// <remarks>
    /// <para>Purpose: The active count and the breach mark only.</para>
    /// <para>When to use: When a cell is narrow.</para>
    /// <para>Expected outcome: Empty for a cell with no agreement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <returns>The label.</returns>
    public static string CellShortLabel(AgreementCell cell)
    {
        ArgumentNullException.ThrowIfNull(cell);
        return cell.ActiveCount == 0 && cell.ProposedCount == 0
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $"{cell.ActiveCount}{(cell.Breached ? "!" : string.Empty)}");
    }

    /// <summary>The tooltip of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A heading with the side and turn, then for each agreement a lead line and bullets for its terms, zone, decision, breach and the counterpart's record.</para>
    /// <para>When to use: When the pointer is over a cell.</para>
    /// <para>Expected outcome: "No matching agreements." for an empty cell.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="rowSeat">The row's side.</param>
    /// <param name="turn">The cell's turn.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="nameOf">Names a side.</param>
    /// <param name="displayText">Replaces side codes in a reason.</param>
    /// <returns>The tooltip.</returns>
    public static AgreementTooltip Tooltip(SeatId rowSeat, int turn, AgreementCell cell, Func<SeatId, string> nameOf, Func<string, string> displayText)
    {
        ArgumentNullException.ThrowIfNull(cell);
        ArgumentNullException.ThrowIfNull(nameOf);
        ArgumentNullException.ThrowIfNull(displayText);
        string heading = string.Create(CultureInfo.InvariantCulture, $"{nameOf(rowSeat)} (turn {turn})");
        return cell.Items.IsEmpty
            ? new AgreementTooltip(heading, [new AgreementTooltipLine("No matching agreements.", null, false, false)])
            : new AgreementTooltip(heading, [.. cell.Items.SelectMany(item => ItemLines(item, nameOf, displayText))]);
    }

    /// <summary>The lines of one agreement.</summary>
    /// <remarks>
    /// <para>Purpose: The lead line and its bullets.</para>
    /// <para>When to use: By <see cref="Tooltip"/>.</para>
    /// <para>Expected outcome: The terms always, and the others when they apply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static IEnumerable<AgreementTooltipLine> ItemLines(AgreementCellItem item, Func<SeatId, string> nameOf, Func<string, string> displayText)
    {
        CultureInfo culture = CultureInfo.InvariantCulture;
        string counterpart = nameOf(item.Counterpart);
        string against = item.Against is { } other ? ", against " + nameOf(other) : string.Empty;
        string head = string.Create(culture, $"{AgreementNames.Label(item.Kind)} with {counterpart}, turns {item.StartTurn} to {item.EndTurn}, {AgreementNames.Of(item.Standing)}, intent: {AgreementNames.Label(item.Intent)}{against}");
        List<string> details = ["Terms: " + item.Terms];
        if (!item.ZoneCodes.IsEmpty)
        {
            details.Add("Zone: " + string.Join(", ", item.ZoneCodes));
        }

        if (item.LatestDecision is { } decision)
        {
            string reason = decision.Reason.Length == 0 ? string.Empty : ": " + displayText(decision.Reason);
            details.Add(string.Create(culture, $"Decision on turn {decision.TurnNumber}: {AgreementNames.Of(decision.Decision)}{reason}"));
        }

        if (item.Breached)
        {
            details.Add(BreachText(item, counterpart));
        }

        if (item.CounterpartRecord.Kind == CounterpartRecordKind.Match)
        {
            details.Add(string.Create(culture, $"{counterpart} records it as #{item.CounterpartRecord.Id} ({AgreementNames.Of(item.CounterpartRecord.Standing!.Value)})"));
        }
        else if (item.CounterpartRecord.Kind == CounterpartRecordKind.None)
        {
            details.Add(counterpart + " records no matching agreement");
        }

        yield return new AgreementTooltipLine(head, string.Create(culture, $"Agreement #{item.Id}:"), false, true);
        foreach (string detail in details)
        {
            yield return new AgreementTooltipLine(detail, null, true, false);
        }
    }

    /// <summary>The breach sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the breach was.</para>
    /// <para>When to use: By <see cref="ItemLines"/>.</para>
    /// <para>Expected outcome: The attack and the decision joined by "and".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string BreachText(AgreementCellItem item, string counterpart)
    {
        List<string> parts = [];
        if (item.UnitsDestroyedByAttack > 0)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"destroyed {item.UnitsDestroyedByAttack} {Counted.Word(item.UnitsDestroyedByAttack, "unit", "units")} of {counterpart} by attack"));
        }

        if (item.DecidedBreakThisTurn)
        {
            parts.Add("decided to break it");
        }

        return "Breach this turn: " + string.Join(" and ", parts);
    }
}
