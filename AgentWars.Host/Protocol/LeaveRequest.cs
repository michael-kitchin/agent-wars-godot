namespace AgentWars.Host.Protocol;

/// <summary>A client's notice that its player is leaving.</summary>
/// <remarks>
/// <para>Purpose: Lets the host see at once that the player has gone, with no wait for a heartbeat to fail. The seat and the player's token are kept, as after any other drop, so the player can come back.</para>
/// <para>When to use: By a client whose player leaves the match on purpose, before it closes the connection.</para>
/// <para>Expected outcome: The host handles it as a drop of that connection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LeaveRequest : ClientMessage;
