using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Panels;

/// <summary>One seat's row in the end-of-match standings.</summary>
/// <remarks>
/// <para>Purpose: Holds the finished words, so the screen paints them without joining anything.</para>
/// <para>When to use: In <see cref="MatchResultText.Rows"/>.</para>
/// <para>Expected outcome: An immutable value. A human seat has no commander parts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Place">The seat's place, or null when it has none.</param>
/// <param name="Name">The side's name, with " (you)" on the viewer's own row.</param>
/// <param name="Status">"Winner", "Out, turn N" or the city hexes.</param>
public sealed record StandingRow(SeatId Seat, int? Place, string Name, string Status)
{
    /// <summary>The place as text.</summary>
    /// <remarks>
    /// <para>Purpose: The left column.</para>
    /// <para>When to use: When the row is painted.</para>
    /// <para>Expected outcome: The number, or an en dash for a seat with no place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string PlaceText => Place?.ToString(CultureInfo.InvariantCulture) ?? "–";

    /// <summary>The commander summary, or null for a human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Model, effort and doctrine.</para>
    /// <para>When to use: First part of <see cref="CommanderLine"/>.</para>
    /// <para>Expected outcome: Null hides the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Summary { get; init; }

    /// <summary>"N consultations", or null.</summary>
    /// <remarks>
    /// <para>Purpose: The second part of the commander line.</para>
    /// <para>When to use: By <see cref="CommanderLine"/>.</para>
    /// <para>Expected outcome: Null for a seat with no commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Consultations { get; init; }

    /// <summary>"m:ss thinking", or null.</summary>
    /// <remarks>
    /// <para>Purpose: The third part of the commander line.</para>
    /// <para>When to use: By <see cref="CommanderLine"/>.</para>
    /// <para>Expected outcome: Null for a seat with no commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? ThinkTime { get; init; }

    /// <summary>The seat's cost as dollars, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The last part of the commander line.</para>
    /// <para>When to use: By <see cref="CommanderLine"/>.</para>
    /// <para>Expected outcome: Null for a seat with no commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Cost { get; init; }

    /// <summary>The commander line under the name, or null for a seat that shows none.</summary>
    /// <remarks>
    /// <para>Purpose: The reference joins the summary, the count, the time and the cost with single spaces.</para>
    /// <para>When to use: When the row is painted.</para>
    /// <para>Expected outcome: The parts that exist, or null when none does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? CommanderLine => Summary is null && Consultations is null && ThinkTime is null && Cost is null
        ? null
        : string.Join(' ', new[] { Summary, Consultations, ThinkTime, Cost }.Where(part => part is not null));

    /// <summary>The "Knocked out by" line as runs, empty when no seat is credited.</summary>
    /// <remarks>
    /// <para>Purpose: Names the credited side with its flag.</para>
    /// <para>When to use: When the row is painted.</para>
    /// <para>Expected outcome: Empty, or the words and a side run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ResultRun> KnockedOutBy { get; init; } = [];
}
