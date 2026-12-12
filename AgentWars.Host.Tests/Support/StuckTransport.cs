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
    /// <para>When to use: Used by <see cref="ReceiveAsync"/>.</para>
    /// <para>Expected outcome: 400, above the queue limit of 256.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ClaimCount = 400;

    /// <summary>How many claims were returned.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the flood.</para>
    /// <para>When to use: Updated by the one receiving task.</para>
    /// <para>Expected outcome: Counts up to <see cref="ClaimCount"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _claims;

    /// <summary>Completed when the transport is disposed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see that the host closed the cut-off client.</para>
    /// <para>When to use: Awaited by tests.</para>
    /// <para>Expected outcome: Completes once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TaskCompletionSource _disposed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Completes when the host disposes this transport.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for the cut-off.</para>
    /// <para>When to use: Awaited by tests.</para>
    /// <para>Expected outcome: A task.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task Disposed => _disposed.Task;

    /// <summary>Waits until cancelled, as a client that has stopped reading would.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the host's writer block.</para>
    /// <para>When to use: Called by the host's writer.</para>
    /// <para>Expected outcome: Never returns normally.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message, ignored.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task SendAsync(HostMessage message, CancellationToken cancellationToken) =>
        await Task.Delay(Timeout.Infinite, cancellationToken);

    /// <summary>Returns 400 claims, then waits until cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the host queue a rejection for each claim after the first.</para>
    /// <para>When to use: Called by the host's reader.</para>
    /// <para>Expected outcome: A claim, or never.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the wait.</param>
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
    /// <para>When to use: Called by the host.</para>
    /// <para>Expected outcome: <see cref="Disposed"/> completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        _disposed.TrySetResult();
        return ValueTask.CompletedTask;
    }
}
