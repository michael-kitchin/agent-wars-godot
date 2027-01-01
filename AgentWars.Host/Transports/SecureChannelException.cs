namespace AgentWars.Host.Transports;

/// <summary>The encrypted connection could not be set up.</summary>
/// <remarks>
/// <para>Purpose: Replaces the exceptions of the handshake, whose messages can quote an address or the bytes that a stranger sent. This one has a fixed message and no inner exception.</para>
/// <para>When to use: Thrown by <see cref="SecureChannel"/> when a handshake fails or runs out of time.</para>
/// <para>Expected outcome: Safe to log by its type name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SecureChannelException : IOException
{
    /// <summary>Makes the exception with its fixed message.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the text the same for every cause.</para>
    /// <para>When to use: By <see cref="SecureChannel"/> only.</para>
    /// <para>Expected outcome: A message that says the connection could not be made secure.</para>
    /// </remarks>
    /// <param name="timedOut">Whether the handshake used up its time.</param>
    public SecureChannelException(bool timedOut = false)
        : base("The secure connection could not be set up.")
    {
        TimedOut = timedOut;
    }

    /// <summary>Whether the handshake used up its time, rather than failing on what the other side sent.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a host that is busy or still starting, which is worth another try, from a program that is no host.</para>
    /// <para>When to use: By <see cref="Clients.FirstConnection"/>.</para>
    /// <para>Expected outcome: True only after <see cref="SecureChannelSettings.HandshakeTimeout"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TimedOut { get; }
}
