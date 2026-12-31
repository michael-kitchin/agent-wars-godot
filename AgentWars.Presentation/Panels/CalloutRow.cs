using AgentWars.Core.Seats;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Panels;

/// <summary>One row of the stack callout.</summary>
/// <remarks>
/// <para>Purpose: A unit of the hex with the words to show and whether it can be toggled.</para>
/// <para>When to use: Listed by <see cref="StackCalloutModel.Rows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Text">The unit's name, or "{side} · {unit}" for another seat's unit in a match of three or more seats.</param>
/// <param name="SeatFlag">The seat whose numbered flag goes before the text, or null.</param>
/// <param name="HasToggle">Whether the row has a toggle: this seat's units that are not aboard a carrier.</param>
/// <param name="IsSelected">Whether the unit is selected.</param>
public sealed record CalloutRow(BoardUnit Unit, string Text, SeatId? SeatFlag, bool HasToggle, bool IsSelected)
{
    /// <summary>Gets the icon of the weather that may wear the unit down.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the viewer's own unit that would roll for attrition if the turn ended now.</para>
    /// <para>When to use: With step losses and the weather bonus on.</para>
    /// <para>Expected outcome: Null for a unit that is not exposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Tooltips.TipIcon? WeatherMark { get; init; }

    /// <summary>Gets the mark of the unit's damage.</summary>
    /// <remarks>
    /// <para>Purpose: A check, or one or two crosses in yellow or red, after the name, by <see cref="DamageMarks.Of"/>.</para>
    /// <para>When to use: With step losses on, on every row of a world map callout.</para>
    /// <para>Expected outcome: <see cref="Tooltips.TipIcon.None"/> with step losses off and in a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Tooltips.TipIcon DamageMark { get; init; }
}
