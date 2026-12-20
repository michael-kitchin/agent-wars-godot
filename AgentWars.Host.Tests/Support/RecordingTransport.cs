using System.Collections.Concurrent;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A client's transport that keeps a copy of every message that it receives.</summary>
/// <remarks>
/// <para>Purpose: Lets a player that is written against a transport be checked for what the host sent it, in process or over sockets.</para>
/// <para>When to use: Around the transport of a harness, when a test reads everything that a client received.</para>
/// <para>Expected outcome: <see cref="Received"/> holds each message in the order it came, and everything else passes through.</para>
/// <para>Exceptions: None of its own.</para>
/// </remarks>
/// <param name="inner">The transport that does the work.</param>
internal sealed class RecordingTransport(ITransport<ClientMessage, HostMessage> inner) : ITransport<ClientMessage, HostMessage>
{
    /// <summary>Gets the messages received so far.</summary>
    /// <remarks>
    /// <para>Purpose: The record that a hidden state check reads.</para>
    /// <para>When to use: After the client's run.</para>
    /// <para>Expected outcome: The messages in the order of receipt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentQueue<HostMessage> Received { get; } = new();

    /// <summary>Gets what to do when the client closes the transport, before it closes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see what else is still running at that moment.</para>
    /// <para>When to use: In a test of the order in which a match and its client end.</para>
    /// <para>Expected outcome: Called at each close. Null does nothing.</para>
    /// <para>Exceptions: None of its own.</para>
    /// </remarks>
    public Action? Closing { get; init; }

    /// <inheritdoc />
    public Task SendAsync(ClientMessage message, CancellationToken cancellationToken) => inner.SendAsync(message, cancellationToken);

    /// <inheritdoc />
    public async Task<HostMessage?> ReceiveAsync(CancellationToken cancellationToken)
    {
        HostMessage? message = await inner.ReceiveAsync(cancellationToken).ConfigureAwait(false);
        if (message is not null)
        {
            Received.Enqueue(message);
        }

        return message;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Closing?.Invoke();
        return inner.DisposeAsync();
    }
}
