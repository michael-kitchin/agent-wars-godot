namespace AgentWars.Host.Protocol;

/// <summary>A heartbeat ping from the host.</summary>
/// <remarks>
/// <para>Purpose: Proves to the client that the host is there, and lets the host measure the round trip of the connection.</para>
/// <para>When to use: Every 5 seconds on a connection over a network, never on one inside the process.</para>
/// <para>Expected outcome: The client answers with a <see cref="ClientPong"/> that repeats the sequence number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sequence">The number of this ping on its connection.</param>
public sealed record HostPing(long Sequence) : HostMessage;
