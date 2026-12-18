using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks whole turns that hold more than one battle, or that other humans wait through.</summary>
/// <remarks>
/// <para>Purpose: A battle holds the turn, so the cases here prove that the turn goes on afterwards and that nobody else's commitments are lost.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleTurnScenarioTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Settings that offer a human the battles against AI seats.</summary>
    private static readonly BattleSettings AgainstAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    /// <summary>Two hexes are contested in one turn: the first by sides 1 and 2, the second by sides 3 and 2.</summary>
    /// <param name="seats">The seat code.</param>
    private SessionTestHarness TwoHexes(string seats) =>
        new(maps.Map, seats, turnLimit: 3, prepare: opening =>
            BattleScenes.ContestedOn(BattleScenes.Contested(maps.Map, opening, AgainstAi, 1, 2), BattleScenes.OtherHex(maps.Map), 3, 2));

    /// <summary>Two humans each start a battle from planning, one after the other, and the turn resolves when both are Ready.</summary>
    [Fact]
    public async Task TwoBattlesInOneTurnAreFoughtOneAfterTheOther()
    {
        await using SessionTestHarness harness = TwoHexes("HAH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient third = await harness.ConnectSeatedClientAsync(3);

        await first.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await harness.WaitUntilAsync(() => harness.Match.State.Battle?.Hex == BattleScenes.Hex(maps.Map));
        await first.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        await third.SendAsync(new StartBattleRequest(BattleScenes.OtherHex(maps.Map)));
        await harness.WaitUntilAsync(() => harness.Match.State.Battle?.Hex == BattleScenes.OtherHex(maps.Map));
        await third.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        Assert.Contains(new SeatId(1), harness.Match.State.FoughtThisTurn);
        Assert.Contains(new SeatId(3), harness.Match.State.FoughtThisTurn);
        Assert.Equal(1, harness.Match.State.TurnNumber);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await third.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        // The hexes that are still contested are offered when the turn resolves, and each human lets them go.
        await first.WaitForAsync<BattleOfferUpdate>(_ => true);
        await first.SendAsync(new BattleChoiceRequest(1, null));
        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2 || harness.Match.Battles.Asking == new SeatId(3));
        if (harness.Match.State.TurnNumber == 1)
        {
            await third.SendAsync(new BattleChoiceRequest(1, null));
            await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);
        }

        Assert.Empty(harness.Match.State.FoughtThisTurn);
    }

    /// <summary>Another human's Ready is kept while a battle that does not involve them is fought.</summary>
    [Fact]
    public async Task AHumanWhoIsReadyStaysReadyAcrossAnotherHumansBattle()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAH", turnLimit: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, AgainstAi, 1, 2));
        TestClient fighter = await harness.ConnectSeatedClientAsync(1);
        TestClient bystander = await harness.ConnectSeatedClientAsync(3);
        await bystander.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await bystander.WaitForViewAsync(view => view.Seats.Any(seat => seat.Seat == new SeatId(3) && seat.Phase == SeatPhase.Ready));

        await fighter.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await bystander.WaitForViewAsync(view => view.Seats.Any(seat => seat.Seat == new SeatId(1) && seat.Phase == SeatPhase.InBattle));
        await fighter.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        SeatViewUpdate after = await bystander.WaitForViewAsync(view => view.Seats.Any(seat => seat.Seat == new SeatId(3) && seat.Phase == SeatPhase.Ready));
        Assert.NotNull(after);
        Assert.Equal(1, harness.Match.State.TurnNumber);
    }

    /// <summary>An order for a unit that a battle took from the match is dropped without a fault, and the turn resolves.</summary>
    [Fact]
    public async Task AnOrderForAUnitThatNoLongerExistsIsDroppedQuietly()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAH", turnLimit: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, AgainstAi, 1, 2));
        TestClient fighter = await harness.ConnectSeatedClientAsync(1);
        TestClient bystander = await harness.ConnectSeatedClientAsync(3);
        UnitMove move = TestPlans.FirstMove(harness.Match.ViewFor(new SeatId(3)), maps.Map);
        await bystander.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [move] }));
        await bystander.WaitForViewAsync(view => view.Seats.Any(seat => seat.Seat == new SeatId(3) && seat.Phase == SeatPhase.Ready));
        await fighter.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is not null);

        // The battle's losses leave the match as it ends, so the unit is taken out here.
        await fighter.WaitForViewAsync(view => SessionTestHarness.PhaseOf(view, 1) == SeatPhase.InBattle);
        await fighter.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        // The session loop adopts the AI seat's plan after the battle, and a write from this thread during that would be lost. Adopt only once the AI seat is ready again.
        await fighter.WaitForViewAsync(view => SessionTestHarness.PhaseOf(view, 1) != SeatPhase.InBattle);
        await fighter.WaitForViewAsync(view => SessionTestHarness.PhaseOf(view, 2) == SeatPhase.Ready);
        harness.Match.Adopt(harness.Match.State with { Units = [.. harness.Match.State.Units.Where(unit => unit.Id != move.Unit)] });
        await fighter.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await fighter.WaitForAsync<BattleOfferUpdate>(_ => true);
        await fighter.SendAsync(new BattleChoiceRequest(1, null));

        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);
        Assert.DoesNotContain(harness.Match.State.Units, unit => unit.Id == move.Unit);
    }

    /// <summary>A local observer who lets the offer of an all-AI turn go sees the turn resolve with no battle.</summary>
    [Fact]
    public async Task AnObserverWhoIgnoresTheOfferStillResolvesTheTurn()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3, waitsForObserver: true, prepare: opening =>
            BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.Balanced, 30, HumanBattles.Off), 1, 2));
        TestClient observer = await harness.ConnectLocalClientAsync();
        await observer.SendAsync(new ObserveRequest(null));
        await observer.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await observer.WaitForAsync<BattleOfferUpdate>(_ => true);

        await observer.SendAsync(new BattleChoiceRequest(1, null));

        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);
        Assert.Null(harness.Match.State.Battle);
    }
}
