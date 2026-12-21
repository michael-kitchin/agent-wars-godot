using System.Net;
using System.Net.Sockets;
using System.Text;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Runs the session tests again over loopback sockets.</summary>
/// <remarks>
/// <para>Purpose: Proves the host loop is unchanged by the transport: the same seat lists and the same hidden-state check, plus a client that sends garbage.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionSocketTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Seat lists played over sockets.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the theory below its cases.</para>
    /// <para>When to use: Read by the theory.</para>
    /// <para>Expected outcome: Three humans, and two humans with two AIs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> SeatCodes => ["HHH", "HHAA"];

    /// <summary>Ten turns play to the end over sockets.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the same loop works across a socket for the chosen seat lists.</para>
    /// <para>When to use: Run it after a change to the session loop or the socket transport.</para>
    /// <para>Expected outcome: Each human's final view is turn 11.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatCode">The seat list.</param>
    [Theory]
    [MemberData(nameof(SeatCodes))]
    public async Task PlaysTenTurnsOverSockets(string seatCode) =>
        await HostSessionSeatListTests.CheckTenTurnsAsync(maps.Map, seatCode, new SocketTopology());

    /// <summary>The hidden-state check over sockets.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the bytes on the wire hold only what each seat may see.</para>
    /// <para>When to use: Run it after a change to the session loop or the socket transport.</para>
    /// <para>Expected outcome: No client receives another seat's units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoClientReceivesAnotherSeatsUnitsOverSockets() =>
        await HostSessionHiddenStateTests.CheckNoLeakAsync(maps.Map, new SocketTopology());

    /// <summary>A client claims a seat and then sends a line that is not a message.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a bad client is dropped and the match goes on without it.</para>
    /// <para>When to use: Run it after a change to the session loop or the socket transport.</para>
    /// <para>Expected outcome: Seat1 becomes Vacant for the others, and the other player finishes the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ClientThatSendsGarbageIsDroppedAndTheMatchContinues()
    {
        var topology = new SocketTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3, topology: topology);
        using var plain = new TcpClient();
        await plain.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
        await using SecureConnection raw = await SecureChannel.ConnectAsync(plain, new ManualTimeProvider(), harness.Token);
        // The sign-in is sent without waiting for the greeting, which is enough when no password is asked for.
        byte[] signIn = MessageCodec.Encode<SignInClientMessage>(new SignInRequest(SignInProtocol.Number, SignInProtocol.GameVersion, "Garbage", new byte[32], [], null, null, null));
        byte[] rest = Encoding.UTF8.GetBytes("\n{\"kind\":\"claimSeat\",\"seat\":\"seat1\"}\nthis is not json\n");
        await raw.Stream.WriteAsync(signIn.Concat(rest).ToArray(), harness.Token);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        MatchEnded ended = await second.PlayToEndAsync();

        Assert.Equal(4, ended.FinalView.TurnNumber);
    }

    /// <summary>A client that connects and never starts a handshake does not hold up another client.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the handshake runs in the connection's own task, so one silent client cannot block the accept loop.</para>
    /// <para>When to use: Run it after a change to the accept loop or the handshake.</para>
    /// <para>Expected outcome: The second client is seated and plays to the end while the first stays silent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASilentClientDoesNotHoldUpAnotherClient()
    {
        var topology = new SocketTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 2, topology: topology);
        using var silent = new TcpClient();
        await silent.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        MatchEnded[] ended = await Task.WhenAll(first.PlayToEndAsync(), second.PlayToEndAsync());

        Assert.Equal([3, 3], ended.Select(result => result.FinalView.TurnNumber));
    }

    /// <summary>A client that speaks plain text is closed and the match goes on without it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a plain connection is refused before any message is read, so it cannot claim a seat.</para>
    /// <para>When to use: Run it after a change to the accept loop or the handshake.</para>
    /// <para>Expected outcome: The plain client is closed, its claim changes nothing, and the second player sees seat 1 still open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlainTextClientIsClosedBeforeAnyMessageIsRead()
    {
        var topology = new SocketTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 2, topology: topology);
        using var plain = new TcpClient();
        await plain.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
        await plain.GetStream().WriteAsync(Encoding.UTF8.GetBytes("{\"kind\":\"claimSeat\",\"seat\":\"seat1\"}\n"), harness.Token);
        byte[] buffer = new byte[16];
        // The host answers a plain line with an alert or nothing, then closes. Either way the stream ends.
        int read;
        do
        {
            try
            {
                read = await plain.GetStream().ReadAsync(buffer, harness.Token);
            }
            catch (IOException)
            {
                read = 0;
            }
        }
        while (read > 0);

        TestClient second = await harness.ConnectSeatedClientAsync(2);
        SeatViewUpdate view = await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);

        Assert.Equal(SeatPhase.Vacant, SessionTestHarness.PhaseOf(view, 1));
    }
}
