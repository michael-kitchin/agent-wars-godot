namespace AgentWars.Host.Transports;

/// <summary>What a connection has received so far, for the heartbeat.</summary>
/// <remarks>
/// <para>Purpose: Lets the heartbeat treat any received byte as a sign of life, so a big message over a slow line does not look like silence, while still seeing that a line has begun and not ended.</para>
/// <para>When to use: Read from <see cref="ITransport{TOutgoing, TIncoming}.Progress"/> at each tick of the heartbeat.</para>
/// <para>Expected outcome: <see cref="Total"/> only grows. <see cref="Partial"/> is true while some bytes of a line wait for the rest of it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Total">All bytes received since the connection began.</param>
/// <param name="Partial">Whether the bytes of a line that has not ended are held.</param>
public readonly record struct ReceiveProgress(long Total, bool Partial);
