using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests seats that are out of the match, and plans with bad rows.</summary>
/// <remarks>
/// <para>Purpose: Proves the turn does not wait for a knocked-out seat, never consults its commander and refuses its edits, and that the bad rows of an AI plan are dropped one by one.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionKnockoutTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A knocked-out human is not waited for and cannot edit.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a seat that is out can stay connected and silent without stopping the match, and that its edits are refused.</para>
    /// <para>When to use: Run it after a change to the turn lifecycle or to edits.</para>
    /// <para>Expected outcome: The match ends on turn 4 though the knocked-out human never readies, its edit is rejected, and only the AI seat that is still in was consulted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task KnockedOutHumanIsNotWaitedForAndCannotEdit()
    {
        var commander = new CountingCommander();
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, commander: commander, prepare: state => KnockOut(state, 2));
        TestClient out2 = await harness.ConnectSeatedClientAsync(2);
        MatchView opening = (await out2.WaitForViewAsync(_ => true)).View;

        // The first turn cannot end before the first seat is claimed, so the edit still names the current turn.
        await out2.SendAsync(new EditRequest(1, new KeepBuildingEdit(opening.Own.Units.Length > 0 ? opening.Own.Units[0].Cell : maps.Map.Hexes.Keys.First(), true)));
        RequestRejected refused = await out2.WaitForAsync<RequestRejected>(_ => true);
        Task<MatchView> player = harness.PlayAsync(1);
        MatchState final = await harness.Running;
        await player;

        Assert.Equal(RejectionReason.InvalidEdit, refused.Reason);
        Assert.Equal(4, final.TurnNumber);
        Assert.Equal(3, commander.Calls);
        Assert.All(commander.Seats, seat => Assert.Equal(new SeatId(3), seat));
    }

    /// <summary>A seat that is knocked out in the turn it gave orders for leaves nothing behind, and the match goes on.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's orders are committed when it goes out, and its client sends one more Ready with the same orders before it knows.</para>
    /// <para>When to use: Run it after a change to commitments, knockouts or the merge of orders.</para>
    /// <para>Expected outcome: The seat goes out on turn 1, its late Ready does no harm, no unit or hex is left with it, and the other two play to the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatKnockedOutWithOrdersInFlightLeavesNothingBehind()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAH", turnLimit: 3, prepare: LoseHomeOfSeatThree);
        TestClient doomed = await harness.ConnectSeatedClientAsync(3);
        MatchView opening = (await doomed.WaitForViewAsync(_ => true)).View;
        OrderSet orders = OrderSet.Empty with { Moves = [.. opening.Own.Units.Select(unit => new UnitMove(unit.Id, unit.Cell))] };
        Assert.NotEmpty(orders.Moves);
        await doomed.SendAsync(new ReadyRequest(1, orders));
        TestClient player = await harness.ConnectSeatedClientAsync(1);
        UnitMove move = TestPlans.FirstMove((await player.WaitForViewAsync(_ => true)).View, maps.Map);
        await player.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [move] }));

        // Nobody waits for a seat that is out, so the player holds turn 2 until the late Ready is in. Otherwise a view of turn 3 could take the place of the one awaited here.
        await doomed.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await doomed.SendAsync(new ReadyRequest(2, orders));
        await player.WaitForViewAsync(update => update.View.TurnNumber == 2 && SessionTestHarness.PhaseOf(update, 3) == SeatPhase.Ready);
        await player.SendAsync(new ReadyRequest(2, OrderSet.Empty));
        await player.PlayToEndAsync();
        MatchState final = await harness.Running;

        Assert.Equal(1, final.Seats[2].Knockout!.Turn);
        Assert.Equal(4, final.TurnNumber);
        Assert.DoesNotContain(final.Units, unit => unit.Owner == Owner.Of(new SeatId(3)));
        Assert.DoesNotContain(Owner.Of(new SeatId(3)), final.Control.Values);
    }

    /// <summary>Gives the home of the third seat to the first, with the third seat's units outside it.</summary>
    /// <remarks>
    /// <para>Purpose: The seat is still in the match and has units to order, and the end of the turn knocks it out.</para>
    /// <para>When to use: As the <c>prepare</c> function of a harness.</para>
    /// <para>Expected outcome: A state in which the first seat controls every home hex of the third.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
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

    /// <summary>A knocked-out AI seat is never consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a commander is not called for a seat that is out.</para>
    /// <para>When to use: Run it after a change to how consultations start.</para>
    /// <para>Expected outcome: Only the seat that is still in was consulted, once for each turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task KnockedOutAiSeatIsNeverConsulted()
    {
        var commander = new CountingCommander();
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 3, commander: commander, prepare: state => KnockOut(state, 3));
        Task<MatchView> player = harness.PlayAsync(1);

        MatchState final = await harness.Running;
        await player;

        Assert.Equal(4, final.TurnNumber);
        Assert.Equal(3, commander.Calls);
        Assert.All(commander.Seats, seat => Assert.Equal(new SeatId(2), seat));
    }

    /// <summary>The bad rows of an AI plan are dropped and the good ones kept.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a faulty row cannot spoil a seat's whole plan, unlike a human's Ready, which is refused as a whole.</para>
    /// <para>When to use: Run it after a change to how an AI plan is applied.</para>
    /// <para>Expected outcome: Each seat's legal move is made, though the same plan also holds a second move of the same unit, a move of a unit that does not exist, a bad edit and an edit that is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task BadRowsOfAnAiPlanAreDroppedOneByOne()
    {
        var commander = new MixedPlanCommander();
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 1, commander: commander);

        MatchState final = await harness.Running;

        Assert.Equal(2, commander.Legal.Count);
        Assert.All(commander.Legal.Values, move => Assert.Equal(move.To, final.Units.Single(unit => unit.Id == move.Unit).Cell));
    }

    /// <summary>Marks a seat as knocked out in an opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test a match in which one seat is already out, with the consequences the rules apply.</para>
    /// <para>When to use: As the <c>prepare</c> function of a harness.</para>
    /// <para>Expected outcome: The seat has a knockout record and has lost its units and hexes as the rules say.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    /// <param name="seatNumber">The seat to knock out.</param>
    private static MatchState KnockOut(MatchState state, int seatNumber) =>
        KnockoutConsequences.Apply(state.WithSeat(new SeatId(seatNumber), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(seatNumber));
}
