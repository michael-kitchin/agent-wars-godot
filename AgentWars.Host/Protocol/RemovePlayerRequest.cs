using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>The host's request to remove the player who holds a seat.</summary>
/// <remarks>
/// <para>Purpose: Takes a seat away from a player, whether they are connected or away. It opens the seat to anyone and ends the removed player's token. A connected player's connection is closed.</para>
/// <para>When to use: By the person in control of the host, after the player's confirmation.</para>
/// <para>Expected outcome: The seat is vacant and follows its standing orders until somebody claims it. The removed player may sign in again as a new player. A rejection when the sender is not in control, the seat has no player, or it is the host's own seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat whose player is removed.</param>
public sealed record RemovePlayerRequest(SeatId Seat) : ClientMessage;
