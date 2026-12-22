using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>A seat that a returning player got back.</summary>
/// <remarks>
/// <para>Purpose: Tells the session which seat changed hands and which connection held it before, so that the swap can be finished in one step.</para>
/// <para>When to use: Returned by <see cref="SeatClaims.Return"/>.</para>
/// <para>Expected outcome: Never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Previous">The connection that held it, which the host may still count as alive, or null when the seat was vacant.</param>
internal sealed record ReturnedSeat(SeatId Seat, ClientConnection? Previous);
