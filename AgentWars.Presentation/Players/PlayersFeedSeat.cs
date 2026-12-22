using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Players;

/// <summary>One seat of the match view.</summary>
/// <remarks>
/// <para>Purpose: Says whether the seat is an AI side and what its side is called.</para>
/// <para>When to use: Built by a thin adapter in the client from a host message, and read by <see cref="PlayersFeedModel"/>.</para>
/// <para>Expected outcome: An immutable record that holds no decision.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat's number.</param>
/// <param name="IsAi">Whether the view shows the seat as an AI seat. A seat that the stand-in plays shows as human.</param>
/// <param name="SideName">The side's name, such as its region.</param>
/// <param name="Nickname">The seat's nickname, or null.</param>
/// <param name="KnockedOut">Whether the seat is out of the match.</param>
/// <param name="Name">The name that the top bar, the chat and the battle banner use for the seat, or null when the feed has not got it.</param>
public sealed record PlayersFeedSeat(int Seat, bool IsAi, string SideName, string? Nickname, bool KnockedOut, string? Name = null);
