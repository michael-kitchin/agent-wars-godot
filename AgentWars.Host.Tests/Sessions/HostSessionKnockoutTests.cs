using AgentWars.Core.Edits;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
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
        Task<MatchView> player = harness.PlayAsync(1);

        await out2.SendAsync(new EditRequest(1, new KeepBuildingEdit(opening.Own.Units.Length > 0 ? opening.Own.Units[0].Cell : maps.Map.Hexes.Keys.First(), true)));
        RequestRejected refused = await out2.WaitForAsync<RequestRejected>(_ => true);
        MatchState final = await harness.Running;
        await player;

        Assert.Equal(RejectionReason.InvalidEdit, refused.Reason);
        Assert.Equal(4, final.TurnNumber);
        Assert.Equal(3, commander.Calls);
        Assert.All(commander.Seats, seat => Assert.Equal(new SeatId(3), seat));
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
