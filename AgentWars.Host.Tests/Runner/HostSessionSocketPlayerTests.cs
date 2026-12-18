using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Checks over real sockets that a seat is kept for the player who took it.</summary>
/// <remarks>
/// <para>Purpose: Proves that a player who signed in over TLS gets a token with a seat, that a rejoin with it holds the same seat without a claim, that another player cannot take a kept seat, and that the gate's limit of unsigned connections in total reaches the accept loop.</para>
/// <para>When to use: Runs with the host tests, with the gate's clock moved by hand.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class HostSessionSocketPlayerTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A player takes a seat, drops, and rejoins with the token and no password.</summary>
    [Fact]
    public async Task APlayerRejoinsWithTheTokenAndHoldsTheSameSeat()
    {
        var topology = new GateTopology("an invented password");
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3, topology: topology);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        SeatToken token = await first.WaitForAsync<SeatToken>(_ => true);
        string playerId = topology.Register.HolderOf(new SeatId(1))!;
        await first.DisposeAsync();
        await harness.WaitUntilAsync(() => topology.Register.Players().Single(player => player.Id == playerId).Connected is false);

        topology.Attempt = new SignInAttempt("Player", null, [], new RejoinToken(topology.Secrets.RunId, playerId, token.Token));
        TestClient back = await harness.ConnectClientAsync();
        SeatViewUpdate view = await back.WaitForViewAsync(_ => true);

        Assert.Equal(new SeatId(1), view.View.Seat);
        Assert.Empty(back.Received.OfType<SeatToken>());
    }

    /// <summary>Another player who signs in with the password is refused a seat that is kept for somebody away.</summary>
    [Fact]
    public async Task AnotherPlayerCannotTakeAKeptSeat()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3, topology: topology);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForAsync<SeatToken>(_ => true);
        string playerId = topology.Register.HolderOf(new SeatId(1))!;
        await first.DisposeAsync();
        await harness.WaitUntilAsync(() => topology.Register.Players().Single(player => player.Id == playerId).Connected is false);

        TestClient other = await harness.ConnectClientAsync();
        await other.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        RequestRejected refused = await other.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.SeatKept, refused.Reason);
    }

    /// <summary>Eight unsigned connections from eight addresses fill the host, and a ninth is closed unread.</summary>
    [Fact]
    public async Task TooManyUnsignedConnectionsInTotalAreClosedUnread()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 2, topology: topology);
        var holding = new List<TcpClient>();
        try
        {
            for (int index = 0; index < SecureChannelSettings.MaxHandshakes; index++)
            {
                // Every 127.x.y.z address is this computer, and each is its own address for the limits.
                var silent = new TcpClient(new IPEndPoint(IPAddress.Parse($"127.0.1.{index + 1}"), 0));
                holding.Add(silent);
                await silent.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
            }

            using var extra = new TcpClient(new IPEndPoint(IPAddress.Parse("127.0.2.1"), 0));
            await extra.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
            byte[] one = new byte[1];

            Assert.Equal(0, await extra.GetStream().ReadAsync(one, harness.Token));
        }
        finally
        {
            holding.ForEach(client => client.Dispose());
        }
    }
}
