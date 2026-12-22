namespace AgentWars.Host.Protocol;

/// <summary>Asks the host to start the match.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: The person in control.</para>
/// <para>Expected outcome: The match starts when nothing holds it back, or the request is rejected.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Confirmed">Whether the sender confirms that empty human seats are left out.</param>
public sealed record LobbyStartRequest(bool Confirmed) : LobbyRequest;
