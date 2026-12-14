using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Panels;

/// <summary>One choice of the View as dropdown.</summary>
/// <remarks>
/// <para>Purpose: The observer picks every side or one seat.</para>
/// <para>When to use: Listed by <see cref="TopBarModel.ViewAs"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat, or null for All sides.</param>
/// <param name="Label">The text.</param>
/// <param name="IsEnabled">Whether it can be chosen. A knocked-out seat is disabled.</param>
public sealed record ViewAsChoice(SeatId? Seat, string Label, bool IsEnabled)
{
    /// <summary>Whether the observer looks as this choice now.</summary>
    /// <remarks>
    /// <para>Purpose: The dropdown shows the current side.</para>
    /// <para>When to use: When the dropdown is filled.</para>
    /// <para>Expected outcome: True for exactly one choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsCurrent { get; init; }
}
