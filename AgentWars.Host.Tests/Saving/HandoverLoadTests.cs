using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests that a battle goes on after a seat was handed over while the match was loaded.</summary>
/// <remarks>
/// <para>Purpose: Proves each way the beats of a handed-over battle advance: with an observer, in the console without one, with a second human who still plays, and when a seat is given back to a person. In each the battle ends and the turn then resolves.</para>
/// <para>When to use: Run it after a change to the handover, the battle's beats or the claims.</para>
/// <para>Expected outcome: Each test passes. Each waits for a condition and never for a fixed time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HandoverLoadTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Settings that offer every battle with a human.</summary>
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>Builds the state that a load hands to the session: a battle that is open, with seats handed over.</summary>
    /// <remarks>
    /// <para>Purpose: Starts a real battle between the first two seats (and Neutral when asked), then applies the handover.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A state with an open battle whose parties follow the new kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The kinds of the seats before the handover.</param>
    /// <param name="against">Whether the first seat fights Neutral and not the second seat.</param>
    /// <param name="before">A change that comes before the battle starts, or null.</param>
    /// <param name="after">The handover that follows the start.</param>
    private MatchState Loaded(string code, bool against, Func<MatchState, MatchState>? before, Func<MatchState, MatchState> after)
    {
        var random = new SeededRandomSources();
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor(code), 1, random).State;
        if (before is not null)
        {
            opening = before(opening);
        }

        HexCell hex = BattleScenes.Hex(maps.Map);
        MatchState contested = against
            ? BattleScenes.With(BattleScenes.ContestedOn(opening, hex, 1), hex, 0, UnitType.Infantry) with { Settings = opening.Settings with { Battles = Every } }
            : BattleScenes.Contested(maps.Map, opening, Every, 1, 2);
        MatchState fighting = BattleSession.Start(maps.Map, contested, hex, random).State ?? throw new InvalidOperationException("The battle did not start.");
        return after(fighting);
    }

    /// <summary>Observes a battle and asks for each beat until it ends.</summary>
    private static async Task WatchBeatsAsync(TestClient observer, SessionTestHarness harness)
    {
        await observer.SendAsync(new ObserveRequest(null));
        while (harness.Match.State.Battle is not null)
        {
            BattleUpdate update = await observer.WaitForAsync<BattleUpdate>(candidate => candidate.View is not null || candidate.Notice?.Ended == true);
            if (update.View is { } view)
            {
                await observer.SendAsync(new BeatReadyRequest(view.Beat, BeatOrders.None));
            }
        }
    }

    /// <summary>A battle of an AI side against Neutral, after a handover, is played with an observer who readies the beats.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the observer may ready the beats of a battle against Neutral.</para>
    /// <para>When to use: Run it after a change to the observer's battle requests.</para>
    /// <para>Expected outcome: The battle ends, and the observer's Ready resolves the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHandedOverBattleAgainstNeutralIsPlayedByTheObserver()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 2, waitsForObserver: true, prepare: _ => Loaded("HA", true, null, state => SeatHandover.ToAi(state, new SeatId(1))));
        TestClient observer = await harness.ConnectLocalClientAsync();

        await WatchBeatsAsync(observer, harness);

        Assert.Null(harness.Match.State.Battle);
        await observer.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);
    }

    /// <summary>A battle between two AI sides, after a handover, is played with an observer.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the first row of the table with an observer.</para>
    /// <para>When to use: Run it after a change to the handover or the observer.</para>
    /// <para>Expected outcome: The battle ends and the turn resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHandedOverBattleBetweenTwoAiSidesIsPlayedByTheObserver()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 2, waitsForObserver: true, prepare: _ => Loaded("HA", false, null, state => SeatHandover.ToAi(state, new SeatId(1))));
        TestClient observer = await harness.ConnectLocalClientAsync();

        await WatchBeatsAsync(observer, harness);
        await observer.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);
    }

    /// <summary>In the console without an observer, a handed-over battle plays by itself and the turn resolves.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the console case, for a battle against an AI side and one against Neutral.</para>
    /// <para>When to use: Run it after a change to the battle's beats.</para>
    /// <para>Expected outcome: The run ends at its turn limit with no battle open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="against">Whether the battle is against Neutral.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InTheConsoleAHandedOverBattlePlaysItselfAndTheTurnResolves(bool against)
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 1, prepare: _ => Loaded("HA", against, null, state => SeatHandover.ToAi(state, new SeatId(1))));

        MatchState final = await harness.Running;

        Assert.Null(final.Battle);
    }

    /// <summary>A scripted human who loads into an open battle readies its turn once the battle ends.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the console's scripted player does not wait for a view that never comes: its first Ready is refused while the battle is open, and it asks again when the battle ends.</para>
    /// <para>When to use: Run it after a change to the scripted player or to the load of an open battle.</para>
    /// <para>Expected outcome: The battle ends, the turn resolves, and the match reaches its limit with no battle open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AScriptedHumanReadiesTheTurnAfterAnOpenBattleEnds()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 1, prepare: _ => Loaded("HA", false, null, state => state));
        Task<MatchView> player = harness.PlayAsync(1);

        MatchState final = await harness.Running;

        Assert.Null(final.Battle);
        await player.WaitAsync(TimeSpan.FromMinutes(5), TestContext.Current.CancellationToken);
    }

    /// <summary>A second human who still plays lets the beats play once the seat was claimed, and then the turn resolves.</summary>
    /// <remarks>
    /// <para>Purpose: Proves no observer is needed while another human plays, and that no beat is played before that human claimed the seat.</para>
    /// <para>When to use: Run it after a change to the claims or the battle's beats.</para>
    /// <para>Expected outcome: The beat number does not move before the claim. After it the battle ends, and the human's Ready resolves the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="against">Whether the battle is against Neutral.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ASecondHumanWhoStillPlaysLetsTheBeatsPlayAfterTheClaim(bool against)
    {
        MatchState loaded = Loaded("HAH", against, null, state => SeatHandover.ToAi(state, new SeatId(1)));
        int start = loaded.Battle!.Beat;
        await using var harness = new SessionTestHarness(maps.Map, "AAH", turnLimit: 3, waitsForObserver: true, prepare: _ => loaded);
        Assert.Equal(start, harness.Match.State.Battle?.Beat);

        TestClient human = await harness.ConnectSeatedClientAsync(3);
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);
    }

    /// <summary>A seat that goes back to a person in the middle of a battle gets the battle's view and readies its beat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the last rows of the table: two AI sides, one given back.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: The person's client receives the battle's view, and a Ready moves the battle to the next beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatGivenBackInABattleGetsItsViewAndReadiesItsBeat()
    {
        MatchState loaded = Loaded("HA", false, state => SeatHandover.ToAi(state, new SeatId(1)), state => SeatHandover.ToHuman(state, new SeatId(1)));
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, waitsForObserver: true, prepare: _ => loaded);
        TestClient person = await harness.ConnectSeatedClientAsync(1);

        BattleUpdate shown = await person.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await person.SendAsync(new BeatReadyRequest(shown.View!.Beat, BeatOrders.None));

        await person.WaitForAsync<BattleUpdate>(update => update.View?.Beat == shown.View.Beat + 1 || update.Notice?.Ended == true);
    }
}
