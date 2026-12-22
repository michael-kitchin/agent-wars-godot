namespace AgentWars.Host.Protocol;

/// <summary>Gives up the seat the player holds.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: Any player with a seat.</para>
/// <para>Expected outcome: The seat is open and the token ends.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbyLeaveSeatRequest() : LobbyRequest;
