using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests Ready, taking Ready back, and rejected requests.</summary>
/// <remarks>
/// <para>Purpose: Proves that Ready is revocable and that a rejected request changes nothing and goes only to its sender.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionReadyTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>With two humans, the first readies and un-readies, then the second readies.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the turn waits for a seat that took Ready back.</para>
    /// <para>When to use: Run it after a change to requests or rejections.</para>
    /// <para>Expected outcome: The second sees the first as Planning and turn 1, and the turn advances only when the first readies again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ReadyCanBeTakenBack()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.Length == 2);

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);
        await first.SendAsync(new UnreadyRequest(1));
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Planning && update.View.TurnNumber == 1);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        SeatViewUpdate seen = await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Ready);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        SeatViewUpdate next = await second.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal((1, SeatPhase.Planning), (seen.View.TurnNumber, SessionTestHarness.PhaseOf(seen, 1)));
        Assert.Equal(2, next.View.TurnNumber);
    }

    /// <summary>Each rejection reason is sent for its own mistake.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host names the reason and answers only the sender.</para>
    /// <para>When to use: Run it after a change to requests or rejections.</para>
    /// <para>Expected outcome: The reason for each of seven mistakes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatCode">The seat list.</param>
    /// <param name="mistake">Which mistake to make.</param>
    /// <param name="expected">The reason the host must give.</param>
    [Theory]
    [InlineData("HH", "claimMissingSeat", RejectionReason.UnknownSeat)]
    [InlineData("HA", "claimAiSeat", RejectionReason.SeatNotHuman)]
    [InlineData("HH", "claimTakenSeat", RejectionReason.SeatTaken)]
    [InlineData("HH", "claimSecondSeat", RejectionReason.AlreadySeated)]
    [InlineData("HH", "readyWithoutSeat", RejectionReason.NoSeat)]
    [InlineData("HH", "readyForOtherTurn", RejectionReason.StaleTurn)]
    [InlineData("HH", "orderForOtherSeatsUnit", RejectionReason.InvalidOrders)]
    public async Task RejectsEachMistakeWithItsReason(string seatCode, string mistake, RejectionReason expected)
    {
        await using var harness = new SessionTestHarness(maps.Map, seatCode);
        TestClient holder = await harness.ConnectSeatedClientAsync(1);
        TestClient sender = await harness.ConnectClientAsync();
        await holder.WaitForViewAsync(_ => true);

        foreach (ClientMessage request in RequestsFor(mistake))
        {
            await sender.SendAsync(request);
        }

        RequestRejected rejection = await sender.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(expected, rejection.Reason);
    }

    /// <summary>A bad move and two moves for one unit each refuse the whole Ready.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a human's plan is refused as a whole with the reason, and that a refusal changes nothing, so the player can fix the plan.</para>
    /// <para>When to use: Run it after a change to requests or rejections.</para>
    /// <para>Expected outcome: Both Readies are rejected as invalid orders, the duplicate with its own text, and a later client sees turn 1 with seat1 still Planning. A corrected Ready is then accepted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task BadMovesRefuseTheWholeReadyAndChangeNothing()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        MatchView opening = (await first.WaitForViewAsync(_ => true)).View;
        UnitMove good = TestPlans.FirstMove(opening, maps.Map);
        UnitMove tooFar = good with { To = maps.Map.Hexes.Keys.First(cell => HexLines.Distance(opening.Own.Units.First(unit => unit.Id == good.Unit).Cell, cell) is > 3) };

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [good, tooFar] }));
        RequestRejected badMove = await first.WaitForAsync<RequestRejected>(_ => true);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [good, good] }));
        RequestRejected twice = await first.WaitForAsync<RequestRejected>(_ => true);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        SeatViewUpdate view = await second.WaitForViewAsync(_ => true);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [good] }));
        SeatViewUpdate ready = await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);

        Assert.Equal((RejectionReason.InvalidOrders, RejectionReason.InvalidOrders), (badMove.Reason, twice.Reason));
        Assert.StartsWith("Duplicate order for", twice.Detail, StringComparison.Ordinal);
        Assert.Equal((1, SeatPhase.Planning), (view.View.TurnNumber, SessionTestHarness.PhaseOf(view, 1)));
        Assert.Equal(1, ready.View.TurnNumber);
    }

    /// <summary>A Ready that was refused leaves an earlier Ready in place.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the commitment of a seat changes only when a new Ready is accepted.</para>
    /// <para>When to use: Run it after a change to requests or rejections.</para>
    /// <para>Expected outcome: The seat stays Ready after a second Ready with a duplicate move is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task RefusedReadyKeepsTheEarlierOne()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        UnitMove good = TestPlans.FirstMove((await first.WaitForViewAsync(_ => true)).View, maps.Map);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [good] }));
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { Moves = [good, good] }));
        await first.WaitForAsync<RequestRejected>(_ => true);
        await second.SendAsync(new ClaimSeatRequest(new SeatId(2)));
        await second.WaitForAsync<RequestRejected>(_ => true);
        SeatViewUpdate latest = second.Received.OfType<SeatViewUpdate>().Last();

        Assert.Equal(SeatPhase.Ready, SessionTestHarness.PhaseOf(latest, 1));
        Assert.Equal(1, latest.View.TurnNumber);
    }

    /// <summary>Lists the requests that make one mistake, in the order they are sent.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each case its setup, such as claiming a seat first, and then the mistake itself.</para>
    /// <para>When to use: Called by the rejection test.</para>
    /// <para>Expected outcome: Exactly one of the requests is rejected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mistake">Which mistake to make.</param>
    private ClientMessage[] RequestsFor(string mistake) => mistake switch
    {
        "claimMissingSeat" => [new ClaimSeatRequest(new SeatId(3))],
        "claimAiSeat" => [new ClaimSeatRequest(new SeatId(2))],
        "claimTakenSeat" => [new ClaimSeatRequest(new SeatId(1))],
        "claimSecondSeat" => [new ClaimSeatRequest(new SeatId(2)), new ClaimSeatRequest(new SeatId(2))],
        "readyWithoutSeat" => [new ReadyRequest(1, OrderSet.Empty)],
        "readyForOtherTurn" => [new ClaimSeatRequest(new SeatId(2)), new ReadyRequest(5, OrderSet.Empty)],
        _ => [new ClaimSeatRequest(new SeatId(2)), new ReadyRequest(1, OrderSet.Empty with { Moves = [new UnitMove(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1), maps.Map.Hexes.Keys.First())] })],
    };
}
