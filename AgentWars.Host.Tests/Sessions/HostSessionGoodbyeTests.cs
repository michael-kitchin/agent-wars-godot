using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks how a session says goodbye, how fast it lets go, and what a leave does.</summary>
/// <remarks>
/// <para>Purpose: Every end of a connection that the host chooses has a reason that the client reads. A close that was asked for takes at most two seconds in all, also when a client does not read. A player who leaves is a drop at once, with the token still valid.</para>
/// <para>When to use: Runs with the host tests. The two tests of the quick close move a clock by hand.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class HostSessionGoodbyeTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A match that ends by its rules says that it is over, after the last view.</summary>
    [Fact]
    public async Task AMatchThatEndsSaysItIsOverAfterTheLastView()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 1);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        await Task.WhenAll(first.PlayToEndAsync(), second.PlayToEndAsync());
        Goodbye goodbye = await first.WaitForAsync<Goodbye>(_ => true);

        Assert.Equal(GoodbyeReason.MatchOver, goodbye.Reason);
        List<HostMessage> received = [.. first.Received];
        Assert.True(received.FindIndex(message => message is MatchEnded) < received.FindIndex(message => message is Goodbye));
    }

    /// <summary>A session that is cancelled says that the host stopped.</summary>
    [Fact]
    public async Task ACancelledSessionSaysTheHostStopped()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await harness.CancelAsync();
        Goodbye goodbye = await client.WaitForAsync<Goodbye>(_ => true);
        // A client closes its end after the goodbye, as a real one does, so the host need not wait for it.
        await client.DisposeAsync();

        Assert.Equal(GoodbyeReason.HostStopped, goodbye.Reason);
    }

    /// <summary>A removed player is told so, and the connection is let go.</summary>
    [Fact]
    public async Task ARemovedPlayerIsToldSoAndTheConnectionEnds()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", hostSeat: 1);
        TestClient host = await harness.ConnectLocalClientAsync();
        await host.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        PlayerLink removed = await PlayerLink.ConnectAsync(harness, "Halyard");
        await removed.ClaimAsync(2);

        await host.SendAsync(new RemovePlayerRequest(new SeatId(2)));
        Goodbye goodbye = await removed.Client.WaitForAsync<Goodbye>(_ => true);
        await removed.Client.Closed;

        Assert.Equal(GoodbyeReason.Removed, goodbye.Reason);
    }

    /// <summary>The older connection of a player who connects again is told that it was replaced.</summary>
    [Fact]
    public async Task AReplacedConnectionIsToldSo()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        PlayerLink first = await PlayerLink.ConnectAsync(harness, "Halyard");
        PlayerLink other = await PlayerLink.ConnectAsync(harness, "Keel");
        await first.ClaimAsync(1);
        await other.ClaimAsync(2);

        PlayerLink back = await PlayerLink.RejoinAsync(harness, first.PlayerId);
        Goodbye goodbye = await first.Client.WaitForAsync<Goodbye>(_ => true);
        await back.Client.WaitForViewAsync(_ => true);

        Assert.Equal(GoodbyeReason.Replaced, goodbye.Reason);
        Assert.DoesNotContain(back.Client.Received, message => message is Goodbye);
    }

    /// <summary>A player who leaves is a drop at once and may come back with the same token.</summary>
    [Fact]
    public async Task APlayerWhoLeavesIsADropAtOnceAndMayComeBack()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        PlayerLink leaving = await PlayerLink.ConnectAsync(harness, "Halyard");
        PlayerLink other = await PlayerLink.ConnectAsync(harness, "Keel");
        await leaving.ClaimAsync(1);
        await other.ClaimAsync(2);
        byte[] token = harness.Session.Players.TokenOf(leaving.PlayerId)!;

        // The client sends the notice and keeps its connection open, so the host sees the drop from the notice alone.
        await leaving.Client.SendAsync(new LeaveRequest());
        await other.Client.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);
        PlayerLink back = await PlayerLink.RejoinAsync(harness, leaving.PlayerId);
        SeatViewUpdate view = await back.Client.WaitForViewAsync(_ => true);

        Assert.Equal(new SeatId(1), view.View.Seat);
        Assert.Equal(token, harness.Session.Players.TokenOf(leaving.PlayerId));
    }

    /// <summary>After a normal end, a client that does not read is let go two seconds after the host wants to leave.</summary>
    [Fact]
    public async Task AClientThatDoesNotReadIsLetGoTwoSecondsAfterTheHostWantsToLeave()
    {
        var clock = new ManualTimeProvider();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 1, time: clock);
        InProcessConnection connection = InProcessConnection.Create();
        var gate = new GatedTransport(connection.HostEnd);
        await harness.Session.AttachAsync(gate, harness.Token);
        await using var slow = new TestClient(connection.ClientEnd, harness.Token);
        await slow.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await using TestClient quick = await harness.ConnectSeatedClientAsync(2);
        await slow.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await quick.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await quick.WaitForAsync<Goodbye>(_ => true);
        // The slow client waits on its send limit of 30 seconds, and the quick one on the short wait for it to close.
        await harness.WaitUntilAsync(() => clock.WaitingTimers == 2 && clock.TimersDueWithin(ClientConnection.CloseLimit) == 1);

        await harness.CancelAsync();
        await harness.WaitUntilAsync(() => clock.TimersDueWithin(ClientConnection.CloseLimit) >= 3);
        clock.Advance(ClientConnection.CloseLimit);
        MatchState final = await harness.Running.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);

        Assert.Equal(MatchPhase.Ended, final.Phase);
        Assert.DoesNotContain(slow.Received, message => message is MatchEnded);
    }

    /// <summary>A cancelled session gives a client that does not read two seconds, and no more.</summary>
    [Fact]
    public async Task ACancelledSessionLetsAClientThatDoesNotReadGoAfterTwoSeconds()
    {
        var clock = new ManualTimeProvider();
        await using var harness = new SessionTestHarness(maps.Map, "HH", time: clock);
        InProcessConnection connection = InProcessConnection.Create();
        var gate = new GatedTransport(connection.HostEnd);
        await harness.Session.AttachAsync(gate, harness.Token);
        await using var slow = new TestClient(connection.ClientEnd, harness.Token);
        await slow.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await gate.Holding;

        await harness.CancelAsync();
        await harness.WaitUntilAsync(() => clock.TimersDueWithin(ClientConnection.CloseLimit) >= 1);
        clock.Advance(ClientConnection.CloseLimit);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => harness.Running.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken));
    }
}
