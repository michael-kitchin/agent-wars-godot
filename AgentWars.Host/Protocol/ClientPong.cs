namespace AgentWars.Host.Protocol;

/// <summary>A client's answer to the host's heartbeat ping.</summary>
/// <remarks>
/// <para>Purpose: Tells the host that the connection is alive, and lets the host measure the round trip for the Players tab.</para>
/// <para>When to use: At once, from the client's read loop, for each <see cref="HostPing"/>.</para>
/// <para>Expected outcome: The host matches the sequence number against its last ping. A number that does not match is ignored.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sequence">The sequence number of the ping that is answered.</param>
public sealed record ClientPong(long Sequence) : ClientMessage;
