namespace AgentWars.Host.Protocol;

/// <summary>Names the commander of an AI seat.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: The host player only.</para>
/// <para>Expected outcome: The name and model are kept. A key never travels in a lobby message.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Name">The name the seat is shown with.</param>
/// <param name="Model">The model, or null for the built-in commander.</param>
public sealed record LobbyCommanderRequest(int Seat, string Name, string? Model) : LobbyRequest;
