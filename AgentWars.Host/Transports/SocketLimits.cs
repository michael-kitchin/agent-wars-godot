namespace AgentWars.Host.Transports;

/// <summary>The size limits of the socket transport.</summary>
/// <remarks>
/// <para>Purpose: Keeps one client from making the host buffer an unbounded line.</para>
/// <para>When to use: Read by <see cref="SocketTransport{TOutgoing, TIncoming}"/> on both send and receive.</para>
/// <para>Expected outcome: A fixed limit for every connection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SocketLimits
{
    /// <summary>The longest message line, in bytes, not counting the newline.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds memory for each connection.</para>
    /// <para>When to use: Checked on both ends.</para>
    /// <para>Expected outcome: 64 KB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxLineBytes = 64 * 1024;
}
