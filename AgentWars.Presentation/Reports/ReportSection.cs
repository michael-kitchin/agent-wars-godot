using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Reports;

/// <summary>A titled group of report lines.</summary>
/// <remarks>
/// <para>Purpose: One side's losses and changes, or the Updates.</para>
/// <para>When to use: In <see cref="ReportText"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The title, such as "Your Losses".</param>
/// <param name="Owner">The side the section belongs to, or null for Updates.</param>
/// <param name="Lines">The lines.</param>
public sealed record ReportSection(string Title, Owner? Owner, ImmutableArray<ReportLine> Lines)
{
    /// <summary>The seat whose numbered flag stands before the title.</summary>
    /// <remarks>
    /// <para>Purpose: The reference flags an opponent's section title, and never the viewer's own ("Your Losses") or Neutral's.</para>
    /// <para>When to use: Set by the code that makes the section.</para>
    /// <para>Expected outcome: Null when the title names no other seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? FlagSeat { get; init; }

    /// <summary>The title as a toast writes it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>appendMapToastMessageBody</c> ends every toast title with a colon, as in "Your Losses:".</para>
    /// <para>When to use: When a toast draws the section.</para>
    /// <para>Expected outcome: The title with one colon at its end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ToastTitle => Title.EndsWith(':') ? Title : Title + ":";
}
