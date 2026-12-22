using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Sessions;

/// <summary>Something that takes a connection that has signed in.</summary>
/// <remarks>
/// <para>Purpose: The accept loop must not know whether a lobby, a match or a hosted game that is changing between the two takes the connection.</para>
/// <para>When to use: Implemented by the match's session, the lobby and the hosted game. The accept loop and the tests call it.</para>
/// <para>Expected outcome: The connection is attached, or its transport is disposed.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled. The transport has been disposed.</para>
/// </remarks>
internal interface IClientSink
{
    /// <summary>Hands a client's transport over.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the connection's reader and writer in the receiving session.</para>
    /// <para>When to use: For each client that signed in, or the host player's own client.</para>
    /// <para>Expected outcome: The client is attached, or the transport is disposed.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled.</para>
    /// </remarks>
    /// <param name="transport">The host's end of the connection.</param>
    /// <param name="cancellationToken">Cancels the wait for room in the queue.</param>
    /// <param name="local">True for the connection that the host's own process made.</param>
    /// <param name="playerId">The ID of the registered player who signed in on it, or null.</param>
    Task AttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null);

    /// <summary>Hands a client's transport over, unless this sink has already closed its queue.</summary>
    /// <remarks>
    /// <para>Purpose: A hosted game changes its sink between the lobby, the match and the room after it. A connection that arrives at the old sink just as it closes must go to the next one, so the old one must give the transport back instead of disposing it.</para>
    /// <para>When to use: By the hosted game, which retries with the next sink on false.</para>
    /// <para>Expected outcome: True when the client is attached. False when the queue was closed, and the transport is untouched.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled. The transport is untouched, and the caller disposes it.</para>
    /// </remarks>
    /// <param name="transport">The host's end of the connection.</param>
    /// <param name="cancellationToken">Cancels the wait for room in the queue.</param>
    /// <param name="local">True for the connection that the host's own process made.</param>
    /// <param name="playerId">The ID of the registered player who signed in on it, or null.</param>
    Task<bool> TryAttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null);
}
