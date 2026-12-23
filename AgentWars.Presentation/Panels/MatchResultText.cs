using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Panels;

/// <summary>The words of the result screen's Result section.</summary>
/// <remarks>
/// <para>Purpose: Holds what the new-game screen shows for a finished match: the heading, the turn and date line, the result line, the seats' rows and the model cost.</para>
/// <para>When to use: Returned by <see cref="MatchResults.Build"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Heading">The sentence of <see cref="EndDialogs.MatchOver"/>.</param>
/// <param name="DateLine">"Turn N · date", or "Turn N" when there is no date.</param>
/// <param name="Line">The result line as runs, empty when the match has none.</param>
public sealed record MatchResultText(string Heading, string DateLine, ImmutableArray<ResultRun> Line)
{
    /// <summary>The seat whose numbered flag stands before the heading.</summary>
    /// <remarks>
    /// <para>Purpose: The heading "{side} wins." shows the winner's flag, because a flag goes beside every seat name.</para>
    /// <para>When to use: When the heading is painted.</para>
    /// <para>Expected outcome: Null when the heading names no side, as for "You placed 2nd of 3." and "No side won.".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? WinnerSeat { get; init; }

    /// <summary>One row for each seat, best place first.</summary>
    /// <remarks>
    /// <para>Purpose: The standings under the result line.</para>
    /// <para>When to use: When the Result section is painted.</para>
    /// <para>Expected outcome: Empty for a view with no result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<StandingRow> Rows { get; init; } = [];

    /// <summary>The sum of every seat's model cost, as dollars.</summary>
    /// <remarks>
    /// <para>Purpose: The total line under the rows.</para>
    /// <para>When to use: When the Result section is painted.</para>
    /// <para>Expected outcome: "$0.00" when no commander cost anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string TotalCost { get; init; } = "$0.00";
}
