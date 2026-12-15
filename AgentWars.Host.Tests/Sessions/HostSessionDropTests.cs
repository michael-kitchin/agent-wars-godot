using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests clients that leave, come back, or stop reading.</summary>
/// <remarks>
/// <para>Purpose: Proves a vacant seat does not hold up a turn, a drop after Ready still counts, a seat can be reclaimed, and a stuck client cannot stall the others.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionDropTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A client drops, the other player goes on, and a new client claims the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a dropped seat is vacant at once, does not hold up the turn, and can be reclaimed.</para>
    /// <para>When to use: Run it after a change to claims, drops or client connections.</para>
    /// <para>Expected outcome: Seat1 shows Vacant, turn 2 comes, and the new client gets turn 2 with seat1 Planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task DroppedSeatGoesVacantAndCanBeReclaimed()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await second.WaitForViewAsync(update => update.Seats.Length == 2 && update.View.TurnNumber == 1);

        await first.DisposeAsync();
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.WaitForViewAsync(update => update.View.TurnNumber == 2);
        TestClient replacement = await harness.ConnectSeatedClientAsync(1);
        SeatViewUpdate view = await replacement.WaitForViewAsync(_ => true);

        Assert.Equal((2, SeatPhase.Planning), (view.View.TurnNumber, SessionTestHarness.PhaseOf(view, 1)));
    }

    /// <summary>A client readies with a move and then drops.</summary>
    /// <remarks>
    /// <para>Purpose: Proves orders committed before a disconnect still count for that turn.</para>
    /// <para>When to use: Run it after a change to claims, drops or client connections.</para>
    /// <para>Expected outcome: After a one-turn match the first seat's unit stands on cell 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task OrdersCommittedBeforeADropStillCount()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 1, seed: 1);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        UnitMove move = TestPlans.FirstMove((await first.WaitForViewAsync(_ => true)).View, maps.Map);

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [move] }));
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);
        await first.DisposeAsync();
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        MatchState final = await harness.Running;

        Assert.Equal(move.To, final.Units.Single(unit => unit.Id == move.Unit).Cell);
    }

    /// <summary>A seat that had committed is reclaimed while the other human still plans.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the new client can finish the match even though the old orders still counted.</para>
    /// <para>When to use: Run it after a change to claims, drops or client connections.</para>
    /// <para>Expected outcome: The new player and the other human both end on turn 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ReclaimedSeatThatHadCommittedFinishesTheMatch()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        UnitMove move = TestPlans.FirstMove((await first.WaitForViewAsync(_ => true)).View, maps.Map);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [move] }));
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);
        await first.DisposeAsync();
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);

        Task<MatchView> replacement = harness.PlayAsync(1);
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) != SeatPhase.Vacant);
        // That view may already stand for every change of this turn, so no other one needs to come before this Ready.
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        MatchEnded secondEnded = await second.PlayToEndAsync();
        MatchView replacementFinal = await replacement;

        Assert.Equal((4, 4), (secondEnded.FinalView.TurnNumber, replacementFinal.TurnNumber));
    }

    /// <summary>A client that stops reading and floods claims is cut off.</summary>
    /// <remarks>
    /// <para>Purpose: Proves one stuck client cannot stall the match for the others.</para>
    /// <para>When to use: Run it after a change to claims, drops or client connections.</para>
    /// <para>Expected outcome: The stuck transport is disposed and the other player finishes the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ClientThatStopsReadingIsCutOff()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3);
        var stuck = new StuckTransport(new SeatId(1));
        await harness.Session.AttachAsync(stuck, harness.Token);

        MatchView final = await harness.PlayAsync(2);
        await stuck.Disposed.WaitAsync(harness.Token);

        Assert.Equal(4, final.TurnNumber);
    }

    /// <summary>A client that reads slowly keeps its seat while another client sends a flood of requests.</summary>
    /// <remarks>
    /// <para>Purpose: Proves one client's requests cannot fill another client's queue and get it cut off.</para>
    /// <para>When to use: Run it after a change to how messages are queued for clients.</para>
    /// <para>Expected outcome: The slow player finishes the match, although more views were made for it than its queue holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task SlowClientSurvivesAnotherClientsFlood()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3);
        InProcessConnection connection = InProcessConnection.Create();
        var slow = new GatedTransport(connection.HostEnd);
        await harness.Session.AttachAsync(slow, harness.Token);
        Task<MatchView> slowPlayer = ScriptedPlayer.PlayAsync(connection.ClientEnd, new SeatId(1), _ => maps.Map, harness.Token);
        TestClient flooder = await harness.ConnectSeatedClientAsync(2);
        await flooder.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Planning);

        for (int count = 0; count < 300; count++)
        {
            await flooder.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            await flooder.SendAsync(new UnreadyRequest(1));
        }

        // The rejection of this request shows that the host has handled the whole flood.
        await flooder.SendAsync(new ClaimSeatRequest(new SeatId(2)));
        await flooder.WaitForAsync<RequestRejected>(_ => true);
        slow.Open();
        await flooder.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await flooder.PlayToEndAsync();
        MatchView final = await slowPlayer;

        Assert.Equal(4, final.TurnNumber);
    }

    /// <summary>A client that is slow to take its last messages still gets the end of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The short wait for clients to close must not cut off a client whose messages are still on their way.</para>
    /// <para>When to use: Run it after a change to how a session ends. The clock moves by hand, so nothing waits for a limit.</para>
    /// <para>Expected outcome: After the time that a client has to close has passed, the slow client still gets the match end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task SlowClientStillGetsTheEndOfTheMatch()
    {
        var clock = new ManualTimeProvider();
        await using var harness = new ModelSessionHarness(maps.Map, "HH", new FakeModelCalls((_, _, _) => throw new InvalidOperationException("No seat is led by a model.")), new ModelSessionSetup { TurnLimit = 1, Time = clock });
        InProcessConnection connection = InProcessConnection.Create();
        var gate = new GatedTransport(connection.HostEnd);
        await harness.Session.AttachAsync(gate, harness.Token);
        await using var slow = new TestClient(connection.ClientEnd, harness.Token);
        await slow.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await using TestClient quick = await harness.ConnectSeatedClientAsync(2);
        await slow.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await quick.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await quick.WaitForAsync<MatchEnded>(_ => true);
        // The slow client waits on its long send limit. The quick one may still be finishing its sends, so wait until its short
        // close limit has started: a clock moved before then would never reach it.
        await harness.WaitUntilAsync(() => clock.WaitingTimers == 2 && clock.TimersDueWithin(ClientConnection.CloseLimit) == 1);

        clock.Advance(ClientConnection.CloseLimit);
        await quick.Closed;
        gate.Open();

        await slow.WaitForAsync<MatchEnded>(_ => true);
    }

    /// <summary>A connection that fails in an unexpected way is dropped like any other.</summary>
    /// <remarks>
    /// <para>Purpose: Proves no kind of failure in one connection can hold a seat or end the match.</para>
    /// <para>When to use: Run it after a change to claims, drops or client connections.</para>
    /// <para>Expected outcome: The other player finishes the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ConnectionThatFailsUnexpectedlyIsDropped()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3);
        await harness.Session.AttachAsync(new FaultyTransport(new SeatId(1)), harness.Token);

        MatchView final = await harness.PlayAsync(2);

        Assert.Equal(4, final.TurnNumber);
    }
}
