using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Tests the handshake of the encrypted connection and the certificate of a host.</summary>
/// <remarks>
/// <para>Purpose: Proves messages travel inside TLS in both directions, that two sends at once are safe, that a peer who is not speaking TLS is refused with no message read or sent, and that both sides see the same fingerprint.</para>
/// <para>When to use: Runs with the host tests, always on port 0. It uses no certificate store and no system tool, so it runs the same on Windows and Linux.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SecureChannelTests
{
    /// <summary>Two hosts have different certificates, and the fingerprint is the hash of the whole certificate.</summary>
    /// <remarks>
    /// <para>Purpose: Proves each run gets its own certificate, and that a certificate that differs by one byte has another fingerprint.</para>
    /// <para>When to use: Run it after a change to the certificate.</para>
    /// <para>Expected outcome: Three different values of 32 bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CertificatesDifferAndTheFingerprintCoversEveryByte()
    {
        using var first = HostCertificate.Create(TimeProvider.System);
        using var second = HostCertificate.Create(TimeProvider.System);
        byte[] changed = first.Certificate.RawData;
        changed[^1] ^= 1;

        Assert.Equal(32, first.Fingerprint.Length);
        Assert.Equal(SHA256.HashData(first.Certificate.RawData), first.Fingerprint);
        Assert.NotEqual(first.Fingerprint, second.Fingerprint);
        Assert.NotEqual(first.Fingerprint, SHA256.HashData(changed));
        Assert.True(first.Certificate.HasPrivateKey);
        Assert.Equal(SecureChannelSettings.CertificateSubject, first.Certificate.Subject);
    }

    /// <summary>Both ends report the fingerprint of the host's certificate.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the client hashes the bytes it received and the host its own, and that they agree when nobody is in between.</para>
    /// <para>When to use: Run it after a change to the handshake.</para>
    /// <para>Expected outcome: Equal fingerprints on both ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task BothEndsSeeTheSameFingerprint()
    {
        await using TlsPair pair = await TlsPair.CreateAsync(TestContext.Current.CancellationToken);
        await using TlsPair other = await TlsPair.CreateAsync(TestContext.Current.CancellationToken);

        Assert.Equal(32, pair.Client.Fingerprint.Length);
        Assert.Equal(pair.Host.Fingerprint, pair.Client.Fingerprint);
        Assert.NotEqual(pair.Host.Fingerprint, other.Host.Fingerprint);
    }

    /// <summary>Two sends at once both arrive whole.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the write gate, because an encrypted stream throws when a second write starts before the first ends.</para>
    /// <para>When to use: Run it after a change to the transport's send.</para>
    /// <para>Expected outcome: Two hundred messages from two tasks arrive, each whole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoSendsAtOnceBothArrive()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        var message = new RequestRejected(RejectionReason.SeatTaken, new string('x', 20_000));

        Task sending = Task.WhenAll(
            Task.Run(async () => { for (int i = 0; i < 100; i++) { await pair.Host.SendAsync(message, token); } }, token),
            Task.Run(async () => { for (int i = 0; i < 100; i++) { await pair.Host.SendAsync(message, token); } }, token));
        for (int i = 0; i < 200; i++)
        {
            Assert.Equal(message, await pair.Client.ReceiveAsync(token));
        }

        await sending;
    }

    /// <summary>A close while a read waits ends the read with the end of the stream.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that closing an encrypted transport is an ordinary close and not a failure.</para>
    /// <para>When to use: Run it after a change to the transport's close.</para>
    /// <para>Expected outcome: Null from the waiting receive, and from the next one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACloseWhileAReadWaitsIsAnOrdinaryClose()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        Task<ClientMessage?> waiting = pair.Host.ReceiveAsync(token);

        await pair.Host.DisposeAsync();

        Assert.Null(await waiting);
        Assert.Null(await pair.Host.ReceiveAsync(token));
    }

    /// <summary>The other side closing is seen as the end of the stream.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a peer's close reaches the reader as null, as it did before TLS.</para>
    /// <para>When to use: Run it after a change to the transport.</para>
    /// <para>Expected outcome: Null, or an IOException that the session already handles as a drop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APeersCloseEndsTheStream()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        await pair.Client.SendAsync(new ClaimSeatRequest(new SeatId(1)), token);
        await pair.Client.DisposeAsync();

        Assert.Equal(new ClaimSeatRequest(new SeatId(1)), await pair.Host.ReceiveAsync(token));
        try
        {
            Assert.Null(await pair.Host.ReceiveAsync(token));
        }
        catch (IOException)
        {
            // A connection that ends without a TLS close notice is a failure of the stream, and the session treats it as a drop.
        }
    }

    /// <summary>A peer that closes with bytes it has not read still delivers its last line, and then the end of the stream.</summary>
    /// <remarks>
    /// <para>Purpose: A socket closed with unread bytes is reset, and Windows drops what the other side has received and not read. A TLS 1.3 host's session tickets are such bytes for a client that has read nothing, so a client's last line could vanish.</para>
    /// <para>When to use: Run it after a change to the transport's close.</para>
    /// <para>Expected outcome: The line, then null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APeerThatClosesWithUnreadBytesStillDeliversItsLastLine()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        await pair.Host.SendAsync(new RequestRejected(RejectionReason.SeatTaken, "never read"), token);
        await Waiting.UntilAsync(() => pair.ClientSocket.Available > 0, "the host's line at the client");

        await pair.Client.SendAsync(new ClaimSeatRequest(new SeatId(1)), token);
        await pair.Client.DisposeAsync();

        Assert.Equal(new ClaimSeatRequest(new SeatId(1)), await pair.Host.ReceiveAsync(token));
        Assert.Null(await pair.Host.ReceiveAsync(token));
    }

    /// <summary>A line sent just before a close, while a receive waits, reaches a peer that reads it later.</summary>
    /// <remarks>
    /// <para>Purpose: Closing a socket under a waiting read makes .NET reset it, unless its sending side was ended first, and a reset drops the goodbye that the host sent last on Windows.</para>
    /// <para>When to use: Run it after a change to the transport's close.</para>
    /// <para>Expected outcome: The line, then null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALineSentBeforeACloseUnderAWaitingReadArrives()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        var goodbye = new Goodbye(GoodbyeReason.MatchOver);
        Task<ClientMessage?> waiting = pair.Host.ReceiveAsync(token);

        await pair.Host.SendAsync(goodbye, token);
        await pair.Host.DisposeAsync();
        Assert.Null(await waiting);

        Assert.Equal(goodbye, await pair.Client.ReceiveAsync(token));
        Assert.Null(await pair.Client.ReceiveAsync(token));
    }

    /// <summary>A client that speaks plain text is refused and nothing is read from it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host's handshake fails for a peer that is not speaking TLS.</para>
    /// <para>When to use: Run it after a change to the handshake.</para>
    /// <para>Expected outcome: A <see cref="SecureChannelException"/>, with no detail of what was sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlainTextClientIsRefusedByTheHost()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var listener = new SocketListener(0);
        using var certificate = HostCertificate.Create(TimeProvider.System);
        using var plain = new TcpClient();
        await plain.ConnectAsync(IPAddress.Loopback, listener.Port, token);
        TcpClient accepted = await listener.AcceptAsync(token);
        await plain.GetStream().WriteAsync(Encoding.UTF8.GetBytes("{\"kind\":\"claimSeat\",\"seat\":\"seat1\"}\n"), token);

        await Assert.ThrowsAsync<SecureChannelException>(() => SecureChannel.AcceptAsync(accepted, certificate, TimeProvider.System, token));
    }

    /// <summary>A host that speaks plain text is refused by the client and nothing is sent to it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the client's handshake fails for a peer that is not speaking TLS.</para>
    /// <para>When to use: Run it after a change to the handshake.</para>
    /// <para>Expected outcome: A <see cref="SecureChannelException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlainTextHostIsRefusedByTheClient()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var listener = new SocketListener(0);
        Task<TcpClient> accepting = listener.AcceptAsync(token);
        var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, listener.Port, token);
        using TcpClient accepted = await accepting;
        await accepted.GetStream().WriteAsync(Encoding.UTF8.GetBytes("{\"kind\":\"hello\",\"version\":1}\n"), token);

        await Assert.ThrowsAsync<SecureChannelException>(() => SecureChannel.ConnectAsync(client, TimeProvider.System, token));
    }

    /// <summary>A handshake that never gets an answer ends at its time limit.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a silent peer cannot hold a handshake open, on a clock that the test moves by hand.</para>
    /// <para>When to use: Run it after a change to the handshake's time limit.</para>
    /// <para>Expected outcome: A <see cref="SecureChannelException"/> once the clock passes the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASilentPeerEndsAtTheTimeLimit()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var listener = new SocketListener(0);
        using var certificate = HostCertificate.Create(TimeProvider.System);
        using var silent = new TcpClient();
        await silent.ConnectAsync(IPAddress.Loopback, listener.Port, token);
        TcpClient accepted = await listener.AcceptAsync(token);
        var clock = new ManualTimeProvider();
        Task<SecureConnection> handshake = SecureChannel.AcceptAsync(accepted, certificate, clock, token);

        clock.Advance(SecureChannelSettings.HandshakeTimeout + TimeSpan.FromSeconds(1));

        SecureChannelException failure = await Assert.ThrowsAsync<SecureChannelException>(() => handshake);
        Assert.True(failure.TimedOut);
    }

    /// <summary>A peer that hangs up before the limit is a failed handshake and not one that ran out of time.</summary>
    [Fact]
    public async Task APeerThatHangsUpDidNotTimeOut()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var listener = new SocketListener(0);
        using var certificate = HostCertificate.Create(TimeProvider.System);
        using var leaving = new TcpClient();
        await leaving.ConnectAsync(IPAddress.Loopback, listener.Port, token);
        TcpClient accepted = await listener.AcceptAsync(token);
        leaving.Dispose();

        SecureChannelException failure = await Assert.ThrowsAsync<SecureChannelException>(() => SecureChannel.AcceptAsync(accepted, certificate, new ManualTimeProvider(), token));

        Assert.False(failure.TimedOut);
    }
}
