using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks what the last update of a battle carries.</summary>
/// <remarks>
/// <para>Purpose: A battle that ended by itself gives its last playback, reason and winner once, and one that was left gives none of them, so no playback reaches a client twice.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleEndNoticeTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings Balanced = new(AiOnlyBattles.Balanced, 30, HumanBattles.Off);

    /// <summary>Starts an all-AI match with a battle on its first hex and an observer that fights it.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="viewAs">The seat the observer watches as, or null for every side.</param>
    private static async Task<TestClient> OpenAsync(SessionTestHarness harness, int? viewAs = null)
    {
        TestClient observer = await harness.ConnectLocalClientAsync();
        await observer.SendAsync(new ObserveRequest(viewAs is { } seat ? new SeatId(seat) : null));
        await observer.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await observer.WaitForAsync<BattleOfferUpdate>(_ => true);
        await observer.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        return observer;
    }

    private SessionTestHarness Harness(string seats) =>
        new(maps.Map, seats, turnLimit: 3, waitsForObserver: true, prepare: opening => BattleScenes.Contested(maps.Map, opening, Balanced, 1, 2));

    /// <summary>Readies beats until the battle ends and gives the ending update.</summary>
    /// <param name="observer">The observer.</param>
    private static async Task<BattleUpdate> PlayOutAsync(TestClient observer)
    {
        await observer.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);
        for (int beat = 1; beat < 60; beat++)
        {
            await observer.SendAsync(new BeatReadyRequest(beat, BeatOrders.None));
            BattleUpdate next = await observer.WaitForAsync<BattleUpdate>(update => update.View?.Beat == beat + 1 || update.Notice?.Ended == true);
            if (next.Notice?.Ended == true)
            {
                return next;
            }
        }

        throw new InvalidOperationException("The battle did not end.");
    }

    /// <summary>A watcher that leaves after beat one gets no playback twice.</summary>
    [Fact]
    public async Task ALeftBattleEndsWithNoPlaybackReasonOrWinner()
    {
        await using SessionTestHarness harness = Harness("AA");
        TestClient observer = await OpenAsync(harness);
        await observer.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);
        await observer.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await observer.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2 && update.Playback is not null);
        await observer.SendAsync(new ExitBattleRequest());
        BattleUpdate end = await observer.WaitForAsync<BattleUpdate>(update => update.Notice?.Ended == true);

        Assert.Null(end.Playback);
        Assert.Null(end.Notice!.EndReason);
        Assert.Null(end.Notice.Winner);
        Assert.Single(observer.Received.OfType<BattleUpdate>(), update => update.Playback is not null);
    }

    /// <summary>A watcher that leaves at beat one gets none of the three.</summary>
    [Fact]
    public async Task ALeaveAtBeatOneEndsWithNoPlaybackReasonOrWinner()
    {
        await using SessionTestHarness harness = Harness("AA");
        TestClient observer = await OpenAsync(harness);
        await observer.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);
        await observer.SendAsync(new ExitBattleRequest());
        BattleUpdate end = await observer.WaitForAsync<BattleUpdate>(update => update.Notice?.Ended == true);

        Assert.Null(end.Playback);
        Assert.Null(end.Notice!.EndReason);
        Assert.Null(end.Notice.Winner);
    }

    /// <summary>A battle that ends by itself carries the last playback and its reason, and every playback comes once.</summary>
    [Fact]
    public async Task ABattleThatEndsByItselfCarriesItsLastPlaybackAndReason()
    {
        await using SessionTestHarness harness = Harness("AA");
        TestClient observer = await OpenAsync(harness);
        BattleUpdate end = await PlayOutAsync(observer);

        Assert.NotNull(end.Playback);
        Assert.NotNull(end.Notice!.EndReason);
        Assert.Equal(end.Notice.EndReason == BattleEndReason.Elimination, end.Notice.Winner is not null);
        int beats = observer.Received.OfType<BattleUpdate>().Count(update => update.View is not null);
        Assert.Equal(beats, observer.Received.OfType<BattleUpdate>().Count(update => update.Playback is not null));
    }

    /// <summary>A battle that ends by itself carries its view after the last beat, and a left battle carries none.</summary>
    /// <remarks>
    /// <para>Purpose: The client plays the last beat towards the host's view and no longer works the units out itself.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The ending update holds a view with the reason and without the units that the beat removed, and the update of a left battle holds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheEndCarriesTheViewAfterTheLastBeatUnlessTheBattleWasLeft()
    {
        await using SessionTestHarness harness = Harness("AA");
        TestClient observer = await OpenAsync(harness);
        BattleUpdate end = await PlayOutAsync(observer);
        BattleView before = observer.Received.OfType<BattleUpdate>().Last(update => update.View is not null).View!;

        Assert.NotNull(end.Final);
        Assert.Equal(end.Notice!.EndReason, end.Final.EndReason);
        HashSet<string> removed = [.. end.Playback!.AirRemoved.Concat(end.Playback.RangedRemoved).Concat(end.Playback.MeleeRemoved).Select(unit => unit.Id.ToString())];
        Assert.DoesNotContain(end.Final.Units, unit => removed.Contains(unit.Id));
        Assert.True(end.Final.Units.Length <= before.Units.Length);

        await using SessionTestHarness other = Harness("AA");
        TestClient leaver = await OpenAsync(other);
        await leaver.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);
        await leaver.SendAsync(new ExitBattleRequest());
        Assert.Null((await leaver.WaitForAsync<BattleUpdate>(update => update.Notice?.Ended == true)).Final);
    }

    /// <summary>The end tells a viewer that sees the hex of every destroyed unit, and tells a second battle only of its own.</summary>
    /// <remarks>
    /// <para>Purpose: The list of destroyed strategic units goes out with the end of the battle that destroyed them, to a viewer who may know them.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The ending notice holds the units that the runner's last end names, and a viewer without sight holds none of another side's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheEndNamesTheDestroyedUnitsForWhoMayKnowThem()
    {
        await using SessionTestHarness harness = Harness("AAA");
        TestClient watcher = await OpenAsync(harness);
        BattleUpdate end = await PlayOutAsync(watcher);
        var (battle, destroyed) = harness.Match.Battles.LastEnd!.Value;

        Assert.Equal([.. destroyed.Select(unit => unit.Id)], end.Notice!.Destroyed.Select(unit => unit.Id));
        Assert.All(end.Notice.Destroyed, unit => Assert.Contains(destroyed, parent => parent.Id == unit.Id && parent.DisplayName == unit.Name));
        Assert.NotEqual(battle, harness.Match.State.Battle?.Id);
    }

    /// <summary>A watcher that does not see the hex learns nothing from the end.</summary>
    [Fact]
    public async Task AWatcherWithoutSightGetsTheEndWithNoPlaybackReasonOrWinner()
    {
        await using SessionTestHarness harness = Harness("AAA");
        TestClient observer = await OpenAsync(harness, viewAs: 3);
        await observer.WaitForAsync<BattleUpdate>(update => update.Notice is not null);
        Assert.False(BattleViews.For(maps.Map, harness.Match.State, new SeatId(3))?.Sees ?? true, "The watcher sees the hex of the scene");
        for (int beat = 1; beat < 60 && harness.Match.State.Battle is not null; beat++)
        {
            int planned = beat;
            await observer.SendAsync(new BeatReadyRequest(planned, BeatOrders.None));
            await harness.WaitUntilAsync(() => harness.Match.State.Battle is not { } battle || battle.Beat > planned);
        }

        BattleUpdate end = await observer.WaitForAsync<BattleUpdate>(update => update.Notice?.Ended == true);

        Assert.Null(end.Playback);
        Assert.Null(end.Notice!.EndReason);
        Assert.Null(end.Notice.Winner);
        Assert.All(observer.Received.OfType<BattleUpdate>(), update => Assert.Null(update.Playback));
    }

    /// <summary>The notice survives the codec with and without a reason and a winner.</summary>
    [Fact]
    public void TheNoticeRoundTripsThroughTheCodec()
    {
        BattleNotice plain = new(Core.State.Owner.Of(new SeatId(1)), Core.State.Owner.Of(new SeatId(2)), ["Europe"], true);
        foreach (BattleNotice notice in new[] { plain, plain with { EndReason = BattleEndReason.Elimination, Winner = Core.State.Owner.Of(new SeatId(2)) }, plain with { EndReason = BattleEndReason.Quiet } })
        {
            var update = new BattleUpdate(null, notice, null);
            BattleUpdate decoded = Assert.IsType<BattleUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(update)));

            Assert.Equal(notice.EndReason, decoded.Notice!.EndReason);
            Assert.Equal(notice.Winner, decoded.Notice.Winner);
        }

        BattleNotice named = plain with { Destroyed = [new DestroyedBattleUnit(new Core.Units.UnitId(new SideCode(SeatKind.Ai, 1), Core.Units.UnitType.Infantry, 3), Core.State.Owner.Of(new SeatId(1)), Core.Units.UnitType.Infantry, "III Infantry")] };
        BattleUpdate again = Assert.IsType<BattleUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new BattleUpdate(null, named, null))));
        Assert.Equal(named.Destroyed, again.Notice!.Destroyed);
    }

    /// <summary>The winner is the one side left after an elimination, and nothing else gives one.</summary>
    [Fact]
    public void TheWinnerIsTheOnlySideLeftAfterAnElimination()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "AA", new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
        match.Adopt(BattleSession.Start(maps.Map, match.State, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start."));
        Battle before = match.State.Battle!;
        match.Battles.CommitBeat(new SeatId(1), BeatOrders.None);
        match.Battles.CommitBeat(new SeatId(2), BeatOrders.None);
        BeatPlayback playback = match.Battles.ResolveBeat().Playback!;
        Owner one = Owner.Of(new SeatId(1));
        SubUnit[] ofOne = [.. before.SubUnits.Where(unit => unit.Owner == one)];
        Assert.NotEmpty(ofOne);

        Assert.Equal(one, ResolvedBeat.Of(before, before with { EndReason = BattleEndReason.Elimination, SubUnits = [.. ofOne] }, playback).Winner);
        Assert.Null(ResolvedBeat.Of(before, before with { EndReason = BattleEndReason.Mutual, SubUnits = [] }, playback).Winner);
        Assert.Null(ResolvedBeat.Of(before, before with { EndReason = BattleEndReason.Elimination, SubUnits = before.SubUnits }, playback).Winner);
        foreach (BattleEndReason reason in new[] { BattleEndReason.BeatLimit, BattleEndReason.Quiet, BattleEndReason.Exit, BattleEndReason.Idle })
        {
            ResolvedBeat row = ResolvedBeat.Of(before, before with { EndReason = reason, SubUnits = [.. ofOne] }, playback);
            Assert.Null(row.Winner);
            Assert.Equal(reason, row.EndReason);
            Assert.Equal(before.Beat, row.Beat);
        }
    }
}
