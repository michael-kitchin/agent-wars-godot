using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Connections;

/// <summary>A signed-in connection that tells the register when it ends.</summary>
/// <remarks>
/// <para>Purpose: Lets the register count the connections that are open, without the session knowing about the register. It forwards everything to the transport that the gate made.</para>
/// <para>When to use: Made by the gate for each admitted connection and handed to a session.</para>
/// <para>Expected outcome: The register is told once, when the transport is disposed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="inner">The transport of the signed-in connection.</param>
/// <param name="register">The register that counts it.</param>
/// <param name="connection">Which connection of which player this is.</param>
internal sealed class RegisteredTransport(ITransport<HostMessage, ClientMessage> inner, PlayerRegister register, PlayerConnection connection) : ITransport<HostMessage, ClientMessage>
{
    /// <summary>Sends a message.</summary>
    /// <remarks>
    /// <para>Purpose: Forwards the send.</para>
    /// <para>When to use: By the session's connection.</para>
    /// <para>Expected outcome: As the inner transport.</para>
    /// </remarks>
    /// <param name="message">The message.</param>
    /// <param name="cancellationToken">Cancels the send.</param>
    public Task SendAsync(HostMessage message, CancellationToken cancellationToken) => inner.SendAsync(message, cancellationToken);

    /// <summary>Receives a message.</summary>
    /// <remarks>
    /// <para>Purpose: Forwards the receive.</para>
    /// <para>When to use: By the session's connection.</para>
    /// <para>Expected outcome: As the inner transport.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    public Task<ClientMessage?> ReceiveAsync(CancellationToken cancellationToken) => inner.ReceiveAsync(cancellationToken);

    /// <summary>The size of the last received line.</summary>
    /// <remarks>
    /// <para>Purpose: Forwards the count that the host's cap on unhandled requests reads.</para>
    /// <para>When to use: Right after a receive.</para>
    /// <para>Expected outcome: As the inner transport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int LastReceivedBytes => inner.LastReceivedBytes;

    /// <summary>Whether the inner connection crosses a network.</summary>
    /// <remarks>
    /// <para>Purpose: Forwards the answer, so that a signed-in socket still gets its heartbeat.</para>
    /// <para>When to use: When the session attaches the connection.</para>
    /// <para>Expected outcome: As the inner transport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRemote => inner.IsRemote;

    /// <inheritdoc />
    public ReceiveProgress Progress => inner.Progress;

    /// <summary>Closes the transport and tells the register.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the connection.</para>
    /// <para>When to use: When the session lets the connection go.</para>
    /// <para>Expected outcome: The transport is closed, and the register no longer counts the connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        try
        {
            await inner.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            register.Disconnect(connection);
        }
    }
}
