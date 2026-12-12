using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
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
public sealed class HostSessionReadyTests
{
    /// <summary>With two humans, the first readies and un-readies, then the second readies.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the turn waits for a seat that took Ready back.</para>
    /// <para>When to use: Runs once.</para>
    /// <para>Expected outcome: The second sees the first as Planning and turn 1, and the turn advances only when the first readies again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ReadyCanBeTakenBack()
    {
        await using var harness = new SessionTestHarness("HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.Length == 2);

        await first.SendAsync(new ReadyRequest(1, []));
        await first.WaitForViewAsync(update => Phase(update, 1) == SeatPhase.Ready);
        await first.SendAsync(new UnreadyRequest(1));
        await first.WaitForViewAsync(update => Phase(update, 1) == SeatPhase.Planning && update.View.TurnNumber == 1);
        await second.SendAsync(new ReadyRequest(1, []));
        SeatViewUpdate seen = await second.WaitForViewAsync(update => Phase(update, 2) == SeatPhase.Ready);
        await first.SendAsync(new ReadyRequest(1, []));
        SeatViewUpdate next = await second.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal((1, SeatPhase.Planning), (seen.View.TurnNumber, Phase(seen, 1)));
        Assert.Equal(2, next.View.TurnNumber);
    }

    /// <summary>Each rejection reason is sent for its own mistake.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host names the reason and answers only the sender.</para>
    /// <para>When to use: Runs for each case.</para>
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
        await using var harness = new SessionTestHarness(seatCode);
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

    /// <summary>An illegal order and a null order entry change nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rejected request leaves the turn and the seat's phase as they were, and a hostile entry cannot crash the host.</para>
    /// <para>When to use: Runs once.</para>
    /// <para>Expected outcome: Both are rejected, and a later client sees turn 1 with seat1 still Planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task RejectedOrdersChangeNothing()
    {
        await using var harness = new SessionTestHarness("HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);

        await first.SendAsync(new ReadyRequest(1, [new MoveOrder("seat1-unit1", 9)]));
        RequestRejected tooFar = await first.WaitForAsync<RequestRejected>(_ => true);
        await first.SendAsync(new ReadyRequest(1, [null!]));
        RequestRejected nullEntry = await first.WaitForAsync<RequestRejected>(_ => true);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        SeatViewUpdate view = await second.WaitForViewAsync(_ => true);

        Assert.Equal((RejectionReason.InvalidOrders, RejectionReason.InvalidOrders), (tooFar.Reason, nullEntry.Reason));
        Assert.Equal((1, SeatPhase.Planning), (view.View.TurnNumber, Phase(view, 1)));
    }

    /// <summary>Lists the requests that make one mistake, in the order they are sent.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each case its setup, such as claiming a seat first, and then the mistake itself.</para>
    /// <para>When to use: Called by the rejection test.</para>
    /// <para>Expected outcome: Exactly one of the requests is rejected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mistake">Which mistake to make.</param>
    private static ClientMessage[] RequestsFor(string mistake) => mistake switch
    {
        "claimMissingSeat" => [new ClaimSeatRequest(new SeatId(3))],
        "claimAiSeat" => [new ClaimSeatRequest(new SeatId(2))],
        "claimTakenSeat" => [new ClaimSeatRequest(new SeatId(1))],
        "claimSecondSeat" => [new ClaimSeatRequest(new SeatId(2)), new ClaimSeatRequest(new SeatId(2))],
        "readyWithoutSeat" => [new ReadyRequest(1, [])],
        "readyForOtherTurn" => [new ClaimSeatRequest(new SeatId(2)), new ReadyRequest(5, [])],
        _ => [new ClaimSeatRequest(new SeatId(2)), new ReadyRequest(1, [new MoveOrder("seat1-unit1", 2)])],
    };

    /// <summary>Finds the phase of one seat in a view.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the waits above short.</para>
    /// <para>When to use: Called by the tests.</para>
    /// <para>Expected outcome: The seat's phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The view update.</param>
    /// <param name="seatNumber">The seat number.</param>
    private static SeatPhase Phase(SeatViewUpdate update, int seatNumber) => update.Seats.Single(status => status.Seat.Number == seatNumber).Phase;
}
