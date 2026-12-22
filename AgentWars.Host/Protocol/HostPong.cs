namespace AgentWars.Host.Protocol;

/// <summary>The host's answer to a client's heartbeat ping.</summary>
/// <remarks>
/// <para>Purpose: Lets the client see that the host hears it, and measure its own round trip.</para>
/// <para>When to use: At once, from the host's read loop, for each <see cref="ClientPing"/>.</para>
/// <para>Expected outcome: The client matches the sequence number against its last ping.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sequence">The sequence number of the ping that is answered.</param>
public sealed record HostPong(long Sequence) : HostMessage;
