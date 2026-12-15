using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>One tab of the message window.</summary>
/// <remarks>
/// <para>Purpose: Electron's `CommanderMessageTab`: an opponent, whether it is on, what it said or why it said nothing.</para>
/// <para>When to use: In <see cref="MessageTabs"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The opponent's side.</param>
/// <param name="Label">The name on the tab.</param>
public sealed record MessageTab(SeatId Seat, string Label)
{
    /// <summary>Whether the tab can be chosen.</summary>
    /// <remarks>
    /// <para>Purpose: A tab starts off and turns on when its opponent says something or when the reason for its silence is known.</para>
    /// <para>When to use: By the window.</para>
    /// <para>Expected outcome: False at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Enabled { get; init; }

    /// <summary>What the opponent said.</summary>
    /// <remarks>
    /// <para>Purpose: The body of the tab.</para>
    /// <para>When to use: By the window.</para>
    /// <para>Expected outcome: Null until it speaks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderDispatch? Spoken { get; init; }

    /// <summary>Why the opponent said nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The one line a silent tab shows.</para>
    /// <para>When to use: By the window.</para>
    /// <para>Expected outcome: Null while the tab has words or no reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Absence { get; init; }

    /// <summary>Whether the last consult ended with no words.</summary>
    /// <remarks>
    /// <para>Purpose: Such a tab stays off.</para>
    /// <para>When to use: By <see cref="AbsenceText"/>.</para>
    /// <para>Expected outcome: False at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ConsultedWithoutProse { get; init; }
}
