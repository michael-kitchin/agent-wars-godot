using AgentWars.Core.Battles;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Clocks;

/// <summary>Checks the clocks of a battle offer and of a beat, in a whole session on a clock that the test moves.</summary>
/// <remarks>
/// <para>Purpose: With the turn timer on, an unanswered offer counts as Ignore after a quarter of the turn time, and a human party that does not order a beat is asked for drafts and then commits nothing.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleClockTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings HumansVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    private SessionTestHarness Harness(ManualTimeProvider clock) =>
        new(maps.Map, "HA", turnLimit: 5, time: clock, prepare: opening => ClockTestKit.TimerOn(BattleScenes.Contested(maps.Map, opening, HumansVersusAi, 1, 2)));

    /// <summary>An offer that nobody answers counts as Ignore after a quarter of the turn time, and the seat is told of the clock.</summary>
    [Fact]
    public async Task AnUnansweredOfferCountsAsIgnoreAfterAQuarterOfTheTurn()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new PlaybackFinishedRequest(1));
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await client.WaitForAsync<BattleOfferUpdate>(_ => true);

        ClockUpdate offer = await ClockTestKit.ReceivedAsync<ClockUpdate>(client, update => update.Clock == ClockKind.Offer);
        int seconds = await ClockTestKit.AdvanceUntilAsync(time, () => harness.Match.State.TurnNumber == 2);

        Assert.Equal(new ClockUpdate(ClockKind.Offer, 30_000, 30_000, true), offer);
        Assert.InRange(seconds, 29, 33);
        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>A beat that the human does not order is asked for, and a draft that the player answers with is committed.</summary>
    [Fact]
    public async Task ABeatThatRunsOutAsksForDraftsAndCommitsThem()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        TestClient client = await StartBattleAsync(harness);

        ClockUpdate beat = await ClockTestKit.ReceivedAsync<ClockUpdate>(client, update => update.Clock == ClockKind.Beat);
        await ClockTestKit.AdvanceUntilAsync(time, () => client.Received.OfType<SendNow>().Any());
        await client.SendAsync(new TimedBeatReadyRequest(1, AgentWars.Core.Battles.Beats.BeatOrders.None));

        Assert.Equal(new ClockUpdate(ClockKind.Beat, 30_000, 30_000, true), beat);
        Assert.Equal(new SendNow(ClockKind.Beat, 1), client.Received.OfType<SendNow>().Single());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null || harness.Match.State.Battle.Beat == 2);
    }

    /// <summary>A party that does not answer in 5 seconds commits no orders, and the beat is played.</summary>
    [Fact]
    public async Task APartyThatDoesNotAnswerCommitsNoOrdersAfterFiveSeconds()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        TestClient client = await StartBattleAsync(harness);
        await ClockTestKit.AdvanceUntilAsync(time, () => client.Received.OfType<SendNow>().Any());

        int seconds = await ClockTestKit.AdvanceUntilAsync(time, () => harness.Match.State.Battle is null || harness.Match.State.Battle.Beat == 2);

        Assert.InRange(seconds, 4, 8);
    }

    /// <summary>After zero a beat's Ready cannot be taken back, and a beat's drafts that were not asked for are stale.</summary>
    [Fact]
    public async Task AfterZeroABeatsReadyCannotBeTakenBack()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        TestClient client = await StartBattleAsync(harness);
        await client.SendAsync(new TimedBeatReadyRequest(1, AgentWars.Core.Battles.Beats.BeatOrders.None));
        RequestRejected early = await client.WaitForAsync<RequestRejected>(_ => true);
        await ClockTestKit.AdvanceUntilAsync(time, () => client.Received.OfType<SendNow>().Any());

        await client.SendAsync(new BeatUnreadyRequest(1));
        RequestRejected unready = await client.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.StaleTurn, early.Reason);
        Assert.Equal(RejectionReason.TimeIsUp, unready.Reason);
    }

    /// <summary>A battle that is asked for after the turn clock reached zero is refused.</summary>
    [Fact]
    public async Task ABattleAskedForAfterZeroIsRefused()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new PlaybackFinishedRequest(1));
        await ClockTestKit.ReceivedAsync<ClockUpdate>(client, _ => true);
        await ClockTestKit.AdvanceUntilAsync(time, () => client.Received.OfType<SendNow>().Any());

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));

        Assert.Equal(RejectionReason.TimeIsUp, (await client.WaitForAsync<RequestRejected>(_ => true)).Reason);
    }

    /// <summary>A battle that starts during planning stops the turn clock, and the clock goes on with the time that was left when the battle ends.</summary>
    [Fact]
    public async Task ABattleStartedInPlanningStopsTheTurnClockAndItGoesOnWithTheTimeLeft()
    {
        var time = new ManualTimeProvider();
        await using SessionTestHarness harness = Harness(time);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new PlaybackFinishedRequest(1));
        await ClockTestKit.ReceivedAsync<ClockUpdate>(client, update => update.Clock == ClockKind.Turn && update.Running);
        await harness.WaitUntilAsync(() => time.WaitingTimers > 0);
        time.Advance(TimeSpan.FromSeconds(10));

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        ClockUpdate stopped = await ClockTestKit.ReceivedAsync<ClockUpdate>(client, update => update.Clock == ClockKind.Turn && !update.Running);
        await client.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (client.Received.OfType<ClockUpdate>().Count(update => update.Clock == ClockKind.Turn && update.Running) < 2)
        {
            Assert.True(DateTime.UtcNow < limit, "The clock did not go on.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }

        ClockUpdate resumed = client.Received.OfType<ClockUpdate>().Last(update => update.Clock == ClockKind.Turn && update.Running);
        Assert.Equal(110_000, stopped.RemainingMilliseconds);
        Assert.Equal(110_000, resumed.RemainingMilliseconds);
        Assert.Equal(120_000, resumed.TotalMilliseconds);
    }

    /// <summary>Plays the turn up to the first beat of a battle that the human chose to fight.</summary>
    /// <param name="harness">The harness.</param>
    private static async Task<TestClient> StartBattleAsync(SessionTestHarness harness)
    {
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new PlaybackFinishedRequest(1));
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        await client.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is not null);
        return client;
    }
}
