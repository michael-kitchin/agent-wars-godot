using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Pausing;

/// <summary>A battle between a person and the stand-in that plays the seat of a player who dropped.</summary>
/// <remarks>
/// <para>Purpose: Proves that the stand-in's model cannot end the battle of the person who is still there, that it is never offered the exit, that the person's exit ends the battle at once, and that the player who returns during the battle gets the seat back.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes, with no real model and no network.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class StandInBattleTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The model of the stand-in.</summary>
    private const string StandInModel = "stand/in-model";

    /// <summary>Makes the setup of the stand-in.</summary>
    private static StandInSetup Setup() => new(new ApiKey("stand-in-key-not-real"), StandInModel, null, ProviderSort.Throughput, DoctrineChoice.Balanced);

    /// <summary>Starts a match of two humans on a contested hex, with a stand-in set up and the host asked about a dropped player.</summary>
    private ModelSessionHarness Start(StandInModelCalls calls)
    {
        ModelSessionHarness? harness = null;
        calls.Read = () => harness!.Match.State;
        harness = new ModelSessionHarness(maps.Map, "HH", calls, new ModelSessionSetup
        {
            HostSeat = 1,
            TurnLimit = 3,
            LedSeats = new HashSet<int>(),
            StandIn = Setup(),
            WaitsForObserver = false,
            Prepare = opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, 20, HumanBattles.Every) { HumanBeatLimit = 50 }, 1, 2) is var contested
                ? contested with { Settings = contested.Settings with { Humans = contested.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } }
                : contested,
        });
        return harness;
    }

    /// <summary>Fights the offered battle with both players, drops the second, and lets the stand-in take the seat.</summary>
    private static async Task<TestClient> FightAgainstStandInAsync(ModelSessionHarness harness)
    {
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2 && update.Seats.All(seat => seat.Phase != SeatPhase.Vacant));
        await other.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await host.WaitForAsync<BattleOfferUpdate>(_ => true);
        await host.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        await host.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[1].IsStandIn);
        return host;
    }

    /// <summary>Tells whether a call was for the battle's orders.</summary>
    private static bool IsBattleCall(StandInModelCalls.Call call) => call.Prompt.Contains("tactical beat:", StringComparison.Ordinal);

    /// <summary>A stand-in that sets the exit flag does not end the battle of the person, and its prompt never offers the flag.</summary>
    [Fact]
    public async Task AStandInsExitFlagDoesNotEndTheBattleOfAPerson()
    {
        var calls = new StandInModelCalls { ExitInBattle = true };
        await using ModelSessionHarness harness = Start(calls);
        TestClient host = await FightAgainstStandInAsync(harness);

        await host.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        BattleUpdate next = await host.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2 || update.Notice?.Ended == true);
        await harness.WaitUntilAsync(() => calls.Of(StandInModel).Any(IsBattleCall));

        Assert.NotEqual(true, next.Notice?.Ended);
        Assert.NotNull(harness.Match.State.Battle);
        Assert.All(calls.Of(StandInModel).Where(IsBattleCall), call => Assert.DoesNotContain("exitBattle", call.Prompt, StringComparison.Ordinal));
    }

    /// <summary>The person's exit ends the battle at once, though the stand-in stays.</summary>
    [Fact]
    public async Task APersonLeavingEndsTheBattleAgainstTheStandIn()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start(calls);
        TestClient host = await FightAgainstStandInAsync(harness);

        await host.SendAsync(new BeatReadyRequest(1, BeatOrders.None with { ExitBattle = true }));
        BattleUpdate ended = await host.WaitForAsync<BattleUpdate>(update => update.Notice?.Ended == true);

        Assert.Equal(BattleEndReason.Exit, ended.Notice?.EndReason);
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
    }

    /// <summary>The player who comes back during the battle gets the seat, and the battle goes on with both people.</summary>
    [Fact]
    public async Task APlayerWhoReturnsDuringTheBattleGetsTheSeatAndTheBattleGoesOn()
    {
        var calls = new StandInModelCalls { ExitInBattle = true };
        await using ModelSessionHarness harness = Start(calls);
        TestClient host = await FightAgainstStandInAsync(harness);

        TestClient back = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[1].Kind == SeatKind.Human && !harness.Match.State.Seats[1].IsStandIn);
        await back.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await host.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await back.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        BattleUpdate next = await back.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2 || update.Notice?.Ended == true);

        Assert.NotEqual(true, next.Notice?.Ended);
        Assert.NotNull(harness.Match.State.Battle);
        Assert.False(harness.Match.State.Seats[1].IsStandIn);
    }

    /// <summary>The orders that a player gave for the beat stand when the other side is handed to the stand-in.</summary>
    /// <remarks>
    /// <para>Purpose: The host answers the question while a beat is open, and the player who already pressed Ready is not asked again.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The beat is played with one Ready of the player.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AHandoverKeepsTheBeatOfThePlayerWhoIsReady()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start(calls);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2 && update.Seats.All(seat => seat.Phase != SeatPhase.Vacant));
        await other.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await host.WaitForAsync<BattleOfferUpdate>(_ => true);
        await host.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        await host.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);
        await host.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await harness.WaitUntilAsync(() => harness.Match.Battles.HasPlan(new SeatId(1)));
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);

        await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
        BattleUpdate next = await host.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2 || update.Notice?.Ended == true);

        Assert.NotNull(next);
    }
}
