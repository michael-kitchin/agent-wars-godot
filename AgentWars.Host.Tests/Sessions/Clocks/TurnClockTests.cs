using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Clocks;

/// <summary>Checks the clock that limits the planning of a turn, in a whole session on a clock that the test moves.</summary>
/// <remarks>
/// <para>Purpose: With the turn timer on, no human can hold up the match. With it off, nothing changes.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class TurnClockTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private SessionTestHarness Harness(ManualTimeProvider clock, string seats = "HH", int? minutes = 2) =>
        new(maps.Map, seats, turnLimit: 5, time: clock, prepare: minutes is { } on ? state => ClockTestKit.TimerOn(state, on) : null);

    /// <summary>The clock starts when every connected human has watched the playback, and not before.</summary>
    [Fact]
    public async Task TheClockStartsWhenEveryPlaybackIsDone()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.Seats.Length == 2);
        await second.WaitForViewAsync(_ => true);

        await first.SendAsync(new PlaybackFinishedRequest(1));
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(first.Received, message => message is ClockUpdate);
        await second.SendAsync(new PlaybackFinishedRequest(1));

        ClockUpdate update = await ClockTestKit.ReceivedAsync<ClockUpdate>(first, _ => true);
        Assert.Equal(new ClockUpdate(ClockKind.Turn, 120_000, 120_000, true), update);
        Assert.Equal(update, await ClockTestKit.ReceivedAsync<ClockUpdate>(second, _ => true));
    }

    /// <summary>A player who never says that the playback ended holds the clock for 60 seconds at most.</summary>
    [Fact]
    public async Task TheClockStartsSixtySecondsAfterTheTurnOpenedAtTheLatest()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.Seats.Length == 2);
        await first.SendAsync(new PlaybackFinishedRequest(1));

        int seconds = await ClockTestKit.AdvanceUntilAsync(time, () => first.Received.OfType<ClockUpdate>().Any());

        Assert.InRange(seconds, 59, 62);
        Assert.NotNull(second);
    }

    /// <summary>A player who leaves during the playback holds nobody up.</summary>
    [Fact]
    public async Task APlayerWhoLeavesDuringThePlaybackHoldsNobodyUp()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.Seats.Length == 2);
        await first.SendAsync(new PlaybackFinishedRequest(1));
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(first.Received, message => message is ClockUpdate);

        await second.DisposeAsync();

        await ClockTestKit.ReceivedAsync<ClockUpdate>(first, _ => true);
    }

    /// <summary>With the timer off, no clock message is ever sent and the turn plays as before.</summary>
    [Fact]
    public async Task WithTheTimerOffNoClockMessageIsSent()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time, minutes: null);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.Seats.Length == 2);
        await first.SendAsync(new PlaybackFinishedRequest(1));
        await second.SendAsync(new PlaybackFinishedRequest(1));
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.DoesNotContain(first.Received, message => message is ClockUpdate or SendNow);
        Assert.Equal(0, time.WaitingTimers);
    }

    /// <summary>At zero a seat that is not Ready is asked for its drafts, and a seat that is Ready is left alone.</summary>
    [Fact]
    public async Task AtZeroOnlyTheSeatsThatAreNotReadyAreAsked()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        (TestClient first, TestClient second) = await StartedAsync(harness);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Ready);

        await ClockTestKit.AdvanceUntilAsync(time, () => first.Received.OfType<SendNow>().Any(), stepSeconds: 15);

        Assert.Equal(new SendNow(ClockKind.Turn, 1), first.Received.OfType<SendNow>().Single());
        Assert.DoesNotContain(second.Received, message => message is SendNow);
        ClockUpdate last = first.Received.OfType<ClockUpdate>().Last();
        Assert.Equal((0L, false), (last.RemainingMilliseconds, last.Running));
    }

    /// <summary>The legal draft orders are kept and the bad ones dropped with a reason, and the turn goes on.</summary>
    [Fact]
    public async Task TheLegalDraftsAreKeptAndTheBadOnesDropped()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        (TestClient first, TestClient second) = await StartedAsync(harness);
        // The seats' view is already here. Waiting for another one would hang when none follows.
        UnitMove good = TestPlans.FirstMove(first.Received.OfType<SeatViewUpdate>().Last().View, maps.Map);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await ClockTestKit.ReceivedAsync<SeatViewUpdate>(first, update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Ready);
        // One second at a time, so that the five seconds to answer cannot pass between the zero and this test's answer.
        await ClockTestKit.AdvanceUntilAsync(time, () => first.Received.OfType<SendNow>().Any());

        await first.SendAsync(new TimedReadyRequest(1, OrderSet.Empty with { Moves = [good, good] }));

        OrdersDropped dropped = await ClockTestKit.ReceivedAsync<OrdersDropped>(first, _ => true);
        Assert.Equal(ClockKind.Turn, dropped.Clock);
        Assert.Single(dropped.Problems);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);
    }

    /// <summary>A seat that does not answer in 5 seconds commits nothing, and the turn goes on.</summary>
    [Fact]
    public async Task ASeatThatDoesNotAnswerCommitsNothingAfterFiveSeconds()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        (TestClient first, TestClient second) = await StartedAsync(harness);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await ClockTestKit.ReceivedAsync<SeatViewUpdate>(first, update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Ready);
        await ClockTestKit.AdvanceUntilAsync(time, () => first.Received.OfType<SendNow>().Any(), stepSeconds: 15);

        int seconds = await ClockTestKit.AdvanceUntilAsync(time, () => first.Received.OfType<SeatViewUpdate>().Any(update => update.View.TurnNumber == 2));

        Assert.InRange(seconds, 4, 7);
        Assert.Empty(first.Received.OfType<OrdersDropped>());
    }

    /// <summary>After zero nobody can take Ready back, and orders that were not asked for are rejected as stale.</summary>
    [Fact]
    public async Task AfterZeroNobodyCanTakeReadyBackAndUnaskedDraftsAreStale()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        (TestClient first, TestClient second) = await StartedAsync(harness);
        await second.SendAsync(new TimedReadyRequest(1, OrderSet.Empty));
        RequestRejected early = await second.WaitForAsync<RequestRejected>(_ => true);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await ClockTestKit.ReceivedAsync<SeatViewUpdate>(first, update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Ready);
        await ClockTestKit.AdvanceUntilAsync(time, () => first.Received.OfType<SendNow>().Any(), stepSeconds: 15);

        await second.SendAsync(new UnreadyRequest(1));
        RequestRejected unready = await second.WaitForAsync<RequestRejected>(_ => true);
        await second.SendAsync(new TimedReadyRequest(1, OrderSet.Empty));
        RequestRejected unasked = await second.WaitForAsync<RequestRejected>(_ => true);
        await first.SendAsync(new TimedReadyRequest(0, OrderSet.Empty));
        RequestRejected late = await first.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.StaleTurn, early.Reason);
        Assert.Equal(RejectionReason.TimeIsUp, unready.Reason);
        Assert.Equal(RejectionReason.StaleTurn, unasked.Reason);
        Assert.Equal(RejectionReason.StaleTurn, late.Reason);
    }

    /// <summary>Drafts that were sent when the clock ran out are not taken twice, even though the other seat has not answered yet.</summary>
    [Fact]
    public async Task DraftsThatWereSentAtZeroAreNotTakenTwice()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        (TestClient first, TestClient second) = await StartedAsync(harness);
        UnitMove good = TestPlans.FirstMove(first.Received.OfType<SeatViewUpdate>().Last().View, maps.Map);
        await ClockTestKit.AdvanceUntilAsync(time, () => first.Received.OfType<SendNow>().Any() && second.Received.OfType<SendNow>().Any(), stepSeconds: 15);

        await first.SendAsync(new TimedReadyRequest(1, OrderSet.Empty with { Moves = [good] }));
        await first.SendAsync(new TimedReadyRequest(1, OrderSet.Empty with { Moves = [good] }));

        RequestRejected again = await ClockTestKit.ReceivedAsync<RequestRejected>(first, _ => true);
        Assert.Equal(RejectionReason.StaleTurn, again.Reason);
    }

    /// <summary>The next turn gets a fresh clock.</summary>
    [Fact]
    public async Task TheNextTurnGetsAFreshClock()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        (TestClient first, TestClient second) = await StartedAsync(harness);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        await first.SendAsync(new PlaybackFinishedRequest(2));
        await second.SendAsync(new PlaybackFinishedRequest(2));

        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (first.Received.OfType<ClockUpdate>().Count(update => update is { Running: true, TotalMilliseconds: 120_000 }) < 2)
        {
            Assert.True(DateTime.UtcNow < limit, "The second clock did not start.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Seats two humans and starts the turn clock.</summary>
    /// <param name="harness">The harness.</param>
    private static async Task<(TestClient First, TestClient Second)> StartedAsync(SessionTestHarness harness)
    {
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.Seats.Length == 2);
        await first.SendAsync(new PlaybackFinishedRequest(1));
        await second.SendAsync(new PlaybackFinishedRequest(1));
        await ClockTestKit.ReceivedAsync<ClockUpdate>(first, _ => true);
        await ClockTestKit.ReceivedAsync<ClockUpdate>(second, _ => true);
        return (first, second);
    }
}
