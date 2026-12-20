namespace AgentWars.Presentation.Panels;

/// <summary>Whether the person of a human seat is there.</summary>
/// <remarks>
/// <para>Purpose: The top bar and the Ready button treat a person who is away, or a seat nobody took, as a seat that holds nothing up.</para>
/// <para>When to use: In a <see cref="SeatReadiness"/>.</para>
/// <para>Expected outcome: Present, away or vacant.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SeatPresence
{
    /// <summary>The person is connected, or the seat is not a network seat.</summary>
    Present,

    /// <summary>The person dropped, and the seat plays its standing orders.</summary>
    Away,

    /// <summary>Nobody holds the seat.</summary>
    Vacant,
}
