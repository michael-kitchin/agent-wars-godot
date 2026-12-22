namespace AgentWars.Host.Protocol;

/// <summary>Asks to open or close the door to other computers.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: The host player only.</para>
/// <para>Expected outcome: The host carries it out and the state says whether the door is open.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Open">True to open.</param>
public sealed record LobbyOpenRequest(bool Open) : LobbyRequest;
