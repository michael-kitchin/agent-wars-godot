using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the observer role of the host session.</summary>
/// <remarks>
/// <para>Purpose: Proves who may observe, what an observer sees, and that a match that waits for an observer resolves one turn for each ask.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class HostSessionObserverTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A client may not observe while a human seat is playing, vacant or not.</summary>
    /// <remarks>
    /// <para>Purpose: Observers must not see through the fog of a match that humans still play.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A refusal with the observe reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ObservingIsRefusedWhileAHumanPlays()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA");
        TestClient client = await harness.ConnectClientAsync();

        await client.SendAsync(new ObserveRequest(null));
        RequestRejected refused = await client.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.ObserveRefused, refused.Reason);
    }

    /// <summary>A match that waits stays on turn one until asked, and resolves one turn for each ask.</summary>
    /// <remarks>
    /// <para>Purpose: The client's own matches run only as fast as the observer asks.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No turn resolves without an ask, each ask brings a playback and the next view, and the last ask ends the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AMatchThatWaitsResolvesOneTurnForEachAsk()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3, waitsForObserver: true);
        TestClient client = await harness.ConnectClientAsync();
        await client.SendAsync(new ObserveRequest(null));
        ObserverViewUpdate first = await client.WaitForAsync<ObserverViewUpdate>(_ => true);
        Assert.Equal(1, first.View.TurnNumber);
        Assert.Null(first.ViewAs);
        Assert.False(await ArrivesAsync(client, update => update.View.TurnNumber > 1));

        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        TurnPlayed played = await client.WaitForAsync<TurnPlayed>(_ => true);
        ObserverViewUpdate second = await client.WaitForAsync<ObserverViewUpdate>(update => update.View.TurnNumber == 2);

        Assert.Equal(1, played.Playback.TurnNumber);
        Assert.Equal(2, second.View.TurnNumber);
        Assert.False(await ArrivesAsync(client, update => update.View.TurnNumber > 2));
        await client.SendAsync(new ReadyRequest(2, OrderSet.Empty));
        await client.WaitForAsync<ObserverViewUpdate>(update => update.View.TurnNumber == 3);
        await client.SendAsync(new ReadyRequest(3, OrderSet.Empty));
        MatchEnded ended = await client.WaitForAsync<MatchEnded>(_ => true);
        Assert.True(ended.IsObserver);
        Assert.Null(ended.ViewAs);
    }

    /// <summary>Without the option and without an observer, an all-AI match finishes by itself.</summary>
    /// <remarks>
    /// <para>Purpose: The console runner's matches run as they did before observers.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The match ends with the turn after the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAllAiMatchWithoutTheOptionFinishesByItself()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 2);

        MatchState final = await harness.Running;

        Assert.Equal(3, final.TurnNumber);
    }

    /// <summary>The view of one seat equals that seat's own view, and the view of every side holds every unit.</summary>
    /// <remarks>
    /// <para>Purpose: The observer's views must be the ones the projections build.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Equal text for a seat, and all units for every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverGetsOneSeatsViewOrEverySide()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true);
        MatchState opening = new HostedMatch(maps.Map, harness.Seats, 1, new SeededRandomSources()).State;
        TestClient client = await harness.ConnectClientAsync();

        await client.SendAsync(new ObserveRequest(new SeatId(2)));
        ObserverViewUpdate seat = await client.WaitForAsync<ObserverViewUpdate>(_ => true);
        await client.SendAsync(new ObserveRequest(null));
        ObserverViewUpdate all = await client.WaitForAsync<ObserverViewUpdate>(update => update.ViewAs is null);

        Assert.Equal(JsonSerializer.Serialize(MatchViewProjection.For(maps.Map, opening, new SeatId(2)), ViewJson.Options), JsonSerializer.Serialize(seat.View, ViewJson.Options));
        Assert.Equal(opening.Units.Length, all.View.OtherUnits.Length);
    }

    /// <summary>A knocked-out lone human observes and then gets observer views and no seat views.</summary>
    /// <remarks>
    /// <para>Purpose: The client of a knocked-out player can keep watching.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: An observer view for the next turn, and no seat view after the request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AKnockedOutHumanObservesInsteadOfGettingSeatViews()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 3, waitsForObserver: true, prepare: state => KnockOutSeat(state, 1));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await client.SendAsync(new ObserveRequest(null));
        await client.WaitForAsync<ObserverViewUpdate>(_ => true);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await client.WaitForAsync<ObserverViewUpdate>(update => update.View.TurnNumber == 2);

        Assert.DoesNotContain(client.Received.OfType<SeatViewUpdate>(), update => update.View.TurnNumber > 1);
    }

    /// <summary>A player who is out and observes cannot write or take back a message.</summary>
    /// <remarks>
    /// <para>Purpose: An observer gets observer views only. An accepted request would be answered with the view of the seat.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Both requests are refused as from an observer, and no seat view follows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AKnockedOutHumanWhoObservesWritesNoMessages()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 3, waitsForObserver: true, prepare: state => KnockOutSeat(state, 1));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);
        await client.SendAsync(new ObserveRequest(null));
        await client.WaitForAsync<ObserverViewUpdate>(_ => true);
        int views = client.Received.OfType<SeatViewUpdate>().Count();

        await client.SendAsync(new CancelMessageRequest(1, new SeatId(2)));
        RequestRejected cancel = await client.WaitForAsync<RequestRejected>(_ => true);
        await client.SendAsync(new StageMessageRequest(1, new SeatId(2), "Hello."));
        RequestRejected stage = await client.WaitForAsync<RequestRejected>(rejected => !ReferenceEquals(rejected, cancel));

        Assert.Equal((RejectionReason.ObserveRefused, RejectionReason.ObserveRefused), (cancel.Reason, stage.Reason));
        Assert.Equal(views, client.Received.OfType<SeatViewUpdate>().Count());
    }

    /// <summary>A knocked-out human is refused while another human plays.</summary>
    /// <remarks>
    /// <para>Purpose: Observing needs no human to be playing.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AKnockedOutHumanIsRefusedWhileAnotherHumanPlays()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", prepare: state => KnockOutSeat(state, 1));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await client.SendAsync(new ObserveRequest(null));

        Assert.Equal(RejectionReason.ObserveRefused, (await client.WaitForAsync<RequestRejected>(_ => true)).Reason);
    }

    /// <summary>A dropped observer does not set a waiting match running.</summary>
    /// <remarks>
    /// <para>Purpose: With nobody watching, a waiting match stays where it is.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A later observer finds turn one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ADroppedObserverDoesNotSetAWaitingMatchRunning()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3, waitsForObserver: true);
        TestClient gone = await harness.ConnectClientAsync();
        await gone.SendAsync(new ObserveRequest(null));
        await gone.WaitForAsync<ObserverViewUpdate>(_ => true);
        await gone.DisposeAsync();
        await Task.Delay(300, TestContext.Current.CancellationToken);
        TestClient later = await harness.ConnectClientAsync();

        await later.SendAsync(new ObserveRequest(null));
        ObserverViewUpdate view = await later.WaitForAsync<ObserverViewUpdate>(_ => true);

        Assert.Equal(1, view.View.TurnNumber);
    }

    /// <summary>An observer of a seat that is knocked out goes back to every side, and the end says so.</summary>
    /// <remarks>
    /// <para>Purpose: The playback and view after the knockout are those of every side.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A view of every side for turn two, and a final message of every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverOfAKnockedOutSeatGoesBackToEverySide()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 2, waitsForObserver: true, prepare: LoseHomeOfSeatThree);
        TestClient client = await harness.ConnectClientAsync();
        await client.SendAsync(new ObserveRequest(new SeatId(3)));
        await client.WaitForAsync<ObserverViewUpdate>(_ => true);

        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        ObserverViewUpdate next = await client.WaitForAsync<ObserverViewUpdate>(update => update.View.TurnNumber == 2);
        await client.SendAsync(new ReadyRequest(2, OrderSet.Empty));
        MatchEnded ended = await client.WaitForAsync<MatchEnded>(_ => true);

        Assert.Null(next.ViewAs);
        Assert.Equal((true, null), (ended.IsObserver, ended.ViewAs));
        Assert.Empty(next.View.Own.Units);
    }

    /// <summary>Tells whether a view that satisfies a condition arrives soon.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a waiting match does nothing without an ask.</para>
    /// <para>When to use: By the tests of a waiting match.</para>
    /// <para>Expected outcome: True when a matching view came within the wait.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="condition">The condition.</param>
    private static async Task<bool> ArrivesAsync(TestClient client, Func<ObserverViewUpdate, bool> condition)
    {
        await Task.Delay(400, TestContext.Current.CancellationToken);
        return client.Received.OfType<ObserverViewUpdate>().Any(condition);
    }

    /// <summary>Knocks out a seat in a state.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a seat that is out from the start.</para>
    /// <para>When to use: As the prepare step of a harness.</para>
    /// <para>Expected outcome: The seat has a knockout and no units or control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seatNumber">The seat.</param>
    private static MatchState KnockOutSeat(MatchState state, int seatNumber) =>
        KnockoutConsequences.Apply(state.WithSeat(new SeatId(seatNumber), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(seatNumber));

    /// <summary>Gives the first seat every home hex of the third and moves the third's units away.</summary>
    /// <remarks>
    /// <para>Purpose: The third seat is knocked out by the first turn.</para>
    /// <para>When to use: As the prepare step of a harness.</para>
    /// <para>Expected outcome: A state in which the third seat has no home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private MatchState LoseHomeOfSeatThree(MatchState state)
    {
        MatchSeat seat = state.Seats[2];
        HashSet<HexCell> home = [.. state.Control.Where(pair => pair.Value == Owner.Of(seat.Id)).Select(pair => pair.Key)];
        HexCell refuge = maps.Map.Hexes.Values.First(hex => hex.Terrain != TerrainKind.Water && !state.Control.ContainsKey(hex.Cell) && state.Units.All(unit => unit.Cell != hex.Cell)).Cell;
        return state with
        {
            Control = state.Control.SetItems(home.Select(cell => KeyValuePair.Create(cell, Owner.Of(state.Seats[0].Id)))),
            Units = [.. state.Units.Select(unit => unit.Owner == Owner.Of(seat.Id) ? unit with { Cell = refuge } : unit)],
        };
    }
}
