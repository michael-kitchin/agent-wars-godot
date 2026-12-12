using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Tests the in-process transport pair.</summary>
/// <remarks>
/// <para>Purpose: Proves messages travel both ways, a close is seen after the queue drains, and a send after a close fails.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class InProcessTransportTests
{
    /// <summary>The pair carries a message each way.</summary>
    /// <remarks>
    /// <para>Purpose: Proves both directions work.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Each end receives what the other sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CarriesMessagesBothWays()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await using (connection.HostEnd)
        await using (connection.ClientEnd)
        {
            await connection.ClientEnd.SendAsync(new ClaimSeatRequest(new SeatId(1)), CancellationToken.None);
            await connection.HostEnd.SendAsync(new RequestRejected(RejectionReason.SeatTaken, "taken"), CancellationToken.None);

            Assert.Equal(new ClaimSeatRequest(new SeatId(1)), await connection.HostEnd.ReceiveAsync(CancellationToken.None));
            Assert.Equal(new RequestRejected(RejectionReason.SeatTaken, "taken"), await connection.ClientEnd.ReceiveAsync(CancellationToken.None));
        }
    }

    /// <summary>A close delivers what was sent first and then reports the end.</summary>
    /// <remarks>
    /// <para>Purpose: Proves no message is lost to a close.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: The queued message, then null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task DeliversQueuedMessagesBeforeTheEnd()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await connection.HostEnd.SendAsync(new RequestRejected(RejectionReason.NoSeat, "first"), CancellationToken.None);

        await connection.HostEnd.DisposeAsync();

        Assert.Equal(new RequestRejected(RejectionReason.NoSeat, "first"), await connection.ClientEnd.ReceiveAsync(CancellationToken.None));
        Assert.Null(await connection.ClientEnd.ReceiveAsync(CancellationToken.None));
    }

    /// <summary>Sending after the other end closed fails.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a client learns that the host is gone.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: An IOException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task SendAfterCloseThrows()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await connection.HostEnd.DisposeAsync();

        await Assert.ThrowsAsync<IOException>(() => connection.ClientEnd.SendAsync(new UnreadyRequest(1), CancellationToken.None));
    }
}
