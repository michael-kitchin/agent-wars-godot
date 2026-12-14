using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A host-side transport that holds back every message to the client until a gate opens.</summary>
/// <remarks>
/// <para>Purpose: Stands in for a healthy client on a slow connection, without any timing in the test.</para>
/// <para>When to use: Wrap the host end of an in-process connection, then call <see cref="Open"/>.</para>
/// <para>Expected outcome: Requests pass at once, and messages to the client wait for the gate.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="inner">The host end to wrap.</param>
internal sealed class GatedTransport(ITransport<HostMessage, ClientMessage> inner) : ITransport<HostMessage, ClientMessage>
{
    /// <summary>Completed when messages may pass.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the host's writer at its first message.</para>
    /// <para>When to use: Awaited by <see cref="SendAsync"/> and completed by <see cref="Open"/>.</para>
    /// <para>Expected outcome: Stays completed once opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Completed when the host's writer has brought its first message.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="Holding"/>.</para>
    /// <para>When to use: Completed by <see cref="SendAsync"/>.</para>
    /// <para>Expected outcome: Stays completed after the first send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TaskCompletionSource _holding = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Ends when the first message is waiting at the gate.</summary>
    /// <remarks>
    /// <para>Purpose: From then on the host's writer takes nothing more from its queue until <see cref="Open"/>.</para>
    /// <para>When to use: Before a test makes messages that must stay unsent.</para>
    /// <para>Expected outcome: A completed task once the host has sent anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task Holding => _holding.Task;

    /// <summary>Lets messages pass from now on.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the slow spell.</para>
    /// <para>When to use: Once, after the test has made the messages pile up.</para>
    /// <para>Expected outcome: The waiting send finishes, and later ones do not wait.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Open() => _gate.TrySetResult();

    /// <summary>Waits for the gate, then sends through the wrapped transport.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the client look slow to the host.</para>
    /// <para>When to use: By the host's writer.</para>
    /// <para>Expected outcome: The message reaches the client after the gate opens.</para>
    /// </remarks>
    /// <param name="message">The message to send.</param>
    /// <param name="cancellationToken">Ends the wait when the client is cut off.</param>
    /// <exception cref="IOException">The connection is closed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task SendAsync(HostMessage message, CancellationToken cancellationToken)
    {
        _holding.TrySetResult();
        await _gate.Task.WaitAsync(cancellationToken);
        await inner.SendAsync(message, cancellationToken);
    }

    /// <summary>Receives through the wrapped transport.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the client's requests alone.</para>
    /// <para>When to use: By the host's reader.</para>
    /// <para>Expected outcome: The next request, or null when the client has closed.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public Task<ClientMessage?> ReceiveAsync(CancellationToken cancellationToken) => inner.ReceiveAsync(cancellationToken);

    /// <summary>Closes the wrapped transport.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the interface.</para>
    /// <para>When to use: By the host, when the client drops or the match ends.</para>
    /// <para>Expected outcome: Both directions are closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => inner.DisposeAsync();
}
