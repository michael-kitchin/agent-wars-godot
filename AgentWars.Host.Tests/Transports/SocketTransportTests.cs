using System.Net;
using System.Net.Sockets;
using System.Text;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Tests the line-based socket transport.</summary>
/// <remarks>
/// <para>Purpose: Proves messages travel both ways, writes can be split or joined, and bad or long lines fail cleanly.</para>
/// <para>When to use: Runs with the host tests, always on port 0.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SocketTransportTests
{
    /// <summary>The socket pair carries a message each way and reports a close as null.</summary>
    /// <remarks>
    /// <para>Purpose: Proves both directions and the orderly end.</para>
    /// <para>When to use: Run it after a change to the socket transport.</para>
    /// <para>Expected outcome: Each end receives what the other sent, then null after the close.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CarriesMessagesBothWaysAndReportsAClose()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var listener = new SocketListener(0);
        Task<ITransport<HostMessage, ClientMessage>> accepting = listener.AcceptAsync(token);
        await using ITransport<ClientMessage, HostMessage> client = await SocketConnector.ConnectAsync(listener.Port, TimeSpan.FromSeconds(10), token);
        await using ITransport<HostMessage, ClientMessage> host = await accepting;

        await client.SendAsync(new ClaimSeatRequest(new SeatId(2)), token);
        await host.SendAsync(new RequestRejected(RejectionReason.SeatTaken, "taken"), token);
        Assert.Equal(new ClaimSeatRequest(new SeatId(2)), await host.ReceiveAsync(token));
        Assert.Equal(new RequestRejected(RejectionReason.SeatTaken, "taken"), await client.ReceiveAsync(token));
        await client.DisposeAsync();

        Assert.Null(await host.ReceiveAsync(token));
    }

    /// <summary>Two messages in one write are read as two, and one message in two writes as one.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the transport frames by line, not by write.</para>
    /// <para>When to use: Run it after a change to the socket transport.</para>
    /// <para>Expected outcome: Three messages in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task FramesByLineNotByWrite()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using RawPair pair = await RawPair.CreateAsync(token);
        ITransport<HostMessage, ClientMessage> host = pair.Host;
        NetworkStream stream = pair.Raw.GetStream();

        await stream.WriteAsync(Encoding.UTF8.GetBytes("{\"kind\":\"unready\",\"turnNumber\":1}\n{\"kind\":\"unready\",\"turnNumber\":2}\n{\"kind\":\"unre"), token);
        Assert.Equal(new UnreadyRequest(1), await host.ReceiveAsync(token));
        Assert.Equal(new UnreadyRequest(2), await host.ReceiveAsync(token));
        await stream.WriteAsync(Encoding.UTF8.GetBytes("ady\",\"turnNumber\":3}\n"), token);

        Assert.Equal(new UnreadyRequest(3), await host.ReceiveAsync(token));
    }

    /// <summary>A line over the limit and a line that is not a message are refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a hostile client cannot make the host buffer without bound or crash it.</para>
    /// <para>When to use: Run it after a change to the socket transport.</para>
    /// <para>Expected outcome: A FormatException for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tooLong">True to send a line over the limit, false to send plain text.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BadLinesAreRefused(bool tooLong)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using RawPair pair = await RawPair.CreateAsync(token);
        ITransport<HostMessage, ClientMessage> host = pair.Host;
        string line = tooLong ? new string('x', SocketLimits.MaxLineBytes + 10) + "\n" : "this is not json\n";

        await pair.Raw.GetStream().WriteAsync(Encoding.UTF8.GetBytes(line), token);

        await Assert.ThrowsAsync<FormatException>(() => host.ReceiveAsync(token));
    }

    /// <summary>A receive on a transport that this end has closed reports the end instead of failing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a receiving task that runs after its own end was closed sees the end of the stream, as the transport contract says, and does not throw.</para>
    /// <para>When to use: Run it after a change to the socket transport.</para>
    /// <para>Expected outcome: Null, also with a whole message still buffered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AReceiveAfterTheCloseReportsTheEnd()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using RawPair pair = await RawPair.CreateAsync(token);
        await pair.Raw.GetStream().WriteAsync(Encoding.UTF8.GetBytes("{\"kind\":\"unready\",\"turnNumber\":1}\n{\"kind\":\"unre"), token);
        Assert.Equal(new UnreadyRequest(1), await pair.Host.ReceiveAsync(token));

        await pair.Host.DisposeAsync();

        Assert.Null(await pair.Host.ReceiveAsync(token));
        Assert.Null(await pair.Host.ReceiveAsync(token));
    }

    /// <summary>Closing a transport while its receive waits or decodes ends that receive cleanly.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the close and the receive can run on two tasks at once, as a client that drops does, with no error from the reader the close completes. Many rounds with messages in flight vary where the close lands.</para>
    /// <para>When to use: Run it after a change to the socket transport.</para>
    /// <para>Expected outcome: Each receive returns a message or null, and never throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACloseDuringAReceiveEndsItCleanly()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        byte[] lines = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("{\"kind\":\"unready\",\"turnNumber\":1}\n", 200)));
        for (int round = 0; round < 200; round++)
        {
            await using RawPair pair = await RawPair.CreateAsync(token);
            await pair.Raw.GetStream().WriteAsync(lines, token);
            Task receiving = Task.Run(async () =>
            {
                while (await pair.Host.ReceiveAsync(token) is not null)
                {
                }
            }, token);

            await Task.Yield();
            await pair.Host.DisposeAsync();

            await receiving;
        }
    }

    /// <summary>A host transport with a plain socket on the other end.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test write exact bytes to the host's transport, as a hostile or odd client would.</para>
    /// <para>When to use: Made by <see cref="CreateAsync"/> and disposed with <c>await using</c>.</para>
    /// <para>Expected outcome: Disposal closes all three parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class RawPair : IAsyncDisposable
    {
        /// <summary>The listener that accepted the connection.</summary>
        /// <remarks>
        /// <para>Purpose: Stays open as long as the connection it accepted.</para>
        /// <para>When to use: By disposal only.</para>
        /// <para>Expected outcome: A listener on a free port.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly SocketListener _listener;

        /// <summary>Keeps the three parts together.</summary>
        /// <remarks>
        /// <para>Purpose: Takes parts that are already connected, because a constructor cannot await.</para>
        /// <para>When to use: From <see cref="CreateAsync"/>.</para>
        /// <para>Expected outcome: A pair that owns all three parts.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="listener">The listener.</param>
        /// <param name="host">The host's transport.</param>
        /// <param name="raw">The plain client.</param>
        private RawPair(SocketListener listener, ITransport<HostMessage, ClientMessage> host, TcpClient raw)
        {
            _listener = listener;
            Host = host;
            Raw = raw;
        }

        /// <summary>The host's end of the connection.</summary>
        /// <remarks>
        /// <para>Purpose: Is the transport under test.</para>
        /// <para>When to use: To receive what <see cref="Raw"/> wrote.</para>
        /// <para>Expected outcome: An open transport.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public ITransport<HostMessage, ClientMessage> Host { get; }

        /// <summary>The plain client that writes the bytes.</summary>
        /// <remarks>
        /// <para>Purpose: Writes exact bytes, with no framing of its own.</para>
        /// <para>When to use: Through its stream.</para>
        /// <para>Expected outcome: A connected client.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public TcpClient Raw { get; }

        /// <summary>Connects a plain client to a new listener and accepts it.</summary>
        /// <remarks>
        /// <para>Purpose: Builds the pair for a test.</para>
        /// <para>When to use: At the start of a test.</para>
        /// <para>Expected outcome: A connected pair.</para>
        /// </remarks>
        /// <param name="cancellationToken">Cancels the connect and accept.</param>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public static async Task<RawPair> CreateAsync(CancellationToken cancellationToken)
        {
            var listener = new SocketListener(0);
            var raw = new TcpClient();
            Task<ITransport<HostMessage, ClientMessage>> accepting = listener.AcceptAsync(cancellationToken);
            await raw.ConnectAsync(IPAddress.Loopback, listener.Port, cancellationToken);
            return new RawPair(listener, await accepting, raw);
        }

        /// <summary>Closes the transport, the plain client and the listener.</summary>
        /// <remarks>
        /// <para>Purpose: Leaves no socket open after a test.</para>
        /// <para>When to use: By <c>await using</c>.</para>
        /// <para>Expected outcome: All three parts are closed.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public async ValueTask DisposeAsync()
        {
            await Host.DisposeAsync();
            Raw.Dispose();
            _listener.Dispose();
        }
    }
}
