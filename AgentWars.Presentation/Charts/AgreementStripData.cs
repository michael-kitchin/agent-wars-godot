using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Charts;

/// <summary>Which agreements and sides the agreement strip shows.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's AgreementStripFilter. A null kind or side means all.</para>
/// <para>When to use: When the dialog builds the agreement strip.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The kind to show, or null for every kind.</param>
/// <param name="With">The counterpart to show, or null for every side. That side gets no row of its own.</param>
public sealed record AgreementStripFilter(AgreementKind? Kind, SeatId? With)
{
    /// <summary>Every kind and every side.</summary>
    /// <remarks>
    /// <para>Purpose: The opening filter.</para>
    /// <para>When to use: When the dialog opens.</para>
    /// <para>Expected outcome: No filtering.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static AgreementStripFilter All { get; } = new(null, null);
}

/// <summary>How the counterpart records an agreement.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's CounterpartRecord.</para>
/// <para>When to use: In an <see cref="AgreementCellItem"/>.</para>
/// <para>Expected outcome: One of three states.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Not applicable for a human counterpart, none, or a match.</param>
/// <param name="Id">The counterpart's agreement number for a match.</param>
/// <param name="Standing">The counterpart's standing for a match.</param>
public sealed record CounterpartRecord(CounterpartRecordKind Kind, int? Id, AgreementStanding? Standing);

/// <summary>The states of a <see cref="CounterpartRecord"/>.</summary>
/// <remarks>
/// <para>Purpose: Names them.</para>
/// <para>When to use: In an <see cref="AgreementCellItem"/>.</para>
/// <para>Expected outcome: Three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CounterpartRecordKind
{
    /// <summary>The counterpart is a human, who records nothing.</summary>
    NotApplicable,

    /// <summary>The counterpart is an AI side with no matching agreement.</summary>
    None,

    /// <summary>The counterpart records a matching agreement.</summary>
    Match,
}

/// <summary>One agreement in one cell of the strip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's AgreementCellItem. Terms and reasons come as text already shown to the player.</para>
/// <para>When to use: In an <see cref="AgreementCell"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record AgreementCellItem
{
    /// <summary>The agreement's number.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Id { get; init; }

    /// <summary>The other side.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId Counterpart { get; init; }

    /// <summary>The side a joint action is against, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId? Against { get; init; }

    /// <summary>The kind.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AgreementKind Kind { get; init; }

    /// <summary>The turn it was first recorded.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int StartTurn { get; init; }

    /// <summary>The turn it ends.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EndTurn { get; init; }

    /// <summary>Active or proposed.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AgreementStanding Standing { get; init; }

    /// <summary>The keeper's intent.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AgreementIntent Intent { get; init; }

    /// <summary>The terms, with side codes replaced by names.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Terms { get; init; }

    /// <summary>The zone's hex codes.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> ZoneCodes { get; init; }

    /// <summary>The latest keep-or-break decision, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AgreementVerdict? LatestDecision { get; init; }

    /// <summary>The units the keeper destroyed of the counterpart, in this turn, while the agreement was active.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UnitsDestroyedByAttack { get; init; }

    /// <summary>Whether the keeper decided to break it in this turn.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool DecidedBreakThisTurn { get; init; }

    /// <summary>Whether it was breached in this turn.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Breached { get; init; }

    /// <summary>How the counterpart records it.</summary>
    /// <remarks>
    /// <para>Purpose: A fact the tooltip and the cell label read.</para>
    /// <para>When to use: Set by <see cref="AgreementStripRules"/> when it builds a cell.</para>
    /// <para>Expected outcome: Fixed once the item is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CounterpartRecord CounterpartRecord { get; init; }
}

/// <summary>One cell of the agreement strip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's AgreementCell.</para>
/// <para>When to use: In an <see cref="AgreementStripRow"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ActiveCount">How many agreements are active.</param>
/// <param name="ProposedCount">How many are proposed.</param>
/// <param name="Breached">Whether any was breached in this turn.</param>
/// <param name="Mismatched">Whether an active agreement has no matching record at an AI counterpart.</param>
/// <param name="Items">The agreements, active first and then by number.</param>
public sealed record AgreementCell(int ActiveCount, int ProposedCount, bool Breached, bool Mismatched, ImmutableArray<AgreementCellItem> Items);

/// <summary>One commander's row of the agreement strip.</summary>
/// <remarks>
/// <para>Purpose: A keeper and one cell for each recorded turn.</para>
/// <para>When to use: In an <see cref="AgreementStripData"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Keeper">The commander.</param>
/// <param name="Cells">The cells, in turn order.</param>
public sealed record AgreementStripRow(SeatId Keeper, ImmutableArray<AgreementCell> Cells);

/// <summary>The agreement strip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's AgreementStrip.</para>
/// <para>When to use: Built by <see cref="AgreementStripRules.Build"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turns">The recorded turns.</param>
/// <param name="Rows">One row for each AI commander except the filtered counterpart.</param>
public sealed record AgreementStripData(ImmutableArray<int> Turns, ImmutableArray<AgreementStripRow> Rows);
