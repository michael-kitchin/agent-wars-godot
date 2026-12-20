using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Recording;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Geometry;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Covers the AI sides planning a turn while an offered battle is open.</summary>
/// <remarks>
/// <para>Purpose: In the reference the sides are asked about the turn first, and the battle waits for their plans. These tests check the gate, the order of the calls and the opening of planning.</para>
/// <para>When to use: Run with the Host tests.</para>
/// <para>Expected outcome: Every case passes, and none waits for a fixed time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
public sealed class TurnOpeningTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A reply that holds the line and gives no order.</summary>
    /// <remarks>
    /// <para>Purpose: A reply that both the turn's consultation and the beat's accept.</para>
    /// <para>When to use: As the answer of a fake model.</para>
    /// <para>Expected outcome: A reply with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    /// <summary>Makes the setup of a two-turn match that opens with a battle between seats 1 and 2.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test the same opening: two model-led seats and one battle on the first hex.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: A setup with messages off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ModelSessionSetup Setup() => new()
    {
        Messages = false,
        TurnLimit = 2,
        WaitsForObserver = false,
        Prepare = opening =>
        {
            MatchState contested = BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
            return BattleSession.Start(maps.Map, contested, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
        },
    };

    /// <summary>Tells whether a request asks for the orders of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the calls of the battle from the calls of the turn.</para>
    /// <para>When to use: In the fake model.</para>
    /// <para>Expected outcome: True for a battle prompt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private static bool IsBattleCall(AgentWars.Core.ModelCalls.ChatRequest request) =>
        request.Messages.Any(message => message["content"]?.GetValue<string>().Contains("tactical beat:", StringComparison.Ordinal) == true);

    /// <summary>The battle waits at its first beat until both seats have answered for the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the gate: no beat is asked or played while a seat is asked about the turn, and the turn is asked about once for each seat.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: While the answers are held, the gate is closed, the battle is open at its first beat and no battle call was made. After the release the battle ends and planning opens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheBattleWaitsForThePlansOfTheTurn()
    {
        var calls = new OpeningCalls();
        calls.Hold(1);
        calls.Hold(2);
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AA", calls, OpeningScene.Setup(maps, calls));
        await OpeningScene.UntilAsync(harness, calls, "both sides to be asked", () => calls.AskedForTurn(1, 1) == 1 && calls.AskedForTurn(2, 1) == 1);

        Assert.True(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(calls.InitialBeat, harness.Match.State.Battle?.Beat);
        Assert.DoesNotContain(calls.Log, entry => entry.Contains("battle", StringComparison.Ordinal));
        Assert.Equal(0, harness.Session.Opening.PlanningOpenings);

        calls.Release(1);
        calls.Release(2);
        await OpeningScene.UntilAsync(harness, calls, "the battle to end", () => harness.Match.State.Battle is null);
        await OpeningScene.UntilAsync(harness, calls, "planning to open", () => harness.Session.Opening.PlanningOpenings >= 1);

        // With no human the next turn can open at once and ask both sides again, so the calls are counted for the first turn only.
        Assert.All([1, 2], seat => Assert.True(calls.Started("battle-orders", seat) >= 1));
        Assert.All([1, 2], seat => Assert.Equal(1, calls.AskedForTurn(seat, 1)));
        Assert.False(harness.Session.Opening.WaitsForTurnPlans);
    }

    /// <summary>The opening talk and orders come before the battle's talk and orders, and no seat has two calls open.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the order behind the gate: opening talk, opening orders, battle talk, battle orders, for two led parties and a led seat outside the battle.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: Three talks and three orders for the turn, then two talks and two orders of the battle, and no overlap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheCallsOfTheTurnComeBeforeTheCallsOfTheBattle()
    {
        var calls = new OpeningCalls();
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AAA", calls, OpeningScene.Setup(maps, calls, template: new ModelSessionSetup { Messages = true }));

        await harness.WaitUntilAsync(() => calls.Log.Count(entry => entry.StartsWith("+battle-orders", StringComparison.Ordinal)) >= 2);
        string[] started = [.. calls.Log.Where(entry => entry[0] == '+').Select(entry => entry[1..entry.IndexOf(' ', StringComparison.Ordinal)])];

        Assert.Equal(["turn-talk", "turn-talk", "turn-talk", "turn-orders", "turn-orders", "turn-orders", "battle-talk", "battle-talk", "battle-orders", "battle-orders"], started.Take(10));
        Assert.False(calls.Overlapped);
    }

    /// <summary>Every opening call sees the board before the first beat.</summary>
    /// <remarks>
    /// <para>Purpose: The sides plan the turn with the battle open and unplayed, as in the reference.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: Each call for the turn started at the first beat of the opening battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheOpeningCallsSeeTheBoardBeforeTheFirstBeat()
    {
        var calls = new OpeningCalls();
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AAA", calls, OpeningScene.Setup(maps, calls));

        await harness.WaitUntilAsync(() => harness.Session.Opening.PlanningOpenings >= 1);

        Assert.Equal(3, calls.TurnCalls.Count(call => call.Turn == 1));
        Assert.All(calls.TurnCalls.Where(call => call.Turn == 1), call => Assert.Equal(calls.InitialBeat, call.Beat));
    }

    /// <summary>A seat outside the battle holds the battle back until it has answered.</summary>
    /// <remarks>
    /// <para>Purpose: The gate waits for every seat that was asked, party or not.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: While seat 3 is held the gate is closed and the beat is the first. Every call of the battle ends after seat 3's turn call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatOutsideTheBattleHoldsTheBattleBack()
    {
        var calls = new OpeningCalls();
        calls.Hold(3);
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AAA", calls, OpeningScene.Setup(maps, calls));
        await harness.WaitUntilAsync(() => calls.Log.Contains("-turn-orders 1") && calls.Log.Contains("-turn-orders 2") && calls.Log.Contains("+turn-orders 3"));

        Assert.True(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(calls.InitialBeat, harness.Match.State.Battle?.Beat);

        calls.Release(3);
        await harness.WaitUntilAsync(() => harness.Session.Opening.PlanningOpenings >= 1);
        List<string> log = calls.Log;

        Assert.False(harness.Session.Opening.WaitsForTurnPlans);
        int answered = log.IndexOf("-turn-orders 3");
        Assert.All(log.Select((entry, index) => (entry, index)).Where(pair => pair.entry.Contains("battle", StringComparison.Ordinal)), pair => Assert.True(pair.index > answered, pair.entry));
    }

    /// <summary>A human's early beat resolves only after the last opening answer.</summary>
    /// <remarks>
    /// <para>Purpose: A human party may look, edit and press Ready meanwhile, but the beat waits for the gate.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The beat stays the first while seat 3 is held with the human's Ready in. After the release it advances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHumansEarlyBeatWaitsForTheLastOpeningAnswer()
    {
        var calls = new OpeningCalls();
        calls.Hold(3);
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "HAA", calls, OpeningScene.Setup(maps, calls, template: new ModelSessionSetup { LedSeats = new HashSet<int> { 2, 3 } }));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await client.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await harness.WaitUntilAsync(() => harness.Match.Battles.HasPlan(new SeatId(1)) && calls.Log.Contains("-turn-orders 2"));

        Assert.True(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(1, harness.Match.State.Battle?.Beat);

        calls.Release(3);
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null || harness.Match.State.Battle.Beat > 1);
        Assert.True(calls.Log.IndexOf("-turn-orders 3") >= 0);
    }

    /// <summary>The plans survive two battles, no seat is asked twice, and the next turn plays them.</summary>
    /// <remarks>
    /// <para>Purpose: The AI sides plan once for the turn, however many battles open it, and planning opens once after the last.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: One call for the turn for each seat, one planning opening, and the scripted seat's orders committed for the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ThePlansSurviveTwoBattlesAndNoSeatIsAskedTwice()
    {
        var calls = new OpeningCalls();
        calls.Hold(1);
        calls.Hold(2);
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AAA", calls, OpeningScene.Setup(maps, calls, second: true, template: new ModelSessionSetup { LedSeats = new HashSet<int> { 1, 2 } }));
        await harness.WaitUntilAsync(() => calls.AskedForTurn(1, 1) == 1 && calls.AskedForTurn(2, 1) == 1);
        calls.Release(1);
        calls.Release(2);
        await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.TurnNumber == 2) && calls.AskedForTurn(1, 2) >= 1 && harness.Session.Opening.PlanningOpenings >= 2);

        // One opening after the last battle of turn 1, and one at once for turn 2, which has no battle.
        Assert.Equal(2, harness.Session.Opening.PlanningOpenings);
        Assert.All([1, 2], seat => Assert.Equal(1, calls.AskedForTurn(seat, 1)));
        IEnumerable<MatchRecord> committed = harness.Store.Steps.SelectMany(step => step.Records).Where(record => record.Type == RecordTypes.OrdersCommitted && record.Step.Turn == 1);
        Assert.Contains(committed, record => record.Seat == new SeatId(3) && record.Payload is OrderSet { Moves.Length: > 0 });
        Assert.False(calls.Overlapped);
    }

    /// <summary>Opening calls that fail do not stop the battle.</summary>
    /// <remarks>
    /// <para>Purpose: A failed consultation gives the seat standing orders, and the gate opens.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The battle reaches its end although every call for the turn failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task OpeningCallsThatFailLetTheBattleGoOn()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(IsBattleCall(request) ? FakeModelCalls.Text(Orders) : ChatResult.Failure("down", 500)));
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls, Setup());

        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        await harness.WaitUntilAsync(() => harness.Session.Opening.PlanningOpenings >= 1);

        Assert.False(harness.Session.Opening.WaitsForTurnPlans);
    }

    /// <summary>A player who leaves the battle while the sides plan loses nothing of their plans.</summary>
    /// <remarks>
    /// <para>Purpose: The battle ends, the gate opens, and the answers that come later still count.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: Each AI seat is asked once for the turn, and the turn resolves after the player's Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlayerWhoLeavesWhileTheSidesPlanLeavesTheirPlansCounting()
    {
        var calls = new OpeningCalls();
        calls.Hold(2);
        calls.Hold(3);
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "HAA", calls, OpeningScene.Setup(maps, calls, template: new ModelSessionSetup { LedSeats = new HashSet<int> { 2, 3 } }));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await harness.WaitUntilAsync(() => calls.AskedForTurn(2, 1) == 1 && calls.AskedForTurn(3, 1) == 1);

        // Nobody plays the beat, so the exit ends the battle at once, and the gate opens while both answers are still out.
        await client.SendAsync(new ExitBattleRequest());
        await OpeningScene.UntilAsync(harness, calls, "the battle to end", () => harness.Match.State.Battle is null && harness.Session.Opening.PlanningOpenings >= 1);
        Assert.False(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(1, calls.AskedForTurn(2, 1));
        Assert.Equal(1, calls.AskedForTurn(3, 1));
        calls.Release(2);
        calls.Release(3);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await OpeningScene.UntilAsync(harness, calls, "turn 2", () => harness.Match.State.TurnNumber == 2 || harness.Match.Battles.OffersOpen);

        Assert.Equal(1, calls.AskedForTurn(2, 1));
        Assert.Equal(1, calls.AskedForTurn(3, 1));
        Assert.False(calls.Overlapped);
    }

    /// <summary>A battle that a human starts after an offered one makes the sides plan again, once.</summary>
    /// <remarks>
    /// <para>Purpose: The offered battle used the gate, and the human's battle keeps the order that the user approved: the plans are withdrawn and asked after the battle.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: Each AI seat has two calls for the turn, and planning opened twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABattleFromPlanningAfterAnOfferedBattlePlansAgainOnce()
    {
        var calls = new OpeningCalls();
        HexCell other = BattleScenes.OtherHex(maps.Map);
        ModelSessionSetup chosen = OpeningScene.Setup(maps, calls, template: new ModelSessionSetup { LedSeats = new HashSet<int> { 2, 4 } });
        ModelSessionSetup setup = chosen with { Prepare = opening => BattleScenes.ContestedOn(chosen.Prepare!(opening), other, 3, 4) };
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "HAHA", calls, setup);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        await first.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await OpeningScene.LeaveBattleAsync(harness, calls, first);
        await OpeningScene.UntilAsync(harness, calls, "the first battle to end", () => harness.Match.State.Battle is null && harness.Session.Opening.PlanningOpenings >= 1 && calls.Log.Contains("-turn-orders 2") && calls.Log.Contains("-turn-orders 4"));
        Assert.Equal(1, calls.AskedForTurn(2, 1));
        Assert.Equal(1, calls.AskedForTurn(4, 1));

        // The human of the other hex fights its own battle, which has not been fought this turn.
        await third.SendAsync(new StartBattleRequest(other));
        await OpeningScene.UntilAsync(harness, calls, "the second battle", () => harness.Match.State.Battle?.Hex == other, () => string.Join(",", third.Received.TakeLast(8).Select(m => m.GetType().Name + (m is RequestRejected r ? r.Detail : ""))));
        await third.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await OpeningScene.LeaveBattleAsync(harness, calls, third);
        await OpeningScene.UntilAsync(harness, calls, "the plans again", () => harness.Match.State.Battle is null && harness.Session.Opening.PlanningOpenings >= 2 && calls.AskedForTurn(2, 1) >= 2 && calls.AskedForTurn(4, 1) >= 2);

        Assert.Equal(2, calls.AskedForTurn(2, 1));
        Assert.Equal(2, calls.AskedForTurn(4, 1));
        Assert.Equal(2, harness.Session.Opening.PlanningOpenings);
        Assert.False(calls.Overlapped);
    }

    /// <summary>An observer that is ready early waits for the plans, and then the battle goes on.</summary>
    /// <remarks>
    /// <para>Purpose: A battle between AI sides that an observer watches waits for the observer's Ready as well as for the gate.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: With seat 2 held, the beat stays the first although the observer is ready. After the release the battle goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserversEarlyReadyWaitsForThePlans()
    {
        var calls = new OpeningCalls();
        calls.Hold(2);
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "AA", calls, OpeningScene.Setup(maps, calls) with { WaitsForObserver = true });
        TestClient observer = await harness.ConnectLocalClientAsync();
        await observer.SendAsync(new ObserveRequest(null));
        await observer.WaitForAsync<BattleUpdate>(update => update.View is not null).WaitAsync(TimeSpan.FromMinutes(5), TestContext.Current.CancellationToken);
        await OpeningScene.UntilAsync(harness, calls, "seat 2 to be asked", () => calls.AskedForTurn(2, 1) == 1);
        await observer.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await OpeningScene.UntilAsync(harness, calls, "the observer to be ready", () => harness.Match.Battles.ObserverReady);

        Assert.True(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(calls.InitialBeat, harness.Match.State.Battle?.Beat);
        calls.Release(2);
        await OpeningScene.UntilAsync(harness, calls, "the beat", () => harness.Match.State.Battle is null || harness.Match.State.Battle.Beat > 1);
    }
}
