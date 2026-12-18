using AgentWars.Core.Seats;

namespace AgentWars.Host.Connections;

/// <summary>What the register knows about one player at one moment.</summary>
/// <remarks>
/// <para>Purpose: A copy that can be read without the register's lock.</para>
/// <para>When to use: Returned by <see cref="PlayerRegister.Players"/>.</para>
/// <para>Expected outcome: Never changes after it is made.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The player's ID.</param>
/// <param name="Name">The player's cleaned name.</param>
/// <param name="Order">The place in the order of sign-in, from 1.</param>
/// <param name="Connected">Whether the player has a connection now.</param>
/// <param name="HasToken">Whether the player holds a token, which is when they hold a seat.</param>
/// <param name="Seat">The seat that is kept for the player, or null. Never sent to another client.</param>
public sealed record PlayerSnapshot(string Id, string Name, long Order, bool Connected, bool HasToken, SeatId? Seat = null);
