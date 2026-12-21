using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Covers a seat that becomes an AI seat, or is asked again, while a battle opens the turn.</summary>
/// <remarks>
/// <para>Purpose: One test for each moment of the battle, each ending with the turn played on, no seat asked twice and no hang. The gate follows the pending set through a stop and a start.</para>
/// <para>When to use: Run with the Host tests.</para>
/// <para>Expected outcome: Every case passes, and none waits for a fixed time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
public sealed class TurnOpeningHandoverTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Starts a loaded match whose battle opened the turn, with the host at seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: A handover needs a loaded match and a host seat. The empty plan list of the file makes the sides plan beside the battle.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A running harness and the host's client, seated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="counter">The built-in commander, which counts the seats it was asked for.</param>
    /// <param name="seatCode">The seats, as H and A letters.</param>
    /// <param name="calls">The call log.</param>
    /// <param name="led">The seats a model leads, a human seat among them to have a model after a handover.</param>
    /// <param name="fighters">The seats of the battle.</param>
    private async Task<(ModelSessionHarness Harness, TestClient Host)> StartAsync(CountingCommander counter, string seatCode, OpeningCalls calls, int[] led, int[] fighters)
    {
        ModelSessionSetup setup = OpeningScene.Setup(maps, calls, template: new ModelSessionSetup { HostSeat = 1, IsLoaded = true, LedSeats = led.ToHashSet(), Commander = counter }, fighters: fighters, restored: true);
        ModelSessionHarness harness = OpeningScene.Start(maps, seatCode, calls, setup);
        return (harness, await harness.ConnectSeatedClientAsync(1));
    }

    /// <summary>Hands a human seat to the AI and waits until the host has done it.</summary>
    /// <remarks>
    /// <para>Purpose: The handover of a test.</para>
    /// <para>When to use: After the host is seated.</para>
    /// <para>Expected outcome: The seat is an AI seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="calls">The call log.</param>
    /// <param name="host">The host's client.</param>
    /// <param name="seat">The seat's number.</param>
    private static async Task HandOverAsync(ModelSessionHarness harness, OpeningCalls calls, TestClient host, int seat)
    {
        await host.SendAsync(new HandSeatToAiRequest(new SeatId(seat)));
        await OpeningScene.UntilAsync(harness, calls, $"seat {seat} to be an AI seat", () => harness.Match.State.Seats[seat - 1].Kind == SeatKind.Ai);
    }

    /// <summary>Waits until the built-in commander has been asked for a seat's turn.</summary>
    /// <remarks>
    /// <para>Purpose: A handed-over seat is led by the built-in commander, and a status shows it as waiting whether or not it was asked, so the count of the commander tells.</para>
    /// <para>When to use: After a handover.</para>
    /// <para>Expected outcome: The commander has been asked for the seat.</para>
    /// <para>Exceptions: Timeout exception, with the calls, when it is not.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="calls">The call log.</param>
    /// <param name="counter">The built-in commander.</param>
    /// <param name="seat">The seat's number.</param>
    private static Task AskedAsync(ModelSessionHarness harness, OpeningCalls calls, CountingCommander counter, int seat) =>
        OpeningScene.UntilAsync(harness, calls, $"the built-in commander to be asked for seat {seat}", () => counter.Seats.Contains(new SeatId(seat)));

    /// <summary>Ends the battle as the host, presses Ready and waits for the turn to resolve.</summary>
    /// <remarks>
    /// <para>Purpose: Plays the turn to its end, so that a seat that nobody asked, or asked twice, shows.</para>
    /// <para>When to use: At the end of a test.</para>
    /// <para>Expected outcome: The turn resolved, or its battle offers are open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="calls">The call log.</param>
    /// <param name="host">The host's client.</param>
    private static async Task FinishAsync(ModelSessionHarness harness, OpeningCalls calls, TestClient host)
    {
        if (harness.Match.State.Battle is not null)
        {
            await OpeningScene.LeaveBattleAsync(harness, calls, host);
        }

        await OpeningScene.UntilAsync(harness, calls, "planning to open", () => harness.Session.Opening.PlanningOpenings >= 1);
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await OpeningScene.UntilAsync(harness, calls, "the turn to resolve", () => harness.Match.State.TurnNumber == 2 || harness.Match.Battles.OffersOpen);
        Assert.False(calls.Overlapped);
    }

    /// <summary>A seat that is not a party is asked at once, and the gate stays closed until it commits.</summary>
    /// <remarks>
    /// <para>Purpose: The first moment: the gate is closed and the seat is outside the battle.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: Seat 3 is asked once, at once. The gate stays closed after seat 2 answers and opens after seat 3 does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatOutsideTheBattleIsAskedAtOnceWhileTheGateIsClosed()
    {
        var calls = new OpeningCalls();
        var counter = new CountingCommander();
        calls.Hold(2);
        (ModelSessionHarness harness, TestClient host) = await StartAsync(counter, "HAH", calls, [2], [1, 2]);
        await using ModelSessionHarness running = harness;
        await OpeningScene.UntilAsync(harness, calls, "seat 2 to be asked", () => calls.AskedForTurn(2, 1) == 1);

        await HandOverAsync(harness, calls, host, 3);
        await AskedAsync(harness, calls, counter, 3);

        Assert.True(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(calls.InitialBeat, harness.Match.State.Battle?.Beat);
        calls.Release(2);
        await OpeningScene.UntilAsync(harness, calls, "the gate to open", () => !harness.Session.Opening.WaitsForTurnPlans);
        await FinishAsync(harness, calls, host);

        Assert.Equal(1, calls.AskedForTurn(2, 1));
    }

    /// <summary>A party handed over while the gate is closed gets its turn call first, and its beats are played by the scripted commander.</summary>
    /// <remarks>
    /// <para>Purpose: The second moment: the seat is a party, so its old beat plan and Ready are cleared and the battle starts no call for it.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The gate stays closed while seat 3 is held. After the release the battle ends with no battle call of seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APartyHandedOverWhileTheGateIsClosedPlansTheTurnThenPlaysItsBeatsScripted()
    {
        var calls = new OpeningCalls();
        var counter = new CountingCommander();
        calls.Hold(3);
        (ModelSessionHarness harness, TestClient host) = await StartAsync(counter, "HHA", calls, [3], [2, 3]);
        await using ModelSessionHarness running = harness;
        await OpeningScene.UntilAsync(harness, calls, "seat 3 to be asked", () => calls.AskedForTurn(3, 1) == 1);

        await HandOverAsync(harness, calls, host, 2);
        await AskedAsync(harness, calls, counter, 2);

        Assert.True(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(calls.InitialBeat, harness.Match.State.Battle?.Beat);
        calls.Release(3);
        await OpeningScene.UntilAsync(harness, calls, "the battle to play to its end", () => harness.Match.State.Battle is null);
        await FinishAsync(harness, calls, host);

        Assert.Equal(1, calls.AskedForTurn(3, 1));
        Assert.Equal(0, calls.Started("battle-orders", 2));
    }

    /// <summary>A seat handed over after the gate opened waits for planning, before or after a beat.</summary>
    /// <remarks>
    /// <para>Purpose: The third and fourth moments: the first beat is not held for the seat, a call for the turn never meets a call for a beat, and planning asks the seat once.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The gate is open, the seat is asked only after the battle has ended, and once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beatsPlayed">How many beats were played before the handover.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task ASeatHandedOverAfterTheGateOpenedIsAskedWhenPlanningOpens(int beatsPlayed)
    {
        var calls = new OpeningCalls();
        var counter = new CountingCommander();
        (ModelSessionHarness harness, TestClient host) = await StartAsync(counter, "HAH", calls, [2], [1, 2]);
        await using ModelSessionHarness running = harness;
        await OpeningScene.UntilAsync(harness, calls, "the gate to open", () => calls.Log.Contains("-turn-orders 2") && !harness.Session.Opening.WaitsForTurnPlans);
        if (beatsPlayed > 0)
        {
            await host.SendAsync(new BeatReadyRequest(1, AgentWars.Core.Battles.Beats.BeatOrders.None));
            await OpeningScene.UntilAsync(harness, calls, "the first beat", () => harness.Match.State.Battle?.Beat > 1);
        }

        await HandOverAsync(harness, calls, host, 3);

        Assert.False(harness.Session.Opening.WaitsForTurnPlans);
        Assert.DoesNotContain(new SeatId(3), counter.Seats);
        Assert.NotNull(harness.Match.State.Battle);
        await OpeningScene.LeaveBattleAsync(harness, calls, host);
        await AskedAsync(harness, calls, counter, 3);
        await FinishAsync(harness, calls, host);

        Assert.Equal(1, calls.AskedForTurn(2, 1));
    }

    /// <summary>A seat handed over once planning is open is asked at once.</summary>
    /// <remarks>
    /// <para>Purpose: The fifth moment: the existing rule after the last battle.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: Seat 3 commits right after the handover, with no battle open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatHandedOverAfterTheLastBattleIsAskedAtOnce()
    {
        var calls = new OpeningCalls();
        var counter = new CountingCommander();
        (ModelSessionHarness harness, TestClient host) = await StartAsync(counter, "HAH", calls, [2], [1, 2]);
        await using ModelSessionHarness running = harness;
        await host.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await OpeningScene.LeaveBattleAsync(harness, calls, host);
        await OpeningScene.UntilAsync(harness, calls, "planning to open", () => harness.Match.State.Battle is null && harness.Session.Opening.PlanningOpenings >= 1);

        await HandOverAsync(harness, calls, host, 3);
        await AskedAsync(harness, calls, counter, 3);
        await FinishAsync(harness, calls, host);
    }

    /// <summary>A seat that is knocked out before it answers opens the gate, and its late answer is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: The sixth moment: nothing may wait for a seat that is out of the match.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The gate opens once the late answer wakes the session, and the turn goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatKnockedOutBeforeItAnswersOpensTheGate()
    {
        var calls = new OpeningCalls();
        var counter = new CountingCommander();
        calls.Hold(3);
        (ModelSessionHarness harness, TestClient host) = await StartAsync(counter, "HAA", calls, [2, 3], [1, 2]);
        await using ModelSessionHarness running = harness;
        await OpeningScene.UntilAsync(harness, calls, "seat 3 to be asked and seat 2 to have its plan", () => calls.AskedForTurn(3, 1) == 1 && harness.Match.State.Seats[1].Memory.LastConsultationTurn == 1);

        // Seat 3 is the only one still asked, so the gate opens for the knockout and for nothing else.
        Assert.True(harness.Session.Opening.WaitsForTurnPlans);
        await OpeningScene.AdoptAsync(harness, host, state => state.WithSeat(new SeatId(3), seat => seat with { Knockout = new SeatKnockout(1, null, []) }));
        Assert.False(harness.Session.Opening.WaitsForTurnPlans);
        calls.Release(3);
        await FinishAsync(harness, calls, host);

        Assert.Equal(1, calls.AskedForTurn(3, 1));
    }

    /// <summary>The gate follows the pending set through a handover, a stop and a start.</summary>
    /// <remarks>
    /// <para>Purpose: Stop settles the open consultations with standing orders and opens the gate. Start asks the seats again only when planning opens, because the battle is open.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The gate state after each step, and every seat asked a second time only after the battle, with no battle open at that call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheGateFollowsThePendingSetThroughAStopAndAStart()
    {
        var calls = new OpeningCalls();
        var counter = new CountingCommander();
        calls.Hold(2);
        (ModelSessionHarness harness, TestClient host) = await StartAsync(counter, "HAH", calls, [2], [1, 2]);
        await using ModelSessionHarness running = harness;
        await HandOverAsync(harness, calls, host, 3);
        await OpeningScene.UntilAsync(harness, calls, "seat 2 to be asked", () => calls.AskedForTurn(2, 1) == 1);
        Assert.True(harness.Session.Opening.WaitsForTurnPlans);

        harness.Session.Commanders.Stop();
        await OpeningScene.UntilAsync(harness, calls, "the gate to open after the stop and the stopped call to end", () => !harness.Session.Opening.WaitsForTurnPlans && calls.Log.Contains("-turn-orders 2"));
        harness.Session.Commanders.Start();
        await OpeningScene.UntilAsync(harness, calls, "planning to be on", () => harness.Session.Commanders.PlanningOn);

        Assert.False(harness.Session.Opening.WaitsForTurnPlans);
        Assert.Equal(1, calls.AskedForTurn(2, 1));

        calls.Release(2);
        await FinishAsync(harness, calls, host);
        await OpeningScene.UntilAsync(harness, calls, "seat 2 to be asked again", () => calls.AskedForTurn(2, 1) == 2);

        Assert.Null(calls.TurnCalls.Last(call => call.Seat == 2 && call.Turn == 1).Beat);
    }

    /// <summary>A new model for a seat that has only standing orders asks it when planning opens.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that stopped planning and gets a new model while the battle is open is not asked at once, because a second call could meet a call for a beat.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: The second call of seat 2 for the turn starts with no battle open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ANewModelDuringTheBattleIsAskedWhenPlanningOpens()
    {
        var calls = new OpeningCalls();
        var counter = new CountingCommander();
        calls.Hold(2);
        (ModelSessionHarness harness, TestClient host) = await StartAsync(counter, "HAA", calls, [2], [1, 2]);
        await using ModelSessionHarness running = harness;
        await OpeningScene.UntilAsync(harness, calls, "seat 2 to be asked", () => calls.AskedForTurn(2, 1) == 1);
        harness.Session.Commanders.Stop();
        await OpeningScene.UntilAsync(harness, calls, "the gate to open and the stopped call to end", () => !harness.Session.Opening.WaitsForTurnPlans && calls.Log.Contains("-turn-orders 2"));

        harness.Session.Commanders.Change(new SeatId(2), new CommanderSetup(new ApiKey("test-key-other"), "test/other", null, ProviderSort.Throughput));
        harness.Session.Commanders.Start();
        calls.Release(2);
        await FinishAsync(harness, calls, host);
        await OpeningScene.UntilAsync(harness, calls, "seat 2 to be asked again", () => calls.AskedForTurn(2, 1) == 2);

        Assert.Null(calls.TurnCalls.Last(call => call.Seat == 2 && call.Turn == 1).Beat);
    }

    /// <summary>A stop and a start between two beats ask no seat for its turn again.</summary>
    /// <remarks>
    /// <para>Purpose: Every seat has its plan, so nothing is withdrawn or asked, and the beat's calls are not met by a call for the turn.</para>
    /// <para>When to use: Run with the Host tests.</para>
    /// <para>Expected outcome: One call for the turn for seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStopAndAStartBetweenBeatsAskNoSeatAgain()
    {
        var calls = new OpeningCalls();
        var counter = new CountingCommander();
        (ModelSessionHarness harness, TestClient host) = await StartAsync(counter, "HAA", calls, [2, 3], [1, 2]);
        await using ModelSessionHarness running = harness;
        await OpeningScene.UntilAsync(harness, calls, "the gate to open", () => calls.Log.Contains("-turn-orders 2") && calls.Log.Contains("-turn-orders 3") && !harness.Session.Opening.WaitsForTurnPlans);
        await host.SendAsync(new AgentWars.Host.Protocol.BeatReadyRequest(1, AgentWars.Core.Battles.Beats.BeatOrders.None));
        await OpeningScene.UntilAsync(harness, calls, "the first beat", () => harness.Match.State.Battle?.Beat > 1);

        harness.Session.Commanders.Stop();
        harness.Session.Commanders.Start();
        await OpeningScene.UntilAsync(harness, calls, "planning to be on", () => harness.Session.Commanders.PlanningOn);
        await FinishAsync(harness, calls, host);

        Assert.Equal(1, calls.AskedForTurn(2, 1));
        Assert.Equal(1, calls.AskedForTurn(3, 1));
    }
}
