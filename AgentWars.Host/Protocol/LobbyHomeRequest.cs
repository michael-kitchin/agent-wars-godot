namespace AgentWars.Host.Protocol;

/// <summary>Picks a home region for a seat.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: The holder of a seat for its own seat, and the host player for any seat.</para>
/// <para>Expected outcome: The home is kept, or the request is rejected when the home is taken, not on the map or fixed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat, or 0 for the seat the sender holds.</param>
/// <param name="HomeId">The home region, or null to clear it.</param>
public sealed record LobbyHomeRequest(int Seat, string? HomeId) : LobbyRequest;
