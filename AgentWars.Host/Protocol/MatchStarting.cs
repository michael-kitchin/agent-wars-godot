namespace AgentWars.Host.Protocol;

/// <summary>Tells a client in the lobby that the match begins and which seat it holds.</summary>
/// <remarks>
/// <para>Purpose: The lobby ends and the match's session takes over the same connection. The client loads the map behind its loading screen while the session starts, and learns its seat in the new numbering, which differs from the lobby's when an earlier seat was left out.</para>
/// <para>When to use: Once to each connection, before the match's session sends it a view.</para>
/// <para>Expected outcome: The client's next messages come from the match. A client with no seat gets a null seat and may only watch the player list.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapId">The map of the match.</param>
/// <param name="Seat">The seat number the client holds in the match, or null for a client with no seat.</param>
public sealed record MatchStarting(string MapId, int? Seat) : HostMessage;
