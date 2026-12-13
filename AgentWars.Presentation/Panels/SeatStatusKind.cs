namespace AgentWars.Presentation.Panels;

/// <summary>The status that a seat's chip shows.</summary>
/// <remarks>
/// <para>Purpose: Names the four statuses of the top bar.</para>
/// <para>When to use: Read from <see cref="TopBarChip.Status"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SeatStatusKind
{
    /// <summary>The seat is planning.</summary>
    /// <remarks>
    /// <para>Purpose: A human seat that has not pressed Ready.</para>
    /// <para>When to use: For such a seat.</para>
    /// <para>Expected outcome: The word Planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Planning,

    /// <summary>The seat is ready.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that pressed Ready, or an AI that answered.</para>
    /// <para>When to use: For such a seat.</para>
    /// <para>Expected outcome: The word Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ready,

    /// <summary>An AI seat that is still planning.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the time it has taken.</para>
    /// <para>When to use: For an AI seat that is not ready.</para>
    /// <para>Expected outcome: The word Thinking with a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Thinking,

    /// <summary>The seat is out of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Comes from the view, never from the seat's phase.</para>
    /// <para>When to use: For a seat with a knockout.</para>
    /// <para>Expected outcome: The words Knocked out, and a muted chip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    KnockedOut,
}
