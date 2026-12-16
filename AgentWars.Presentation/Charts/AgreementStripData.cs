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
/// <param name="Id">The agreement's number.</param>
/// <param name="Counterpart">The other side.</param>
/// <param name="Against">The side a joint action is against, or null.</param>
/// <param name="Kind">The kind.</param>
/// <param name="StartTurn">The turn it was first recorded.</param>
/// <param name="EndTurn">The turn it ends.</param>
/// <param name="Standing">Active or proposed.</param>
/// <param name="Intent">The keeper's intent.</param>
/// <param name="Terms">The terms, with side codes replaced by names.</param>
/// <param name="ZoneCodes">The zone's hex codes.</param>
/// <param name="LatestDecision">The latest keep-or-break decision, or null.</param>
/// <param name="UnitsDestroyedByAttack">The units the keeper destroyed of the counterpart, in this turn, while the agreement was active.</param>
/// <param name="DecidedBreakThisTurn">Whether the keeper decided to break it in this turn.</param>
/// <param name="Breached">Whether it was breached in this turn.</param>
/// <param name="CounterpartRecord">How the counterpart records it.</param>
public sealed record AgreementCellItem(int Id, SeatId Counterpart, SeatId? Against, AgreementKind Kind, int StartTurn, int EndTurn, AgreementStanding Standing, AgreementIntent Intent, string Terms, ImmutableArray<string> ZoneCodes, AgreementVerdict? LatestDecision, int UnitsDestroyedByAttack, bool DecidedBreakThisTurn, bool Breached, CounterpartRecord CounterpartRecord);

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
