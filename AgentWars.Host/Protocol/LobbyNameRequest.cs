namespace AgentWars.Host.Protocol;

/// <summary>Changes the name a player is shown with.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: Any player.</para>
/// <para>Expected outcome: The name is cleaned and kept.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The new name.</param>
public sealed record LobbyNameRequest(string Name) : LobbyRequest;
