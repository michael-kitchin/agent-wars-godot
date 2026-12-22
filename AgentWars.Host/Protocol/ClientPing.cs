namespace AgentWars.Host.Protocol;

/// <summary>A heartbeat ping from a client.</summary>
/// <remarks>
/// <para>Purpose: Lets the host know that the client is there even when the player does nothing, and lets the client measure its round trip.</para>
/// <para>When to use: Every 5 seconds on a connection over a network, never on one inside the process.</para>
/// <para>Expected outcome: The host answers with a <see cref="HostPong"/> that repeats the sequence number, without waiting for its event loop.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sequence">The number of this ping on its connection.</param>
public sealed record ClientPing(long Sequence) : ClientMessage;
