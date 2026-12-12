using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>Asks to take a vacant human seat.</summary>
/// <remarks>
/// <para>Purpose: The only request that names a seat. Every later request is for the seat the connection holds.</para>
/// <para>When to use: First, after connecting, and again after a drop.</para>
/// <para>Expected outcome: A seat view on success, or a rejection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat to claim.</param>
public sealed record ClaimSeatRequest(SeatId Seat) : ClientMessage;
