namespace HexToy.Logic.Tests;

/// <summary>Checks the loopback link and listener over real sockets.</summary>
/// <remarks>
/// <para>Purpose: Proves messages cross in both directions, closing is seen, and connect and accept honor their timeout and cancellation. Every test uses a port the system chose.</para>
/// <para>When to use: Runs with the logic tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// </remarks>
public sealed class PeerLinkTests
{
    /// <summary>Checks a ready message in each direction and then a close.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the happy path. Both messages are read before anything closes, because closing with unread data resets the connection.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Each side reads the other's role, and the host then reads null after the joiner closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ExchangesReadyMessagesThenSeesTheClose()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var listener = new PeerListener(0);
        Task<PeerLink> accepting = listener.AcceptAsync(token);
        using PeerLink joiner = await PeerLink.ConnectAsync(listener.Port, TimeSpan.FromSeconds(5), token);
        using PeerLink host = await accepting;

        await host.SendAsync(new PeerMessage { Kind = PeerMessageKind.Ready, Sender = PeerRole.Host }, token);
        await joiner.SendAsync(new PeerMessage { Kind = PeerMessageKind.Ready, Sender = PeerRole.Join }, token);

        Assert.Equal(PeerRole.Join, (await host.ReceiveAsync(token))?.Sender);
        Assert.Equal(PeerRole.Host, (await joiner.ReceiveAsync(token))?.Sender);

        joiner.Dispose();
        Assert.Null(await host.ReceiveAsync(token));
    }

    /// <summary>Checks that connecting to a port nobody listens on times out.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the retry loop ends at the timeout even in the middle of an attempt.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: A <see cref="TimeoutException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ConnectToClosedPortTimesOut()
    {
        int port = GetFreePort();

        await Assert.ThrowsAsync<TimeoutException>(() =>
            PeerLink.ConnectAsync(port, TimeSpan.FromMilliseconds(600), TestContext.Current.CancellationToken));
    }

    /// <summary>Checks that cancelling a waiting accept stops it with a cancellation.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host can be shut down while it waits.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: An <see cref="OperationCanceledException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancellingAcceptThrowsCancellation()
    {
        using var listener = new PeerListener(0);
        using var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        Task<PeerLink> accepting = listener.AcceptAsync(source.Token);

        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => accepting);
    }

    /// <summary>Finds a port nothing is listening on by opening and releasing one.</summary>
    /// <remarks>
    /// <para>Purpose: Avoids a fixed port in tests.</para>
    /// <para>When to use: When a test needs a refused connection.</para>
    /// <para>Expected outcome: A port that was free a moment ago.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int GetFreePort()
    {
        using var probe = new PeerListener(0);
        return probe.Port;
    }
}
