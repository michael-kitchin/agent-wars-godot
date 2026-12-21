using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Pausing;

/// <summary>The stand-in commander, which plays a seat for a player who dropped.</summary>
/// <remarks>
/// <para>Purpose: Proves when the stand-in takes a seat, what it may read and write, and how a player takes the seat back.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes, with no real model and no network.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class StandInSeatsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The model of the stand-in.</summary>
    private const string StandInModel = "stand/in-model";

    /// <summary>Makes the setup of the stand-in.</summary>
    private static StandInSetup Setup() => new(new ApiKey("stand-in-key-not-real"), StandInModel, null, ProviderSort.Throughput, DoctrineChoice.Balanced);

    /// <summary>Makes the session ask the host what to do when a player drops.</summary>
    private static MatchState AskHost(MatchState state) =>
        state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } };

    /// <summary>Starts a match of humans whose host seat is the first.</summary>
    private ModelSessionHarness Start(string seats, StandInModelCalls calls, int turnLimit = 4, bool setUp = true)
    {
        ModelSessionHarness? harness = null;
        calls.Read = () => harness!.Match.State;
        harness = new ModelSessionHarness(maps.Map, seats, calls, new ModelSessionSetup { HostSeat = 1, TurnLimit = turnLimit, LedSeats = new HashSet<int>(), StandIn = setUp ? Setup() : null, Prepare = AskHost, WaitsForObserver = false });
        return harness;
    }

    /// <summary>Waits until the host has been asked, and answers that the stand-in plays the seat.</summary>
    private static async Task DropAndChooseAsync(TestClient host, TestClient dropped, params int[] seats)
    {
        await dropped.DisposeAsync();
        foreach (int seat in seats)
        {
            await host.SendAsync(new AnswerDropRequest(new SeatId(seat), DropAnswer.StandIn));
        }
    }

    /// <summary>Makes sure the host's earlier requests were handled, with a request that is always refused.</summary>
    private static async Task RoundTripAsync(TestClient host)
    {
        await host.SendAsync(new ClaimSeatRequest(new SeatId(6)));
        await host.WaitForAsync<RequestRejected>(rejected => rejected.Reason != RejectionReason.NoQuestion && rejected.Reason != RejectionReason.NotHostSeat);
    }

    private static SeatStatus StatusOf(SeatViewUpdate update, int seat) => update.Seats.First(row => row.Seat.Number == seat);

    /// <summary>The choice waits for the next planning phase, and the stand-in is asked from then on.</summary>
    [Fact]
    public async Task TheStandInTakesTheSeatWhenTheNextTurnOpensAndIsAskedThen()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start("HH", calls);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);

        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await RoundTripAsync(host);
        (SeatKind kindBefore, int callsBefore) = (harness.Match.State.Seats[1].Kind, calls.Of(StandInModel).Length);
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2 && StatusOf(update, 2).IsStandIn);
        await harness.WaitUntilAsync(() => calls.Of(StandInModel).Length > 0);

        Assert.Equal((SeatKind.Human, 0), (kindBefore, callsBefore));
        Assert.All(calls.Of(StandInModel), call => Assert.Equal(2, call.Seat));
        Assert.True(harness.Match.State.Seats[1].IsStandIn);
        Assert.Equal(SeatKind.Human, StatusOf(host.Received.OfType<SeatViewUpdate>().Last(), 2).Kind);
    }

    /// <summary>A player who comes back before the next turn opens keeps the seat, and the stand-in is never asked.</summary>
    [Fact]
    public async Task APlayerWhoReturnsBeforeTheNextTurnKeepsTheSeatAndNoModelIsAsked()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start("HH", calls);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await RoundTripAsync(host);

        TestClient back = await harness.ConnectSeatedClientAsync(2);

        // The claim travels on its own connection, so wait until the host sees the seat held before its Ready can resolve the turn.
        await host.WaitForViewAsync(update => update.Seats.Length == 2 && update.Seats.All(seat => seat.Phase != SeatPhase.Vacant));
        await back.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await RoundTripAsync(host);

        Assert.Empty(calls.Calls);
        Assert.Equal(SeatKind.Human, harness.Match.State.Seats[1].Kind);
        Assert.False(harness.Match.State.Seats[1].IsStandIn);
    }

    /// <summary>A player who comes back during a call gets the seat at once, and the stand-in's late answer commits nothing.</summary>
    [Fact]
    public async Task APlayerWhoReturnsDuringTheCallGetsTheSeatAndTheLateAnswerIsIgnored()
    {
        var calls = new StandInModelCalls();
        calls.Held[2] = true;
        await using ModelSessionHarness harness = Start("HH", calls);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        // The stand-in talks before it is asked for orders, and only the call for orders is held, so the player returns during that one.
        await harness.WaitUntilAsync(() => calls.OrdersOf(StandInModel).Length > 0);
        int callsBefore = calls.Of(StandInModel).Length;

        TestClient back = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[1].Kind == SeatKind.Human);
        calls.Release(2);
        await RoundTripAsync(host);
        await back.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await RoundTripAsync(host);
        SeatStatus after = StatusOf(host.Received.OfType<SeatViewUpdate>().Last(), 2);

        Assert.Equal((SeatPhase.Planning, callsBefore, 1), (after.Phase, calls.Of(StandInModel).Length, calls.OrdersOf(StandInModel).Length));
        Assert.False(after.IsStandIn);
    }

    /// <summary>The stand-in's notes stay unread while the match runs, while its broadcast is public, and the notes appear when the match has ended.</summary>
    [Fact]
    public async Task TheNotesOfTheStandInStayHiddenUntilTheMatchEnds()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start("HH", calls, turnLimit: 2);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await ClockTestKit.ReceivedAsync<CommanderWordsUpdate>(host, update => update.Lines.Any(line => line.Broadcast == StandInModelCalls.BroadcastOf(2)));
        await RoundTripAsync(host);
        bool leakedWhileRunning = host.Received.OfType<CommanderWordsUpdate>().SelectMany(update => update.Lines).Any(line => line.Strategy is not null && line.Strategy.Contains(StandInModelCalls.StrategyOf(2), StringComparison.Ordinal));

        await host.SendAsync(new ReadyRequest(2, OrderSet.Empty));
        await ClockTestKit.ReceivedAsync<CommanderWordsUpdate>(host, update => update.Lines.Any(line => line.Strategy is not null && line.Strategy.Contains(StandInModelCalls.StrategyOf(2), StringComparison.Ordinal)));

        Assert.False(leakedWhileRunning);
    }

    /// <summary>Two stand-ins have their own commanders, and each keeps only its own notes.</summary>
    [Fact]
    public async Task TwoStandInsKeepTheirOwnMemory()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start("HHH", calls, turnLimit: 4);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        await host.WaitForViewAsync(update => update.Seats.Length == 3);
        await second.DisposeAsync();
        await third.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await host.SendAsync(new AnswerDropRequest(new SeatId(3), DropAnswer.StandIn));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await harness.WaitUntilAsync(() => calls.Of(StandInModel).Any(call => call.Seat == 2) && calls.Of(StandInModel).Any(call => call.Seat == 3));
        await host.WaitForViewAsync(update => StatusOf(update, 2).Phase == SeatPhase.Ready && StatusOf(update, 3).Phase == SeatPhase.Ready);
        await host.SendAsync(new ReadyRequest(2, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 3);
        await harness.WaitUntilAsync(() => calls.Of(StandInModel).Count(call => call.Seat == 2) >= 2 && calls.Of(StandInModel).Count(call => call.Seat == 3) >= 2);

        string[] ofSecond = [.. harness.Match.State.Seats[1].Memory.TurnNotes.Select(note => note.StrategyText ?? string.Empty).Where(text => text.Length > 0)];
        string[] ofThird = [.. harness.Match.State.Seats[2].Memory.TurnNotes.Select(note => note.StrategyText ?? string.Empty).Where(text => text.Length > 0)];
        Assert.NotEmpty(ofSecond);
        Assert.NotEmpty(ofThird);
        Assert.All(ofSecond, text => Assert.Equal(StandInModelCalls.StrategyOf(2), text));
        Assert.All(ofThird, text => Assert.Equal(StandInModelCalls.StrategyOf(3), text));
    }

    /// <summary>A session with no stand-in set up refuses the answer, and no other key is used.</summary>
    [Fact]
    public async Task WithoutASetupTheAnswerIsRefusedAndNothingIsAsked()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start("HH", calls, setUp: false);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);

        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        RequestRejected refused = await host.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.NoStandIn);

        Assert.Empty(calls.Calls);
        Assert.Equal("No stand-in commander is set up.", refused.Detail);
    }

    /// <summary>An observer is refused while the stand-in plays a seat, and a client that watches nothing is sent none of the stand-in's notes.</summary>
    /// <remarks>
    /// <para>Purpose: The stand-in's seat still counts as a human seat that plays, so no observer of every side can read its private records during the match. A client that is not seated gets no words at all.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The request is refused with the sentence for a playing human seat, and nothing the client received holds the stand-in's strategy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverIsRefusedWhileTheStandInPlaysAndReadsNoNote()
    {
        var calls = new StandInModelCalls();
        calls.Held[2] = true;
        await using ModelSessionHarness harness = Start("HH", calls, turnLimit: 30);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await harness.WaitUntilAsync(() => calls.Of(StandInModel).Length > 0);
        TestClient observer = await harness.ConnectClientAsync();

        await observer.SendAsync(new ObserveRequest(null));
        RequestRejected refused = await observer.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.ObserveRefused);
        calls.Release(2);
        await ClockTestKit.ReceivedAsync<CommanderWordsUpdate>(host, update => update.Lines.Any(line => line.Broadcast == StandInModelCalls.BroadcastOf(2)));
        await RoundTripAsync(host);

        Assert.Equal("A human seat is still playing.", refused.Detail);
        Assert.DoesNotContain(observer.Received, message => message is CommanderWordsUpdate or ObserverViewUpdate or RelationsUpdate);
    }

    /// <summary>Another answer takes back a stand-in that has not taken over yet.</summary>
    /// <remarks>
    /// <para>Purpose: The host player may think again before the next turn, and a model call costs money.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The seat plays its standing orders, stays a person's, and no model is asked.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AnotherAnswerTakesTheStandInBack()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start("HH", calls);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);

        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandingOrders));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await RoundTripAsync(host);

        Assert.Empty(calls.Calls);
        Assert.False(harness.Match.State.Seats[1].IsStandIn);
    }
}
