using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A host-side transport that claims a seat and then fails with an error no transport should raise.</summary>
/// <remarks>
/// <para>Purpose: Proves that even an unexpected failure of one connection frees its seat and leaves the match running.</para>
/// <para>When to use: Attach it to a session as the host end of a connection.</para>
/// <para>Expected outcome: One claim arrives, and the next receive throws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="seat">The seat to claim before failing.</param>
internal sealed class FaultyTransport(SeatId seat) : ITransport<HostMessage, ClientMessage>
{
    /// <summary>Whether the claim was already returned.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the first receive succeed, so the failure happens while the client holds a seat.</para>
    /// <para>When to use: From <see cref="ReceiveAsync"/>, which only one task calls.</para>
    /// <para>Expected outcome: False until the first receive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _claimed;

    /// <summary>Accepts and discards a message.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the host's writer healthy, so only the reader fails.</para>
    /// <para>When to use: By the host's writer.</para>
    /// <para>Expected outcome: A completed task.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message, ignored.</param>
    /// <param name="cancellationToken">The token, ignored.</param>
    public Task SendAsync(HostMessage message, CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Returns the claim once, then throws.</summary>
    /// <remarks>
    /// <para>Purpose: Stands in for a defect in a transport.</para>
    /// <para>When to use: By the host's reader.</para>
    /// <para>Expected outcome: The claim on the first call only.</para>
    /// </remarks>
    /// <param name="cancellationToken">The token, ignored.</param>
    /// <exception cref="NotSupportedException">Thrown by every call after the first.</exception>
    public Task<ClientMessage?> ReceiveAsync(CancellationToken cancellationToken)
    {
        if (_claimed)
        {
            throw new NotSupportedException("This transport fails on purpose.");
        }

        _claimed = true;
        return Task.FromResult<ClientMessage?>(new ClaimSeatRequest(seat));
    }

    /// <summary>Does nothing, because there is no connection to close.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the interface.</para>
    /// <para>When to use: By the host, when it drops the client.</para>
    /// <para>Expected outcome: A completed task.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
