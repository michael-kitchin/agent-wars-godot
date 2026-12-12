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
    /// <remarks>
    /// <para>Purpose: Marks a seat that a client can claim and that commits through a Ready request.</para>
    /// <para>When to use: For each seat a person plays, on any machine.</para>
    /// <para>Expected outcome: The seat is vacant until it is claimed, and again after its client drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Human,

    /// <summary>A commander plans the seat's orders on the host, and the seat is never vacant.</summary>
    /// <remarks>
    /// <para>Purpose: Marks a seat the host consults through the commander pool each turn.</para>
    /// <para>When to use: For each seat a commander plays.</para>
    /// <para>Expected outcome: The seat commits every turn, with no orders if its commander fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ai,
}
