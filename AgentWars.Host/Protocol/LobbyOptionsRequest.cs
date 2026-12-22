namespace AgentWars.Host.Protocol;

/// <summary>Changes the options of the match.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: The host player only, in a lobby of a new match.</para>
/// <para>Expected outcome: The options are kept when every value is offered.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Settings">The new options.</param>
public sealed record LobbyOptionsRequest(LobbySettings Settings) : LobbyRequest;
