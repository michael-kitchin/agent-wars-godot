using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Pausing;

/// <summary>Checks what the pause does with the parts of a match that are already moving: model calls, offers, battles and orders.</summary>
/// <remarks>
/// <para>Purpose: The cases of the pause that meet something already running, and the matches that must never begin paused.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes, with no fixed wait: each waits for a state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class MatchPauseSurvivalTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Battles between players and AI sides, and between players.</summary>
    private static readonly BattleSettings Everyone = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>Sets the options of several humans on a state.</summary>
    /// <param name="drops">What a drop does.</param>
    /// <param name="pause">The pause on disconnect option.</param>
    private static Func<MatchState, MatchState> Options(PlayerDrops drops, PauseOnDisconnect pause = PauseOnDisconnect.AnyMatch) =>
        state => state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = drops, PauseOnDisconnect = pause } } };

    /// <summary>Sends a request that the host refuses, and waits for the refusal, so that the session has read everything sent before it.</summary>
    /// <param name="client">A seated client.</param>
    private static async Task RoundTripAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(6)));
        await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason != RejectionReason.NoQuestion && rejected.Reason != RejectionReason.NotHostSeat);
    }

    /// <summary>A model call that runs when the pause begins may finish, and its orders count.</summary>
    [Fact]
    public async Task AModelCallThatRunsDuringAPauseFinishesAndItsOrdersAreKept()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = gates.Start(maps.Map, "HHA", new ModelSessionSetup { HostSeat = 1, LedSeats = new HashSet<int> { 3 }, Prepare = Options(PlayerDrops.AskHost) });
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 3);
        await harness.WaitUntilAsync(() => gates.Started.ContainsKey(3));

        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused);
        await RoundTripAsync(host);
        bool cancelled = gates.Cancelled.ContainsKey(3);
        gates.Release(3);
        await host.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 3) == SeatPhase.Ready);
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandingOrders));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.False(cancelled);
    }

    /// <summary>An offer that waits for an absent seat is not answered as Ignore while the match is paused, and is when the pause ends.</summary>
    [Fact]
    public async Task AnOfferToAnAbsentSeatWaitsForThePauseToEnd()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, hostSeat: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, Everyone, 1, 2));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient host = await harness.ConnectSeatedClientAsync(3);
        await host.WaitForViewAsync(update => update.Seats.Length == 3);
        await host.SendAsync(new WaitForPlayerRequest(new SeatId(1), true));
        await host.SendAsync(new WaitForPlayerRequest(new SeatId(2), true));
        await second.WaitForViewAsync(_ => true);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await harness.WaitUntilAsync(() => harness.Match.Battles.OffersOpen);
        SeatId asked = harness.Match.Battles.Asking!.Value;
        TestClient absent = asked.Number == 1 ? first : second;

        await absent.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused);
        await RoundTripAsync(host);
        bool stillOpen = harness.Match.Battles.OffersOpen;
        int turnWhilePaused = harness.Match.State.TurnNumber;
        await host.SendAsync(new WaitForPlayerRequest(asked, false));

        // The seat that stayed is asked next, and ignores its offer.
        TestClient stayed = asked.Number == 1 ? second : first;
        await harness.WaitUntilAsync(() => harness.Match.Battles.Asking is { } next && next != asked);
        await stayed.SendAsync(new BattleChoiceRequest(1, null));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.True(stillOpen);
        Assert.Equal(1, turnWhilePaused);
        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>Two humans fight, one has a plan for the beat, both drop, and the answer standing orders takes the plan back and ends the battle.</summary>
    [Fact]
    public async Task AWaitingBattleWithAPlanOfAnAbsentSeatEndsWithStandingOrders()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, hostSeat: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, Everyone, 1, 2));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient host = await harness.ConnectSeatedClientAsync(3);
        await host.WaitForViewAsync(update => update.Seats.Length == 3);
        await first.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await first.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await first.SendAsync(new BeatReadyRequest(harness.Match.State.Battle!.Beat, BeatOrders.None));
        await harness.WaitUntilAsync(() => harness.Match.Battles.HasPlan(new SeatId(1)));

        await first.DisposeAsync();
        await second.DisposeAsync();
        PauseUpdate waiting = await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.QuestionOpen && update.Seats.Length == 2);
        await host.SendAsync(new AnswerDropRequest(new SeatId(1), DropAnswer.StandingOrders));
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandingOrders));

        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        Assert.Equal([new SeatId(1), new SeatId(2)], waiting.Seats);
    }

    /// <summary>When the absent seat leaves its battle, the battle that waits in the queue starts and the match is not paused again.</summary>
    [Fact]
    public async Task ALeftBattleLetsTheQueuedBattleStartWithoutAnotherPause()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3, hostSeat: 2, prepare: opening =>
            BattleScenes.ContestedOn(BattleScenes.Contested(maps.Map, opening, Everyone, 1, 3), BattleScenes.OtherHex(maps.Map), 2, 4));
        TestClient fighter = await harness.ConnectSeatedClientAsync(1);
        TestClient host = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 4);
        await fighter.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await harness.WaitUntilAsync(() => harness.Match.State.Battle?.Hex == BattleScenes.Hex(maps.Map));

        // The offers cannot make two battles for one turn here, so the second one is put in the queue as a chosen one would be.
        harness.Match.Battles.Restore([BattleScenes.OtherHex(maps.Map)]);
        Assert.Single(harness.Match.Battles.Chosen);
        await fighter.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(new SeatId(1), DropAnswer.StandingOrders));

        await harness.WaitUntilAsync(() => harness.Match.State.Battle?.Hex == BattleScenes.OtherHex(maps.Map));
        Assert.False(host.Received.OfType<PauseUpdate>().Last().Paused);
    }

    /// <summary>A seat that the host removes leaves the battle that waited for it.</summary>
    [Fact]
    public async Task ARemovedSeatLeavesItsBattle()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, hostSeat: 1, prepare: opening => BattleScenes.Contested(maps.Map, opening, Everyone, 2, 3));
        TestClient host = await harness.ConnectLocalClientAsync();
        await host.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        PlayerLink fighter = await PlayerLink.ConnectAsync(harness, "Halyard");
        await fighter.ClaimAsync(2);
        await fighter.Client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await fighter.Client.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await fighter.Client.DisposeAsync();
        await host.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Vacant);
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is not null);

        await host.SendAsync(new RemovePlayerRequest(new SeatId(2)));

        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        Assert.Null(harness.Session.Players.HolderOf(new SeatId(2)));
    }

    /// <summary>A loaded match and a solo match do not begin paused, and the first human is told of no pause.</summary>
    [Theory]
    [InlineData("HA", false)]
    [InlineData("HA", true)]
    [InlineData("HHA", true)]
    public async Task ALoadedOrSoloMatchNeverBeginsPaused(string seats, bool loaded)
    {
        await using var harness = new SessionTestHarness(maps.Map, seats, turnLimit: 3, isLoaded: loaded);
        TestClient player = await harness.ConnectSeatedClientAsync(1);
        await player.WaitForViewAsync(_ => true);
        if (seats == "HHA")
        {
            TestClient second = await harness.ConnectSeatedClientAsync(2);
            await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        }

        await player.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await player.WaitForViewAsync(update => update.View.TurnNumber == 2);
        Assert.Empty(player.Received.OfType<PauseUpdate>());
    }

    /// <summary>A solo player who is knocked out and watches does not pause the match by leaving.</summary>
    [Fact]
    public async Task ASoloKnockedOutWatcherLeavingPausesNothing()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 3, prepare: state => KnockOut(state, 1));
        TestClient watcher = await harness.ConnectSeatedClientAsync(1);
        await watcher.WaitForViewAsync(_ => true);

        await watcher.DisposeAsync();

        MatchState final = await harness.Running.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);
        Assert.True(final.TurnNumber > 3);
    }

    /// <summary>A match of AI sides only never pauses.</summary>
    [Fact]
    public async Task AnAiOnlyMatchNeverPauses()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3);

        MatchState final = await harness.Running.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);

        Assert.True(final.TurnNumber > 3);
    }

    /// <summary>Orders that a player committed before a drop count, when the host answers standing orders.</summary>
    [Fact]
    public async Task OrdersCommittedBeforeADropCountAfterTheAnswer()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 1, hostSeat: 1, prepare: Options(PlayerDrops.AskHost));
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        AgentWars.Core.Movement.UnitMove move = TestPlans.FirstMove((await other.WaitForViewAsync(_ => true)).View, maps.Map);
        await other.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [move] }));
        await host.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Ready);

        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused);
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandingOrders));
        MatchState final = await harness.Running;

        Assert.Equal(move.To, final.Units.Single(unit => unit.Id == move.Unit).Cell);
    }

    /// <summary>When the person in control drops, the next connected player with a seat takes over the question.</summary>
    [Fact]
    public async Task AQuestionIsTakenOverByTheNextPersonInControl()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, topology: topology, prepare: Options(PlayerDrops.AskHost), configure: options => options with { Dedicated = true });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        await second.WaitForViewAsync(_ => true);
        await third.WaitForViewAsync(_ => true);

        await first.DisposeAsync();
        PauseUpdate update = await ClockTestKit.ReceivedAsync<PauseUpdate>(second, paused => paused.Paused && paused.QuestionOpen && paused.CanAnswer);
        await second.SendAsync(new AnswerDropRequest(new SeatId(1), DropAnswer.StandingOrders));

        await ClockTestKit.ReceivedAsync<PauseUpdate>(second, paused => !paused.Paused);
        // The third client reads on its own task, so wait for the update instead of assuming that it has arrived.
        Assert.False((await ClockTestKit.ReceivedAsync<PauseUpdate>(third, paused => paused.Paused)).CanAnswer);
        Assert.Equal([new SeatId(1)], update.Seats);
    }

    /// <summary>A client without a seat cannot answer.</summary>
    [Fact]
    public async Task AnAnswerFromAClientWithoutASeatIsRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 3, hostSeat: 1, prepare: Options(PlayerDrops.AskHost));
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused);
        TestClient stranger = await harness.ConnectClientAsync();

        await stranger.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandingOrders));
        RequestRejected answer = await stranger.WaitForAsync<RequestRejected>(_ => true);
        await stranger.SendAsync(new WaitForPlayerRequest(new SeatId(2), false));
        RequestRejected wait = await stranger.WaitForAsync<RequestRejected>(rejected => !ReferenceEquals(rejected, answer));

        Assert.Equal((RejectionReason.NoSeat, RejectionReason.NoSeat), (answer.Reason, wait.Reason));
        Assert.True(harness.Match.State.TurnNumber == 1);
    }

    /// <summary>The pause on disconnect option, with and without AI seats, pauses only where it says.</summary>
    /// <param name="pause">The option.</param>
    /// <param name="seats">The seat code.</param>
    /// <param name="pauses">Whether a match with nobody in it pauses.</param>
    [Theory]
    [InlineData(PauseOnDisconnect.AnyMatch, "HH", true)]
    [InlineData(PauseOnDisconnect.AnyMatch, "HA", true)]
    [InlineData(PauseOnDisconnect.AllHumanOnly, "HH", true)]
    [InlineData(PauseOnDisconnect.AllHumanOnly, "HA", false)]
    public async Task BothPauseValuesActWithAndWithoutAiSeats(PauseOnDisconnect pause, string seats, bool pauses)
    {
        await using var harness = new SessionTestHarness(maps.Map, seats, turnLimit: 3, prepare: Options(PlayerDrops.StandingOrders, pause));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);
        TestClient? second = seats == "HH" ? await harness.ConnectSeatedClientAsync(2) : null;
        int before = harness.Store.States.Count;

        await first.DisposeAsync();
        if (second is not null)
        {
            await second.DisposeAsync();
        }

        if (pauses)
        {
            await harness.WaitUntilAsync(() => harness.Store.States.Count > before);
            await RoundTripAsync(await harness.ConnectSeatedClientAsync(1));
            Assert.Equal(1, harness.Match.State.TurnNumber);
        }
        else
        {
            MatchState final = await harness.Running.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);
            Assert.True(final.TurnNumber > 3);
        }
    }

    /// <summary>A seat that is handed to an AI commander during a pause is consulted only when the pause ends.</summary>
    [Fact]
    public async Task ASeatHandedToTheAiDuringAPauseIsConsultedWhenThePauseEnds()
    {
        var commander = new CountingCommander();
        await using var harness = new SessionTestHarness(maps.Map, "HHHA", turnLimit: 3, hostSeat: 1, isLoaded: true, commander: commander, prepare: Options(PlayerDrops.AskHost));
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 4);
        await harness.WaitUntilAsync(() => commander.Seats.Contains(new SeatId(4)));
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused);

        await host.SendAsync(new HandSeatToAiRequest(new SeatId(3)));
        await host.WaitForViewAsync(update => update.Seats.Single(status => status.Seat.Number == 3).Kind == SeatKind.Ai);
        await RoundTripAsync(host);
        bool consultedWhilePaused = commander.Seats.Contains(new SeatId(3));
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandingOrders));

        await harness.WaitUntilAsync(() => commander.Seats.Contains(new SeatId(3)));
        Assert.False(consultedWhilePaused);
    }

    /// <summary>Knocks a seat out.</summary>
    /// <param name="state">The opening state.</param>
    /// <param name="seatNumber">The seat.</param>
    private static MatchState KnockOut(MatchState state, int seatNumber) =>
        KnockoutConsequences.Apply(state.WithSeat(new SeatId(seatNumber), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(seatNumber));
}
