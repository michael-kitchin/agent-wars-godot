namespace AgentWars.Presentation.Panels;

/// <summary>The status that a seat's chip shows.</summary>
/// <remarks>
/// <para>Purpose: Names the statuses of the top bar.</para>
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

    /// <summary>The seat's person dropped.</summary>
    /// <remarks>
    /// <para>Purpose: A person's seat that plays its standing orders until they rejoin.</para>
    /// <para>When to use: For a network seat whose person is away.</para>
    /// <para>Expected outcome: The words Away and standing orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Away,

    /// <summary>A stand-in commander plays the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the seat is a person's, played by the stand-in until they return.</para>
    /// <para>When to use: For a network seat that the stand-in plays.</para>
    /// <para>Expected outcome: The words Stand-in playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StandIn,

    /// <summary>Nobody holds the seat.</summary>
    /// <remarks>
    /// <para>Purpose: A human seat that no player took.</para>
    /// <para>When to use: For such a seat.</para>
    /// <para>Expected outcome: The words Vacant seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Vacant,

    /// <summary>The seat is out of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Comes from the view, never from the seat's phase.</para>
    /// <para>When to use: For a seat with a knockout.</para>
    /// <para>Expected outcome: The words Knocked out, and a muted chip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    KnockedOut,
}
