using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Connections;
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

    /// <summary>The host removes a player over a real socket: the player is told, the connection ends, and the seat is open to a new one.</summary>
    [Fact]
    public async Task ARemovedPlayerIsToldAndCutOffOverARealSocket()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3, topology: topology, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient removed = await harness.ConnectSeatedClientAsync(2);
        await removed.WaitForViewAsync(update => update.View.Seat == new SeatId(2));

        await host.SendAsync(new RemovePlayerRequest(new SeatId(2)));
        Goodbye goodbye = await removed.WaitForAsync<Goodbye>(_ => true);
        // A real client closes its end after the goodbye, and the host lets the connection go once it has.
        await removed.DisposeAsync();
        await host.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Vacant);
        TestClient newcomer = await harness.ConnectSeatedClientAsync(2);
        SeatViewUpdate view = await newcomer.WaitForViewAsync(update => update.View.Seat == new SeatId(2));

        Assert.Equal(GoodbyeReason.Removed, goodbye.Reason);
        Assert.Equal(new SeatId(2), view.View.Seat);
        Assert.NotEqual(topology.Register.HolderOf(new SeatId(2)), topology.Register.HolderOf(new SeatId(1)));
    }

    /// <summary>On a dedicated host, control passes to the next player with a seat while the first is away, and comes back when that player does.</summary>
    [Fact]
    public async Task ControlPassesOnWhileTheFirstPlayerIsAwayAndComesBackThroughASession()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3, topology: topology, configure: options => options with { Dedicated = true });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        SeatToken token = await first.WaitForAsync<SeatToken>(_ => true);
        string firstId = topology.Register.HolderOf(new SeatId(1))!;
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await second.WaitForViewAsync(update => update.View.Seat == new SeatId(2));

        // While the first player is connected, the second has no control.
        await second.SendAsync(new ReleaseSeatRequest(new SeatId(1)));
        RequestRejected refused = await second.WaitForAsync<RequestRejected>(_ => true);
        await first.DisposeAsync();
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);
        topology.Attempt = new SignInAttempt("Player", null, [], new RejoinToken(topology.Secrets.RunId, firstId, token.Token));
        TestClient back = await harness.ConnectClientAsync();
        await back.WaitForViewAsync(update => update.View.Seat == new SeatId(1));
        await second.SendAsync(new ReleaseSeatRequest(new SeatId(1)));
        RequestRejected again = await second.WaitForAsync<RequestRejected>(rejected => !ReferenceEquals(rejected, refused));

        Assert.Equal((RejectionReason.NotHostSeat, RejectionReason.NotHostSeat), (refused.Reason, again.Reason));
        Assert.Equal(firstId, topology.Register.HolderOf(new SeatId(1)));
    }

    /// <summary>While the first player is away on a dedicated host, the next one may release that seat.</summary>
    [Fact]
    public async Task TheNextPlayerMayReleaseTheSeatOfAnAwayPlayerThroughASession()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3, topology: topology, configure: options => options with { Dedicated = true });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForAsync<SeatToken>(_ => true);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await second.WaitForViewAsync(update => update.View.Seat == new SeatId(2));
        await first.DisposeAsync();
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);

        await second.SendAsync(new ReleaseSeatRequest(new SeatId(1)));

        await harness.WaitUntilAsync(() => topology.Register.HolderOf(new SeatId(1)) is null);
    }

    /// <summary>A rejoin that names one player and proves another's token is refused, and the first player's seat stays kept.</summary>
    [Fact]
    public async Task ARejoinWithAnotherPlayersTokenIsRefusedThroughASession()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3, topology: topology);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForAsync<SeatToken>(_ => true);
        string firstId = topology.Register.HolderOf(new SeatId(1))!;
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        SeatToken otherToken = await second.WaitForAsync<SeatToken>(_ => true);
        await first.DisposeAsync();
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);

        topology.Attempt = new SignInAttempt("Player", null, [], new RejoinToken(topology.Secrets.RunId, firstId, otherToken.Token));
        Task<TestClient> rejoining = harness.ConnectClientAsync();
        // The host waits one second on its clock before it answers a wrong proof, so the test moves that clock.
        while (!rejoining.IsCompleted)
        {
            // Only a timer due within the step is moved: the host's ten seconds for a sign-in waits on the same clock, and a slow handshake must not let it run out.
            if (topology.Clock.TimersDueWithin(SignInLimits.WrongPasswordDelay) > 0)
            {
                topology.Clock.Advance(SignInLimits.WrongPasswordDelay);
            }

            await Task.WhenAny(rejoining, Task.Delay(5, harness.Token));
        }

        SignInRefusedException refused = await Assert.ThrowsAsync<SignInRefusedException>(() => rejoining);
        Assert.Equal("Your seat is no longer kept for you.", refused.Message);

        Assert.Equal(firstId, topology.Register.HolderOf(new SeatId(1)));
        Assert.False(topology.Register.Players().Single(player => player.Id == firstId).Connected);
        Assert.All(second.Received.OfType<SeatViewUpdate>(), update => Assert.Equal(new SeatId(2), update.View.Seat));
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
