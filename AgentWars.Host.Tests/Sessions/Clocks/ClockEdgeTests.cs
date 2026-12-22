using AgentWars.Core.Battles;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Clocks;

/// <summary>Checks the clocks where they meet a model, a rejoin, a fog of war and a change of the option.</summary>
/// <remarks>
/// <para>Purpose: The turn and beat clocks must never cut off a model that still plans, must reach a player who comes back, must not leak a battle to a seat that cannot see it, and must keep the length that the turn opened with.</para>
/// <para>When to use: Run by the test runner, on a manual clock.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class ClockEdgeTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings HumansVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    /// <summary>Makes a request that changes the turn timer.</summary>
    /// <param name="timer">The option's text.</param>
    private static ChangeOptionsRequest Timer(string timer) => new(true, AgentWars.Core.Diplomacy.AgreementOptions.Default) { TurnTimer = timer };

    /// <summary>Claims both seats of a two-human match and reports every playback finished for turn 1.</summary>
    /// <param name="harness">The session's harness.</param>
    private static async Task<(TestClient First, TestClient Second)> ClaimedAsync(SessionTestHarness harness)
    {
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.Seats.Length == 2);
        return (first, second);
    }

    /// <summary>A model that still plans at zero is not cut off: the turn waits for it, and the clock takes nothing from it.</summary>
    [Fact]
    public async Task AModelThatStillPlansAtZeroHoldsTheTurnUntilItAnswers()
    {
        var time = new ManualTimeProvider();
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = gates.Start(maps.Map, "HA", new ModelSessionSetup { Time = time, Prepare = state => ClockTestKit.TimerOn(state) });
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => gates.Held.TryGetValue(2, out var calls) && calls.Count >= 1);
        await client.SendAsync(new PlaybackFinishedRequest(1));
        await ClockTestKit.ReceivedAsync<ClockUpdate>(client, update => update.Running);
        await ClockTestKit.AdvanceUntilAsync(time, () => client.Received.OfType<SendNow>().Any(), stepSeconds: 15);

        await client.SendAsync(new TimedReadyRequest(1, OrderSet.Empty));
        await ClockTestKit.ReceivedAsync<SeatViewUpdate>(client, update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);

        Assert.Equal(1, harness.Match.State.TurnNumber);
        Assert.Empty(client.Received.OfType<OrdersDropped>());
        gates.Release(2);
        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);
    }

    /// <summary>A player who comes back over a socket learns the running clock with the view.</summary>
    [Fact]
    public async Task APlayerWhoRejoinsLearnsTheRunningClock()
    {
        var time = new ManualTimeProvider();
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 5, time: time, topology: topology, prepare: state => ClockTestKit.TimerOn(state));
        (TestClient first, TestClient second) = await ClaimedAsync(harness);
        await first.SendAsync(new PlaybackFinishedRequest(1));
        await second.SendAsync(new PlaybackFinishedRequest(1));
        await ClockTestKit.ReceivedAsync<ClockUpdate>(first, update => update.Running);
        await first.DisposeAsync();
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);

        await using TestClient back = await SeatReturn.Async(harness, topology, first, 1);

        ClockUpdate learned = await ClockTestKit.ReceivedAsync<ClockUpdate>(back, update => update.Clock == ClockKind.Turn);
        Assert.Equal(new ClockUpdate(ClockKind.Turn, 120_000, 120_000, true), learned);
    }

    /// <summary>A seat that does not see a battle's hex is never sent the beat clock, which would let it count the beats.</summary>
    [Fact]
    public async Task ASeatThatDoesNotSeeTheBattleGetsNoBeatClock()
    {
        var time = new ManualTimeProvider();
        await using var harness = new SessionTestHarness(maps.Map, "HAH", turnLimit: 5, time: time, prepare: opening => ClockTestKit.TimerOn(BattleScenes.Contested(maps.Map, opening, HumansVersusAi, 1, 2)));
        TestClient party = await harness.ConnectSeatedClientAsync(1);
        TestClient watcher = await harness.ConnectSeatedClientAsync(3);
        await party.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await watcher.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await party.WaitForAsync<BattleOfferUpdate>(_ => true);
        await party.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));

        await ClockTestKit.ReceivedAsync<ClockUpdate>(party, update => update.Clock == ClockKind.Beat);
        await watcher.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await watcher.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.BattleInProgress);

        Assert.DoesNotContain(watcher.Received, message => message is ClockUpdate { Clock: ClockKind.Beat } or SendNow { Clock: ClockKind.Beat });
    }

    /// <summary>A timer that is switched on in the middle of a turn starts with the next turn.</summary>
    [Fact]
    public async Task ATimerSwitchedOnInTheMiddleOfATurnCountsFromTheNextTurn()
    {
        var time = new ManualTimeProvider();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 5, time: time, hostSeat: 1);
        (TestClient first, TestClient second) = await ClaimedAsync(harness);
        await first.SendAsync(new PlaybackFinishedRequest(1));
        await second.SendAsync(new PlaybackFinishedRequest(1));

        await first.SendAsync(Timer("2"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Humans.TurnTimerMinutes == 2);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);
        Assert.DoesNotContain(first.Received, message => message is ClockUpdate);
        await first.SendAsync(new PlaybackFinishedRequest(2));
        await second.SendAsync(new PlaybackFinishedRequest(2));

        Assert.Equal(new ClockUpdate(ClockKind.Turn, 120_000, 120_000, true), await ClockTestKit.ReceivedAsync<ClockUpdate>(first, _ => true));
    }

    /// <summary>A timer that is switched off in the middle of a turn still runs out that turn.</summary>
    [Fact]
    public async Task ATimerSwitchedOffInTheMiddleOfATurnStillRunsOutThatTurn()
    {
        var time = new ManualTimeProvider();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 5, time: time, hostSeat: 1, prepare: state => ClockTestKit.TimerOn(state));
        (TestClient first, TestClient second) = await ClaimedAsync(harness);
        await first.SendAsync(new PlaybackFinishedRequest(1));
        await second.SendAsync(new PlaybackFinishedRequest(1));
        await ClockTestKit.ReceivedAsync<ClockUpdate>(first, update => update.Running);

        await first.SendAsync(Timer("off"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Humans.TurnTimerMinutes is null);
        await ClockTestKit.AdvanceUntilAsync(time, () => second.Received.OfType<SendNow>().Any(), stepSeconds: 15);

        Assert.Equal(new SendNow(ClockKind.Turn, 1), second.Received.OfType<SendNow>().Single());
    }
}
