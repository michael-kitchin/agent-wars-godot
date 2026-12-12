namespace AgentWars.Core.Seats;

/// <summary>Who controls a seat.</summary>
/// <remarks>
/// <para>Purpose: Tells the host whether a seat is claimed by a client or consulted through a commander.</para>
/// <para>When to use: Set once when the seat list is made, and read wherever the two kinds differ.</para>
/// <para>Expected outcome: Every seat has exactly one kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SeatKind
{
    /// <summary>A person plays the seat through a client, and the seat can be vacant.</summary>
    Human,

    /// <summary>A commander plans the seat's orders on the host, and the seat is never vacant.</summary>
    Ai,
}
