using AgentWars.Core.Battles;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Pausing;

/// <summary>Checks the pause that holds a match while it waits for a player who dropped.</summary>
/// <remarks>
/// <para>Purpose: Each option and answer, the pause for nobody connected, the saved file on entry, who may answer, the two minutes of a dedicated host and the battle that a dropped player leaves.</para>
/// <para>When to use: Run by the test runner, with the in-process topology unless a case needs signed-in players.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class MatchPauseTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Battles between a human and an AI side only.</summary>
    private static readonly BattleSettings HumansVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    /// <summary>Sets the options of several humans on a state.</summary>
    /// <param name="drops">What a drop does.</param>
    /// <param name="pause">The pause on disconnect option.</param>
    private static Func<MatchState, MatchState> Options(PlayerDrops drops, PauseOnDisconnect pause = PauseOnDisconnect.AnyMatch) =>
        state => state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = drops, PauseOnDisconnect = pause } } };

    /// <summary>Makes a session of two humans, the first of which is the host.</summary>
    /// <param name="drops">What a drop does.</param>
    /// <param name="seats">The seat code.</param>
    /// <param name="pause">The pause on disconnect option.</param>
    private SessionTestHarness Harness(PlayerDrops drops, string seats = "HH", PauseOnDisconnect pause = PauseOnDisconnect.AnyMatch) =>
        new(maps.Map, seats, turnLimit: 3, hostSeat: 1, prepare: Options(drops, pause));

    /// <summary>Sends a request that the host refuses, and waits for the refusal, so that the session has read everything sent before it.</summary>
    /// <param name="client">A seated client.</param>
    private static async Task RoundTripAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(3)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>A drop under Ask the host pauses the match with an open question that only the host may answer.</summary>
    [Fact]
    public async Task ADropUnderAskTheHostPausesWithAQuestionForTheHost()
    {
        await using SessionTestHarness harness = Harness(PlayerDrops.AskHost);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.WaitForViewAsync(_ => true);

        await other.DisposeAsync();
        PauseUpdate update = await ClockTestKit.ReceivedAsync<PauseUpdate>(host, paused => paused.Paused);
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(view => SessionTestHarness.PhaseOf(view, 1) == SeatPhase.Ready);
        await RoundTripAsync(host);

        Assert.Equal((PauseCause.WaitingForSeats, true, true), (update.Cause, update.QuestionOpen, update.CanAnswer));
        Assert.Equal([new SeatId(2)], update.Seats);
        Assert.Equal(1, harness.Match.State.TurnNumber);
    }

    /// <summary>The answer standing orders ends the pause at once and the turn resolves.</summary>
    [Fact]
    public async Task StandingOrdersEndThePauseAndTheTurnResolves()
    {
        await using SessionTestHarness harness = Harness(PlayerDrops.AskHost);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, paused => paused.Paused);
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandingOrders));

        await host.WaitForViewAsync(view => view.View.TurnNumber == 2);
        PauseUpdate last = host.Received.OfType<PauseUpdate>().Last();
        Assert.False(last.Paused);
    }

    /// <summary>The answer wait keeps the match paused until the player returns, and the player's return ends the pause.</summary>
    [Fact]
    public async Task WaitingHoldsUntilThePlayerReturns()
    {
        await using SessionTestHarness harness = Harness(PlayerDrops.AskHost);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, paused => paused.Paused);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.Wait));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, paused => paused.Paused && !paused.QuestionOpen);
        await RoundTripAsync(host);
        Assert.Equal(1, harness.Match.State.TurnNumber);

        TestClient back = await harness.ConnectSeatedClientAsync(2);
        await back.WaitForViewAsync(_ => true);
        await back.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await host.WaitForViewAsync(view => view.View.TurnNumber == 2);
    }

    /// <summary>With the default option a drop asks nothing and the other player's turn resolves.</summary>
    [Fact]
    public async Task ADropUnderStandingOrdersPausesNothing()
    {
        await using SessionTestHarness harness = Harness(PlayerDrops.StandingOrders);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();

        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await host.WaitForViewAsync(view => view.View.TurnNumber == 2);
        Assert.Empty(host.Received.OfType<PauseUpdate>());
    }

    /// <summary>The switch for a seat holds the match when its player drops, under the default option, and releases it when turned off.</summary>
    [Fact]
    public async Task TheSwitchWaitsForAPlayerUnderTheDefaultOption()
    {
        await using SessionTestHarness harness = Harness(PlayerDrops.StandingOrders);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await host.SendAsync(new WaitForPlayerRequest(new SeatId(2), true));
        await RoundTripAsync(host);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, paused => paused.Paused);
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await RoundTripAsync(host);
        Assert.Equal(1, harness.Match.State.TurnNumber);

        await host.SendAsync(new WaitForPlayerRequest(new SeatId(2), false));

        await host.WaitForViewAsync(view => view.View.TurnNumber == 2);
    }

    /// <summary>Only the host may answer, a seat that is connected has no question, and the stand-in is refused while none is set up.</summary>
    [Fact]
    public async Task AnswersAreRefusedFromTheWrongPlayerForTheWrongSeatAndWithoutAStandIn()
    {
        await using SessionTestHarness harness = Harness(PlayerDrops.AskHost, "HHH");
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        await host.WaitForViewAsync(update => update.Seats.Length == 3);
        await third.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(second, paused => paused.Paused);

        await second.SendAsync(new AnswerDropRequest(new SeatId(3), DropAnswer.StandingOrders));
        RequestRejected notHost = await second.WaitForAsync<RequestRejected>(_ => true);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.Wait));
        RequestRejected connected = await host.WaitForAsync<RequestRejected>(_ => true);
        await host.SendAsync(new AnswerDropRequest(new SeatId(3), DropAnswer.StandIn));
        RequestRejected noStandIn = await host.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal((RejectionReason.NotHostSeat, RejectionReason.NoQuestion, RejectionReason.NoStandIn), (notHost.Reason, connected.Reason, noStandIn.Reason));
        Assert.True(host.Received.OfType<PauseUpdate>().Last().QuestionOpen);
        Assert.False(second.Received.OfType<PauseUpdate>().Last().CanAnswer);
    }

    /// <summary>When nobody is connected the match pauses, saves a file, and the first human back is told.</summary>
    [Fact]
    public async Task NobodyConnectedPausesSavesAndTheFirstReturnIsTold()
    {
        await using SessionTestHarness harness = Harness(PlayerDrops.StandingOrders, "HHA");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.Seats.Length == 3);
        await second.WaitForViewAsync(_ => true);
        int before = harness.Store.States.Count;

        await first.DisposeAsync();
        await second.DisposeAsync();
        await harness.WaitUntilAsync(() => harness.Store.States.Count > before);
        TestClient back = await harness.ConnectSeatedClientAsync(1);
        PauseUpdate told = await ClockTestKit.ReceivedAsync<PauseUpdate>(back, update => update.ResumedAfterEmpty);

        Assert.Equal(1, harness.Match.State.TurnNumber);
        Assert.False(told.Paused);
    }

    /// <summary>A match with AI seats plays on when nobody is connected and only all-human matches pause.</summary>
    [Fact]
    public async Task AMatchWithAiSeatsPlaysOnUnderTheAllHumanOption()
    {
        await using SessionTestHarness harness = Harness(PlayerDrops.StandingOrders, "HA", PauseOnDisconnect.AllHumanOnly);
        TestClient only = await harness.ConnectSeatedClientAsync(1);
        await only.WaitForViewAsync(update => update.Seats.Length == 2);

        await only.DisposeAsync();

        await harness.Running.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);
        Assert.True(harness.Match.IsEnded);
    }

    /// <summary>A match with a human and AI seats pauses by default when the human drops.</summary>
    [Fact]
    public async Task AMatchWithAiSeatsPausesByDefaultWhenTheHumanDrops()
    {
        await using SessionTestHarness harness = Harness(PlayerDrops.StandingOrders, "HA");
        TestClient only = await harness.ConnectSeatedClientAsync(1);
        await only.WaitForViewAsync(update => update.Seats.Length == 2);
        int before = harness.Store.States.Count;

        await only.DisposeAsync();
        await harness.WaitUntilAsync(() => harness.Store.States.Count > before);
        TestClient back = await harness.ConnectSeatedClientAsync(1);
        await ClockTestKit.ReceivedAsync<PauseUpdate>(back, update => update.ResumedAfterEmpty);

        Assert.Equal(1, harness.Match.State.TurnNumber);
    }

    /// <summary>A battle that waits for its dropped player is left when the host answers standing orders, and the turn goes on.</summary>
    [Fact]
    public async Task StandingOrdersTakeADroppedPlayerOutOfAWaitingBattle()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAH", turnLimit: 3, hostSeat: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2));
        TestClient fighter = await harness.ConnectSeatedClientAsync(1);
        TestClient host = await harness.ConnectSeatedClientAsync(3);
        await fighter.WaitForViewAsync(view => view.Seats.Length == 3 && view.Seats.All(seat => seat.Phase != SeatPhase.Vacant));
        await fighter.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await fighter.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await fighter.DisposeAsync();
        PauseUpdate waiting = await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.QuestionOpen);
        Assert.NotNull(harness.Match.State.Battle);

        await host.SendAsync(new AnswerDropRequest(new SeatId(1), DropAnswer.StandingOrders));

        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        Assert.Equal([new SeatId(1)], waiting.Seats);
    }

    /// <summary>On a dedicated host, another seated player may answer only after two minutes with no answer.</summary>
    [Fact]
    public async Task OnADedicatedHostAnotherPlayerMayAnswerAfterTwoMinutes()
    {
        var time = new ManualTimeProvider();
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, time: time, topology: topology, prepare: Options(PlayerDrops.AskHost), configure: options => options with { Dedicated = true });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        await first.WaitForViewAsync(update => update.Seats.Length == 3);
        await third.WaitForViewAsync(_ => true);
        await second.WaitForViewAsync(_ => true);

        await first.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(third, update => update.Paused);
        await third.SendAsync(new AnswerDropRequest(new SeatId(1), DropAnswer.StandingOrders));
        RequestRejected early = await third.WaitForAsync<RequestRejected>(_ => true);
        await harness.WaitUntilAsync(() => time.WaitingTimers > 0);
        time.Advance(TimeSpan.FromMinutes(2));
        await ClockTestKit.ReceivedAsync<PauseUpdate>(third, update => update.CanAnswer);
        await third.SendAsync(new AnswerDropRequest(new SeatId(1), DropAnswer.StandingOrders));

        await ClockTestKit.ReceivedAsync<PauseUpdate>(third, update => !update.Paused);
        Assert.Equal(RejectionReason.NotHostSeat, early.Reason);
    }

    /// <summary>The turn clock stops while the match is paused and goes on with the time that was left.</summary>
    [Fact]
    public async Task ThePauseStopsTheTurnClockAndItGoesOnWithTheTimeLeft()
    {
        var time = new ManualTimeProvider();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3, hostSeat: 1, time: time, prepare: state => ClockTestKit.TimerOn(Options(PlayerDrops.AskHost)(state)));
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await host.SendAsync(new PlaybackFinishedRequest(1));
        await other.SendAsync(new PlaybackFinishedRequest(1));
        await ClockTestKit.ReceivedAsync<ClockUpdate>(host, update => update.Running);

        await other.DisposeAsync();
        ClockUpdate stopped = await ClockTestKit.ReceivedAsync<ClockUpdate>(host, update => !update.Running && update.Clock == ClockKind.Turn);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandingOrders));
        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (host.Received.OfType<ClockUpdate>().Count(update => update.Running) < 2)
        {
            Assert.True(DateTime.UtcNow < limit, "The clock did not go on.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }

        Assert.Equal(120_000, stopped.RemainingMilliseconds);
        Assert.Equal(120_000, host.Received.OfType<ClockUpdate>().Last(update => update.Running).RemainingMilliseconds);
    }

    /// <summary>A battle may not be started while the match is paused.</summary>
    [Fact]
    public async Task NoBattleStartsDuringAPause()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, hostSeat: 1, prepare: state => Options(PlayerDrops.AskHost)(BattleScenes.Contested(maps.Map, state, HumansVersusAi, 1, 3)));
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 3);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused);

        await host.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));

        Assert.Equal(RejectionReason.MatchPaused, (await host.WaitForAsync<RequestRejected>(_ => true)).Reason);
    }
}
