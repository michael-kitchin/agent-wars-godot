using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Replay;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>What a signed-in client without a seat gets, how long it stays, and when a new player is refused for lack of a seat.</summary>
/// <remarks>
/// <para>Purpose: Proves that a client without a seat learns only who plays, that it is let go after two minutes while a seated client is not, and that a stranger who signs in when every seat is taken is refused while a returning player is not.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes, on a manual clock where time matters.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class HostSessionSeatlessTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A client without a seat is told the list of players and nothing else about the match.</summary>
    [Fact]
    public async Task AClientWithoutASeatGetsOnlyThePlayerList()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3);
        PlayerLink holder = await PlayerLink.ConnectAsync(harness, "Halyard");
        await holder.ClaimAsync(1);
        PlayerLink stranger = await PlayerLink.ConnectAsync(harness, "Stranger");

        await stranger.Client.WaitForAsync<PlayersUpdate>(update => update.Rows.Length == 2);
        await stranger.Client.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await stranger.Client.WaitForAsync<RequestRejected>(_ => true);

        Assert.All(stranger.Client.Received, message => Assert.True(message is PlayersUpdate or RequestRejected, $"Unexpected {message.GetType().Name}"));
    }

    /// <summary>A client that holds no seat is let go after two minutes, and one that holds a seat is not.</summary>
    [Fact]
    public async Task ASeatlessClientIsLetGoAfterTwoMinutes()
    {
        var clock = new ManualTimeProvider();
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, time: clock);
        PlayerLink holder = await PlayerLink.ConnectAsync(harness, "Halyard");
        await holder.ClaimAsync(1);
        PlayerLink stranger = await PlayerLink.ConnectAsync(harness, "Stranger");
        await stranger.Client.WaitForAsync<PlayersUpdate>(_ => true);

        await ClockTestKit.AdvanceUntilAsync(clock, () => stranger.Client.Received.OfType<Goodbye>().Any(), stepSeconds: 60);

        Assert.Equal(GoodbyeReason.NoSeat, stranger.Client.Received.OfType<Goodbye>().First().Reason);
        Assert.DoesNotContain(holder.Client.Received.OfType<Goodbye>(), goodbye => goodbye.Reason == GoodbyeReason.NoSeat);
    }

    /// <summary>A stranger who signs in when every seat is held or kept is refused, and a player who returns is not.</summary>
    [Fact]
    public async Task AStrangerIsRefusedWhenEverySeatIsTaken()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, topology: topology);
        topology.Gate.SeatOpen = () => harness.Session.AnySeatOpen;
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForAsync<SeatToken>(_ => true);
        string firstId = topology.Register.HolderOf(new SeatId(1))!;
        await harness.WaitUntilAsync(() => !harness.Session.AnySeatOpen);

        SignInRefusedException refused = await Assert.ThrowsAsync<SignInRefusedException>(() => harness.ConnectClientAsync());
        await first.DisposeAsync();
        await harness.WaitUntilAsync(() => !topology.Register.Players().Single(player => player.Id == firstId).Connected);
        topology.Attempt = new SignInAttempt("Player", null, [], new RejoinToken(topology.Secrets.RunId, firstId, topology.Register.TokenOf(firstId)!));
        TestClient back = await harness.ConnectClientAsync();

        Assert.Equal("Every seat of this match is taken.", refused.Message);
        await back.WaitForViewAsync(update => update.View.Seat == new SeatId(1));
    }

    /// <summary>Makes a match of three humans in which seat 1 is out and the option says what it sees.</summary>
    /// <param name="see">What the knocked-out player sees.</param>
    /// <param name="topology">The gate and register, or null for the default.</param>
    /// <param name="store">The match file, or null for the default store.</param>
    private SessionTestHarness Knocked(KnockedOutSee see, GateTopology? topology = null, IMatchStore? store = null) => new(maps.Map, "HHHA", turnLimit: 3, topology: topology, store: store, prepare: state =>
    {
        state = state with { Settings = state.Settings with { Humans = state.Settings.Humans with { KnockedOutSee = see } } };
        var seat = new SeatId(1);
        state = AgentWars.Core.Outcomes.KnockoutConsequences.Apply(state.WithSeat(seat, own => own with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) }), seat);
        return state with { Diplomacy = AgentWars.Core.Diplomacy.MessageRules.AddSent(state.Diplomacy, new SeatId(2), new SeatId(3), "private-marker", 1).Diplomacy };
    });

    /// <summary>Under Every side a knocked-out player watches while others play, reads no one's direct messages, and holds up no turn.</summary>
    [Fact]
    public async Task AKnockedOutPlayerWatchesEverySideWithoutHoldingUpTheTurn()
    {
        await using SessionTestHarness harness = Knocked(KnockedOutSee.EverySide);
        TestClient watcher = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient third = await harness.ConnectSeatedClientAsync(3);

        await watcher.SendAsync(new ObserveRequest(null));
        await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);
        await second.SendAsync(new ReadyRequest(1, AgentWars.Core.Orders.OrderSet.Empty));
        await third.SendAsync(new ReadyRequest(1, AgentWars.Core.Orders.OrderSet.Empty));
        await second.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await watcher.WaitForAsync<ObserverViewUpdate>(update => update.View.TurnNumber == 2);

        Assert.Contains(watcher.Received, message => message is MessagesUpdate);
        Assert.DoesNotContain(watcher.Received.OfType<MessagesUpdate>().SelectMany(update => update.Messages), line => line.Text.Contains("private-marker", StringComparison.Ordinal));
    }

    /// <summary>A knocked-out player who watches while others play reads no service record, on the whole map or as one side.</summary>
    [Fact]
    public async Task AKnockedOutWatcherReadsNoServiceRecordWhileOthersPlay()
    {
        await using SessionTestHarness harness = Knocked(KnockedOutSee.EverySide);
        TestClient watcher = await harness.ConnectSeatedClientAsync(1);
        await harness.ConnectSeatedClientAsync(2);
        await harness.ConnectSeatedClientAsync(3);

        await watcher.SendAsync(new ObserveRequest(null));
        ObserverViewUpdate whole = await watcher.WaitForAsync<ObserverViewUpdate>(update => update.ViewAs is null);
        await watcher.SendAsync(new ObserveRequest(new SeatId(2)));
        ObserverViewUpdate side = await watcher.WaitForAsync<ObserverViewUpdate>(update => update.ViewAs == new SeatId(2));

        Assert.NotEmpty(whole.Births);
        Assert.NotEmpty(side.View.Own.Units);
        Assert.All(whole.Births.Concat(side.Births), birth => Assert.Null(birth.Service));
        Assert.All(side.View.Own.Units, unit => Assert.Null(unit.Service));
    }

    /// <summary>A knocked-out player who watches while others play reads no service record in playback either.</summary>
    [Fact]
    public async Task AKnockedOutWatcherReadsNoServiceRecordInPlaybackWhileOthersPlay()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using SessionTestHarness harness = Knocked(KnockedOutSee.EverySide, store: database);
        TestClient watcher = await harness.ConnectSeatedClientAsync(1);
        await harness.ConnectSeatedClientAsync(2);
        await harness.ConnectSeatedClientAsync(3);
        await watcher.SendAsync(new ObserveRequest(null));
        await watcher.WaitForAsync<ObserverViewUpdate>(update => update.ViewAs is null);
        await ReplayRequestTests.TimelineWithAsync(watcher, 1, 1);

        await watcher.SendAsync(new ReplayStepRequest(70, new AgentWars.Core.Timelines.TimelineStep(1, null, 0)));
        ReplayStepUpdate step = await watcher.WaitForAsync<ReplayStepUpdate>(update => update.Request == 70);
        ReplayStep stored = await database.ReadRecordsAsync(reader => ReplaySteps.Build(reader, maps.Map, new AgentWars.Core.Timelines.TimelineStep(1, null, 0), ReplayViewer.EverySide, new BattleSightIndex(maps.Map)), TestContext.Current.CancellationToken);

        Assert.True(step.IsAllSides);
        Assert.Contains(stored.Births, birth => birth.Service is not null);
        Assert.NotEmpty(step.Births);
        Assert.All(step.Births, birth => Assert.Null(birth.Service));
    }

    /// <summary>Under Own view the same request is refused and the player keeps its own seat's view.</summary>
    [Fact]
    public async Task AKnockedOutPlayerUnderOwnViewCannotObserveWhileOthersPlay()
    {
        await using SessionTestHarness harness = Knocked(KnockedOutSee.OwnView);
        TestClient knocked = await harness.ConnectSeatedClientAsync(1);
        await harness.ConnectSeatedClientAsync(2);
        await harness.ConnectSeatedClientAsync(3);

        await knocked.SendAsync(new ObserveRequest(null));
        RequestRejected refused = await knocked.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.ObserveRefused, refused.Reason);
        Assert.Empty(knocked.Received.OfType<ObserverViewUpdate>());
    }

    /// <summary>A newcomer may take the knocked-out seat of a match that others play, and a knocked-out player who comes back with the token gets the seat again.</summary>
    [Theory]
    [InlineData(KnockedOutSee.OwnView)]
    [InlineData(KnockedOutSee.EverySide)]
    public async Task AKnockedOutSeatIsOpenToANewcomerAndKeptForItsPlayer(KnockedOutSee see)
    {
        var topology = new GateTopology();
        await using SessionTestHarness harness = Knocked(see, topology);
        topology.Gate.SeatOpen = () => harness.Session.AnySeatOpen;
        await harness.ConnectSeatedClientAsync(2);
        await harness.ConnectSeatedClientAsync(3);
        await harness.WaitUntilAsync(() => harness.Session.AnySeatOpen);

        TestClient friend = await harness.ConnectClientAsync();
        await friend.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await friend.WaitForViewAsync(update => update.View.Seat == new SeatId(1));
        string friendId = topology.Register.HolderOf(new SeatId(1))!;
        await harness.WaitUntilAsync(() => !harness.Session.AnySeatOpen);
        await friend.DisposeAsync();
        await harness.WaitUntilAsync(() => !topology.Register.Players().Single(player => player.Id == friendId).Connected);
        topology.Attempt = new SignInAttempt("Player", null, [], new RejoinToken(topology.Secrets.RunId, friendId, topology.Register.TokenOf(friendId)!));
        TestClient back = await harness.ConnectClientAsync();

        await back.WaitForViewAsync(update => update.View.Seat == new SeatId(1));
        Assert.False(harness.Session.AnySeatOpen);
    }

    /// <summary>A seat that is opened keeps no unsent message of its player.</summary>
    /// <remarks>
    /// <para>Purpose: The next player of the seat must neither read nor send what the last one wrote.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The new holder sees no draft.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task TheDraftsOfAPlayerWhoIsRemovedAreDeleted()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, hostSeat: 1);
        TestClient host = await harness.ConnectLocalClientAsync();
        await host.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        PlayerLink guest = await PlayerLink.ConnectAsync(harness, "Guest");
        await guest.ClaimAsync(2);
        await guest.Client.SendAsync(new StageMessageRequest(1, new SeatId(1), "a private thought"));
        await harness.WaitUntilAsync(() => !harness.Match.State.Diplomacy.Drafts.IsEmpty);

        await host.SendAsync(new RemovePlayerRequest(new SeatId(2)));
        await harness.WaitUntilAsync(() => harness.Session.Players.HolderOf(new SeatId(2)) is null);
        PlayerLink next = await PlayerLink.ConnectAsync(harness, "Next");
        SeatViewUpdate view = await next.ClaimAsync(2);

        Assert.Empty(harness.Match.State.Diplomacy.Drafts);
        Assert.Empty(view.View.Diplomacy.Drafts);
    }
}
