namespace AgentWars.Host.Protocol;

/// <summary>Changes the map.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: The host player only, in a lobby of a new match.</para>
/// <para>Expected outcome: The map changes and every seat is opened, or the request is rejected.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapId">The new map.</param>
/// <param name="Confirmed">Whether the sender accepts that players lose their seats.</param>
public sealed record LobbyMapRequest(string MapId, bool Confirmed) : LobbyRequest;
