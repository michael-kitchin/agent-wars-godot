using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests the host seat's request to hand a seat to an AI commander.</summary>
/// <remarks>
/// <para>Purpose: Proves each refusal, that a match goes on without the seat, that the others see the change, that an open battle goes on at the same beat, and that the file holds the change.</para>
/// <para>When to use: Run it after a change to the handover request or the session's seat list.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class SeatHandoverRequestTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Settings that offer every battle with a human.</summary>
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>Asks for a handover and waits for its refusal.</summary>
    private static async Task<RequestRejected> RefusedAsync(TestClient client, int seat)
    {
        await client.SendAsync(new HandSeatToAiRequest(new SeatId(seat)));
        return await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason is RejectionReason.SeatCannotBeHandedOver or RejectionReason.NotHostSeat);
    }

    /// <summary>A request that does not fit gives its own sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Proves every check of the handover.</para>
    /// <para>When to use: Run it after a change to the checks.</para>
    /// <para>Expected outcome: A refusal with the reason and sentence of the check, and no change of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EachCheckRefusesWithItsOwnSentence()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHHA", hostSeat: 1, isLoaded: true);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(_ => true);

        Assert.Equal(RejectionReason.NotHostSeat, (await RefusedAsync(other, 3)).Reason);
        Assert.Contains("active human seat", (await RefusedAsync(host, 4)).Detail, StringComparison.Ordinal);
        Assert.Contains("claimed since", (await RefusedAsync(host, 2)).Detail, StringComparison.Ordinal);
        Assert.Equal(SeatKind.Human, harness.Match.State.Seats[2].Kind);

        await using var all = new SessionTestHarness(maps.Map, "HH", hostSeat: 1, isLoaded: true);
        TestClient first = await all.ConnectSeatedClientAsync(1);
        TestClient second = await all.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(_ => true);
        await second.WaitForViewAsync(_ => true);
        Assert.Contains("Every human seat", (await RefusedAsync(first, 2)).Detail, StringComparison.Ordinal);

        await using var fresh = new SessionTestHarness(maps.Map, "HHA", hostSeat: 1);
        TestClient notLoaded = await fresh.ConnectSeatedClientAsync(1);
        Assert.Contains("was loaded", (await RefusedAsync(notLoaded, 2)).Detail, StringComparison.Ordinal);
    }

    /// <summary>A seat that never returns is handed over, the match plays on, and the file holds it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the main path: the turn resolves without the seat, the others see an AI seat, and the stored state names the former player and can be given back.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: Turn 2 is reached, the view shows the AI kind, and the last stored state holds the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatThatNeverReturnsIsHandedOverAndTheMatchPlaysOn()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1, isLoaded: true);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        await host.WaitForViewAsync(_ => true);

        await host.SendAsync(new HandSeatToAiRequest(new SeatId(2)));
        SeatViewUpdate changed = await host.WaitForViewAsync(update => update.Seats.Any(seat => seat.Seat == new SeatId(2) && seat.Kind == SeatKind.Ai));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);

        Assert.Equal(SeatKind.Ai, changed.Seats.Single(seat => seat.Seat == new SeatId(2)).Kind);
        AgentWars.Core.State.MatchState stored = harness.Store.States[^1];
        Assert.Equal(SeatKind.Ai, stored.Seats[1].Kind);
        Assert.NotNull(stored.Seats[1].FormerPlayer);
        Assert.Equal(SeatKind.Human, SeatHandover.ToHuman(stored, new SeatId(2)).Seats[1].Kind);
    }

    /// <summary>A seat that is a party of the open battle is handed over and the battle goes on at its beat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a handover during a battle keeps the beat, plays the new AI party by its rules and ends the battle.</para>
    /// <para>When to use: Run it after a change to the handover or the battle runner.</para>
    /// <para>Expected outcome: The beat number is unchanged by the handover, and the battle ends once the human party readies its beats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHandoverDuringTheSeatsBattleGoesOnAtTheSameBeat()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1, isLoaded: true, prepare: opening => Fighting(opening));
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        BattleUpdate first = await host.WaitForAsync<BattleUpdate>(update => update.View is not null);
        int beat = first.View!.Beat;

        await host.SendAsync(new HandSeatToAiRequest(new SeatId(2)));
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[1].Kind == SeatKind.Ai);

        Assert.Equal(beat, harness.Match.State.Battle?.Beat);
        await host.SendAsync(new BeatReadyRequest(beat, BeatOrders.None));
        await host.WaitForAsync<BattleUpdate>(update => update.View?.Beat == beat + 1);
        await host.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>A party is told when a handover changes the shape of its battle, within the same beat.</summary>
    /// <remarks>
    /// <para>Purpose: The battle screen reads the sides and the shape from the battle's view, so a view from before the handover would show the wrong ones until the next beat.</para>
    /// <para>When to use: Run after a change to the broadcast of battles or to handovers.</para>
    /// <para>Expected outcome: A second view of the same beat with the new shape and no playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHandoverSendsAPartyTheNewShapeWithinTheBeat()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1, isLoaded: true, prepare: opening => Fighting(opening));
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        BattleUpdate first = await host.WaitForAsync<BattleUpdate>(update => update.View?.Shape == BattleShape.TwoParty);

        await host.SendAsync(new HandSeatToAiRequest(new SeatId(2)));
        BattleUpdate changed = await host.WaitForAsync<BattleUpdate>(update => update.View?.Shape == BattleShape.WithHuman);

        Assert.Equal(first.View!.Beat, changed.View!.Beat);
        Assert.Null(changed.Playback);
    }

    /// <summary>A client that does not see the hex gets a second notice when a handover changes which side leads.</summary>
    /// <remarks>
    /// <para>Purpose: The notice names the sides, and a person leads a battle against an AI side.</para>
    /// <para>When to use: Run after a change to the broadcast of battles or to handovers.</para>
    /// <para>Expected outcome: A notice with the other side as the lead, and never a view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHandoverSendsANewNoticeToAClientThatDoesNotSeeTheHex()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHHA", turnLimit: 2, hostSeat: 3, isLoaded: true, prepare: opening => Fighting(opening));
        TestClient host = await harness.ConnectSeatedClientAsync(3);
        BattleUpdate first = await host.WaitForAsync<BattleUpdate>(_ => true);
        Assert.Equal(new SeatId(1), first.Notice?.Lead.Seat);

        await host.SendAsync(new HandSeatToAiRequest(new SeatId(1)));
        BattleUpdate changed = await host.WaitForAsync<BattleUpdate>(update => update.Notice?.Lead.Seat == new SeatId(2));

        Assert.False(changed.Notice!.Ended);
        Assert.All(host.Received.OfType<BattleUpdate>(), update => Assert.Null(update.View));
    }

    /// <summary>Makes a state with an open battle between the first two seats.</summary>
    private AgentWars.Core.State.MatchState Fighting(AgentWars.Core.State.MatchState opening)
    {
        var hex = BattleScenes.Hex(maps.Map);
        AgentWars.Core.State.MatchState contested = BattleScenes.Contested(maps.Map, opening, Every, 1, 2);
        return AgentWars.Core.Battles.BattleSession.Start(maps.Map, contested, hex, new AgentWars.Core.Randomness.SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
    }

    /// <summary>A handover of a seat that does not fight leaves the beat's plans alone.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a human whose Ready was accepted is not taken back without a word, which would hold the battle for good.</para>
    /// <para>When to use: Run it after a change to the handover or the battle's plans.</para>
    /// <para>Expected outcome: The first party's plan stands after the handover, and the beat resolves when the second party is ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHandoverOutsideTheBattleKeepsTheReadyParties()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHHA", turnLimit: 2, hostSeat: 1, isLoaded: true, prepare: opening => Fighting(opening));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        int beat = (await first.WaitForAsync<BattleUpdate>(update => update.View is not null)).View!.Beat;
        await first.SendAsync(new BeatReadyRequest(beat, BeatOrders.None));
        await harness.WaitUntilAsync(() => harness.Match.Battles.HasPlan(new SeatId(1)));

        await first.SendAsync(new HandSeatToAiRequest(new SeatId(3)));
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[2].Kind == SeatKind.Ai);
        Assert.True(harness.Match.Battles.HasPlan(new SeatId(1)));
        await second.SendAsync(new BeatReadyRequest(beat, BeatOrders.None));

        await first.WaitForAsync<BattleUpdate>(update => update.View?.Beat == beat + 1 || update.Notice is { Ended: true });
    }
}
