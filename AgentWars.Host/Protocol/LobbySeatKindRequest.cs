namespace AgentWars.Host.Protocol;

/// <summary>Changes who plays a seat.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: The host player only.</para>
/// <para>Expected outcome: The seat changes, or the request is rejected.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Becomes">The new kind.</param>
/// <param name="Confirmed">Whether the sender accepts that the player who holds the seat loses it.</param>
public sealed record LobbySeatKindRequest(int Seat, LobbySeatKind Becomes, bool Confirmed) : LobbyRequest;
