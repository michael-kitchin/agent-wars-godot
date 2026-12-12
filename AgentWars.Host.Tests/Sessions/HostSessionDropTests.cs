using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests clients that leave, come back, or stop reading.</summary>
/// <remarks>
/// <para>Purpose: Proves a vacant seat does not hold up a turn, a drop after Ready still counts, a seat can be reclaimed, and a stuck client cannot stall the others.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionDropTests
{
    /// <summary>A client drops, the other player goes on, and a new client claims the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a dropped seat is vacant at once, does not hold up the turn, and can be reclaimed.</para>
    /// <para>When to use: Runs once.</para>
    /// <para>Expected outcome: Seat1 shows Vacant, turn 2 comes, and the new client gets turn 2 with seat1 Planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task DroppedSeatGoesVacantAndCanBeReclaimed()
    {
        await using var harness = new SessionTestHarness("HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await second.WaitForViewAsync(update => update.Seats.Length == 2 && update.View.TurnNumber == 1);

        await first.DisposeAsync();
        await second.WaitForViewAsync(update => Phase(update, 1) == SeatPhase.Vacant);
        await second.SendAsync(new ReadyRequest(1, []));
        await second.WaitForViewAsync(update => update.View.TurnNumber == 2);
        TestClient replacement = await harness.ConnectSeatedClientAsync(1);
        SeatViewUpdate view = await replacement.WaitForViewAsync(_ => true);

        Assert.Equal((2, SeatPhase.Planning), (view.View.TurnNumber, Phase(view, 1)));
    }

    /// <summary>A client readies with a move and then drops.</summary>
    /// <remarks>
    /// <para>Purpose: Proves orders committed before a disconnect still count for that turn.</para>
    /// <para>When to use: Runs once.</para>
    /// <para>Expected outcome: After a one-turn match the first seat's unit stands on cell 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task OrdersCommittedBeforeADropStillCount()
    {
        // Seed 1 rolls a 4 first, so the move is not stopped by a storm.
        await using var harness = new SessionTestHarness("HH", turnLimit: 1, seed: 1);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(_ => true);

        await first.SendAsync(new ReadyRequest(1, [new MoveOrder("seat1-unit3", 4)]));
        await second.WaitForViewAsync(update => Phase(update, 1) == SeatPhase.Ready);
        await first.DisposeAsync();
        await second.WaitForViewAsync(update => Phase(update, 1) == SeatPhase.Vacant);
        await second.SendAsync(new ReadyRequest(1, []));
        GameState final = await harness.Running;

        Assert.Equal(4, final.Units.Single(unit => unit.Id == "seat1-unit3").Cell);
    }

    /// <summary>A seat that had committed is reclaimed while the other human still plans.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the new client can finish the match even though the old orders still counted.</para>
    /// <para>When to use: Runs once.</para>
    /// <para>Expected outcome: The new player and the other human both end on turn 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ReclaimedSeatThatHadCommittedFinishesTheMatch()
    {
        await using var harness = new SessionTestHarness("HH", turnLimit: 3);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(_ => true);
        await first.SendAsync(new ReadyRequest(1, [new MoveOrder("seat1-unit3", 4)]));
        await second.WaitForViewAsync(update => Phase(update, 1) == SeatPhase.Ready);
        await first.DisposeAsync();
        await second.WaitForViewAsync(update => Phase(update, 1) == SeatPhase.Vacant);

        Task<SeatView> replacement = harness.PlayAsync(1);
        await second.WaitForViewAsync(update => Phase(update, 1) != SeatPhase.Vacant);
        MatchEnded secondEnded = await second.PlayToEndAsync();
        SeatView replacementFinal = await replacement;

        Assert.Equal((4, 4), (secondEnded.FinalView.TurnNumber, replacementFinal.TurnNumber));
    }

    /// <summary>A client that stops reading and floods claims is cut off.</summary>
    /// <remarks>
    /// <para>Purpose: Proves one stuck client cannot stall the match for the others.</para>
    /// <para>When to use: Runs once.</para>
    /// <para>Expected outcome: The stuck transport is disposed and the other player finishes the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ClientThatStopsReadingIsCutOff()
    {
        await using var harness = new SessionTestHarness("HH", turnLimit: 3);
        var stuck = new StuckTransport(new SeatId(1));
        await harness.Session.AttachAsync(stuck, harness.Token);

        SeatView final = await harness.PlayAsync(2);
        await stuck.Disposed.WaitAsync(harness.Token);

        Assert.Equal(4, final.TurnNumber);
    }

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
