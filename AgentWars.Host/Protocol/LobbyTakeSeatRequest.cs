namespace AgentWars.Host.Protocol;

/// <summary>Asks for an open seat.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: Any player.</para>
/// <para>Expected outcome: The seat is the player's and a token is sent, or the request is rejected.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat number.</param>
public sealed record LobbyTakeSeatRequest(int Seat) : LobbyRequest;
