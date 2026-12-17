using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Charts;

/// <summary>How old a commander's report on a side is.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's ReportAge. A fresh report is drawn solid, an old one dashed, and a missing one as "no report".</para>
/// <para>When to use: In <see cref="RelationshipRow.Age"/>.</para>
/// <para>Expected outcome: One of three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ReportAge
{
    /// <summary>Reported within the last turns.</summary>
    Fresh,

    /// <summary>Reported more than <see cref="RelationshipRules.OldAfterTurns"/> turns ago.</summary>
    Old,

    /// <summary>Never reported.</summary>
    None,
}

/// <summary>One commander's report on one side, as a row of a relationship card.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's RelationshipRow.</para>
/// <para>When to use: Built by <see cref="RelationshipRules.Rows"/>.</para>
/// <para>Expected outcome: An immutable value. A score or stance the commander never gave is null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record RelationshipRow
{
    /// <summary>The commander.</summary>
    /// <remarks>
    /// <para>Purpose: A fact of the row that the relationship card draws.</para>
    /// <para>When to use: Set by <see cref="RelationshipRules.Rows"/>.</para>
    /// <para>Expected outcome: Fixed once the row is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId Reporter { get; init; }

    /// <summary>The stance, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A fact of the row that the relationship card draws.</para>
    /// <para>When to use: Set by <see cref="RelationshipRules.Rows"/>.</para>
    /// <para>Expected outcome: Fixed once the row is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Stance? Stance { get; init; }

    /// <summary>The trust, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A fact of the row that the relationship card draws.</para>
    /// <para>When to use: Set by <see cref="RelationshipRules.Rows"/>.</para>
    /// <para>Expected outcome: Fixed once the row is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? Trust { get; init; }

    /// <summary>The threat, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A fact of the row that the relationship card draws.</para>
    /// <para>When to use: Set by <see cref="RelationshipRules.Rows"/>.</para>
    /// <para>Expected outcome: Fixed once the row is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? Threat { get; init; }

    /// <summary>The hexes the reporter took from the subject in the window, or null when none of those turns is known.</summary>
    /// <remarks>
    /// <para>Purpose: A fact of the row that the relationship card draws.</para>
    /// <para>When to use: Set by <see cref="RelationshipRules.Rows"/>.</para>
    /// <para>Expected outcome: Fixed once the row is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? HexesTaken { get; init; }

    /// <summary>The turn of the report, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A fact of the row that the relationship card draws.</para>
    /// <para>When to use: Set by <see cref="RelationshipRules.Rows"/>.</para>
    /// <para>Expected outcome: Fixed once the row is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? ReportedTurn { get; init; }

    /// <summary>How old the report is.</summary>
    /// <remarks>
    /// <para>Purpose: A fact of the row that the relationship card draws.</para>
    /// <para>When to use: Set by <see cref="RelationshipRules.Rows"/>.</para>
    /// <para>Expected outcome: Fixed once the row is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ReportAge Age { get; init; }
}

/// <summary>One cell of the stance strip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's StripCell.</para>
/// <para>When to use: In <see cref="StanceStripRow.Cells"/>.</para>
/// <para>Expected outcome: A null stance is an empty outline. A report that was not made this turn is drawn lighter.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Stance">The stance, or null for no report.</param>
/// <param name="ReportedThisTurn">Whether the commander reported it at this turn.</param>
public sealed record StanceStripCell(Stance? Stance, bool ReportedThisTurn);

/// <summary>One commander's row of the stance strip.</summary>
/// <remarks>
/// <para>Purpose: A reporter and one cell for each recorded turn.</para>
/// <para>When to use: In <see cref="StanceStrip.Rows"/>.</para>
/// <para>Expected outcome: One cell for each turn of the strip.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reporter">The commander.</param>
/// <param name="Cells">The cells, in turn order.</param>
public sealed record StanceStripRow(SeatId Reporter, ImmutableArray<StanceStripCell> Cells);

/// <summary>The stance strip for one subject.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's RelationshipStrip.</para>
/// <para>When to use: Built by <see cref="RelationshipRules.Strip"/>.</para>
/// <para>Expected outcome: One row for each AI commander other than the subject.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turns">The recorded turns.</param>
/// <param name="Rows">One row for each reporter.</param>
public sealed record StanceStrip(ImmutableArray<int> Turns, ImmutableArray<StanceStripRow> Rows);

/// <summary>A point of the spoke graph, relative to its center.</summary>
/// <remarks>
/// <para>Purpose: Where a reporter sits on the ring.</para>
/// <para>When to use: Built by <see cref="RelationshipRules.SpokePositions"/>.</para>
/// <para>Expected outcome: Screen coordinates, with y down.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The horizontal offset.</param>
/// <param name="Y">The vertical offset.</param>
public readonly record struct SpokePoint(double X, double Y);
