using System.Net;
using System.Net.Sockets;
using System.Text;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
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
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        SocketTransport<ClientMessage, HostMessage> client = pair.Client;
        SocketTransport<HostMessage, ClientMessage> host = pair.Host;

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
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        SocketTransport<HostMessage, ClientMessage> host = pair.Host;
        Stream stream = pair.Raw.Stream;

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
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        SocketTransport<HostMessage, ClientMessage> host = pair.Host;
        string line = tooLong ? new string('x', SocketLimits.MaxLineBytes + 10) + "\n" : "this is not json\n";

        await pair.Raw.Stream.WriteAsync(Encoding.UTF8.GetBytes(line), token);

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
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        await pair.Raw.Stream.WriteAsync(Encoding.UTF8.GetBytes("{\"kind\":\"unready\",\"turnNumber\":1}\n{\"kind\":\"unre"), token);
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
            await using TlsPair pair = await TlsPair.CreateAsync(token);
            await pair.Raw.Stream.WriteAsync(lines, token);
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
}
