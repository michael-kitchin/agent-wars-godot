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
    /// <para>When to use: Checked before a line is sent and while one is received.</para>
    /// <para>Expected outcome: 1 MB. An opening view is about 10 KB, but a late view of the global map, with every hex explored and every unit on a long march, can reach about 0.4 MB. The transport refuses a longer line in either direction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxLineBytes = 1024 * 1024;
}
