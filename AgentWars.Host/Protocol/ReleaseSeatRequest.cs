using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>The host's request to open the seat of a player who is away.</summary>
/// <remarks>
/// <para>Purpose: A player who dropped and is not coming back should not keep the seat for ever. It opens the seat to anyone and ends the token of the player who held it.</para>
/// <para>When to use: By the person in control of the host, for a seat whose player is away.</para>
/// <para>Expected outcome: The seat is vacant and follows its standing orders until somebody claims it, or a rejection when the sender is not in control, the seat has no player, or the player is connected.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat to open. The request names a seat and never a player, so no player's ID is ever sent to another client.</param>
public sealed record ReleaseSeatRequest(SeatId Seat) : ClientMessage;
