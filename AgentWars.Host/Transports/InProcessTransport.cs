using System.Threading.Channels;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Transports;

/// <summary>One end of an in-process connection, backed by two channels.</summary>
/// <remarks>
/// <para>Purpose: Lets a client and the host in the same process talk through the same interface as a socket, with no serialization.</para>
/// <para>When to use: Made in pairs by <see cref="InProcessConnection.Create"/>.</para>
/// <para>Expected outcome: Messages arrive in order. Closing one end closes both directions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="TOutgoing">The base type of messages this end sends.</typeparam>
/// <typeparam name="TIncoming">The base type of messages this end receives.</typeparam>
public sealed class InProcessTransport<TOutgoing, TIncoming> : ITransport<TOutgoing, TIncoming>
    where TOutgoing : class
    where TIncoming : class
{
    /// <summary>The channel this end writes to.</summary>
    /// <remarks>
    /// <para>Purpose: Carries messages away from this end.</para>
    /// <para>When to use: Written by <see cref="SendAsync"/>, and closed by disposal.</para>
    /// <para>Expected outcome: The same channel that the other end reads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<TOutgoing> _outgoing;

    /// <summary>The channel this end reads from.</summary>
    /// <remarks>
    /// <para>Purpose: Carries messages to this end.</para>
    /// <para>When to use: Read by <see cref="ReceiveAsync"/>, and closed by disposal so the other end cannot keep sending.</para>
    /// <para>Expected outcome: The same channel that the other end writes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<TIncoming> _incoming;

    /// <summary>Joins the two channels of this end.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the channels from outside, because both ends must share them.</para>
    /// <para>When to use: From <see cref="InProcessConnection.Create"/>, which crosses the two channels.</para>
    /// <para>Expected outcome: One open end of the pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outgoing">The channel to write to.</param>
    /// <param name="incoming">The channel to read from.</param>
    internal InProcessTransport(Channel<TOutgoing> outgoing, Channel<TIncoming> incoming)
    {
        _outgoing = outgoing;
        _incoming = incoming;
    }

    /// <summary>Writes the message to the other end's channel.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the send of <see cref="ITransport{TOutgoing, TIncoming}"/>.</para>
    /// <para>When to use: From the one sending task.</para>
    /// <para>Expected outcome: The message is queued for the other end.</para>
    /// </remarks>
    /// <param name="message">The message to send.</param>
    /// <param name="cancellationToken">Cancels the send.</param>
    /// <exception cref="IOException">Either end has closed the connection.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task SendAsync(TOutgoing message, CancellationToken cancellationToken)
    {
        GameLog.Debug("Sending a {0} in process", message.GetType().Name);
        try
        {
            await _outgoing.Writer.WriteAsync(message, cancellationToken).ConfigureAwait(false);
        }
        catch (ChannelClosedException exception)
        {
            // A peer that finished first is no failure: the caller gets the exception and logs what it makes of it.
            GameLog.Debug("A send found the connection closed ({0})", exception.GetType().Name);
            throw new IOException("The other side has closed the connection.", exception);
        }
    }

    /// <summary>Reads the next message, or returns null once the channel is closed and empty.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the receive of <see cref="ITransport{TOutgoing, TIncoming}"/>, so everything sent before a close is still delivered.</para>
    /// <para>When to use: From the one receiving task.</para>
    /// <para>Expected outcome: The next message, or null at the end.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<TIncoming?> ReceiveAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Receiving in process");
        while (await _incoming.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
        {
            if (_incoming.Reader.TryRead(out TIncoming? message))
            {
                return message;
            }
        }

        return null;
    }

    /// <summary>Completes both channels so both directions close.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the other end read what is queued and then see the end.</para>
    /// <para>When to use: When this end is finished, from either side.</para>
    /// <para>Expected outcome: Later sends from either end throw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        GameLog.Debug("Closing an in-process connection");
        _outgoing.Writer.TryComplete();
        _incoming.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }
}
