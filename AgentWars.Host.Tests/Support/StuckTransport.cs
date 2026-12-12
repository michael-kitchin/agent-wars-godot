using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A host-side transport whose client never reads and sends a flood of claims.</summary>
/// <remarks>
/// <para>Purpose: Proves that a client that stops reading is cut off and cannot stall the match.</para>
/// <para>When to use: Attach it to a session as the host end of a connection.</para>
/// <para>Expected outcome: Every send waits until cancelled, and 400 claims for one seat arrive, one after another.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="seat">The seat the flood claims.</param>
internal sealed class StuckTransport(SeatId seat) : ITransport<HostMessage, ClientMessage>
{
    /// <summary>How many claims the flood sends.</summary>
    /// <remarks>
    /// <para>Purpose: Enough replies to overfill the host's queue for this client.</para>
    /// <para>When to use: By <see cref="ReceiveAsync"/>, to decide when the flood ends.</para>
    /// <para>Expected outcome: 400, well above the 256 messages the host queues for one client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ClaimCount = 400;

    /// <summary>How many claims were returned.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the flood, so it ends.</para>
    /// <para>When to use: From <see cref="ReceiveAsync"/>, which only one task calls.</para>
    /// <para>Expected outcome: Counts up to <see cref="ClaimCount"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _claims;

    /// <summary>Completed when the transport is disposed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for the cut-off without sleeping.</para>
    /// <para>When to use: Through <see cref="Disposed"/>.</para>
    /// <para>Expected outcome: Completes once, when the host disposes the transport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TaskCompletionSource _disposed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Completes when the host disposes this transport.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the host let go of the client.</para>
    /// <para>When to use: After the match, with a time limit.</para>
    /// <para>Expected outcome: A task that completes on disposal and never fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task Disposed => _disposed.Task;

    /// <summary>Waits until cancelled, as a client that has stopped reading would.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the host's writer wait, so its queue for this client fills.</para>
    /// <para>When to use: By the host's writer.</para>
    /// <para>Expected outcome: Never returns normally.</para>
    /// </remarks>
    /// <param name="message">The message, ignored.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <exception cref="OperationCanceledException">The host cut the client off.</exception>
    public async Task SendAsync(HostMessage message, CancellationToken cancellationToken) =>
        await Task.Delay(Timeout.Infinite, cancellationToken);

    /// <summary>Returns 400 claims, then waits until cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the host queue a rejection for each claim after the first.</para>
    /// <para>When to use: By the host's reader.</para>
    /// <para>Expected outcome: A claim for each of the first 400 calls. Later calls never return normally.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <exception cref="OperationCanceledException">The host cut the client off.</exception>
    public async Task<ClientMessage?> ReceiveAsync(CancellationToken cancellationToken)
    {
        if (_claims < ClaimCount)
        {
            _claims++;
            return new ClaimSeatRequest(seat);
        }

        await Task.Delay(Timeout.Infinite, cancellationToken);
        return null;
    }

    /// <summary>Records that the host closed the transport.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for it.</para>
    /// <para>When to use: By the host, when it drops the client.</para>
    /// <para>Expected outcome: <see cref="Disposed"/> completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        _disposed.TrySetResult();
        return ValueTask.CompletedTask;
    }
}
