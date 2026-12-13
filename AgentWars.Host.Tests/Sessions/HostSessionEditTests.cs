using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the edit request of a human seat.</summary>
/// <remarks>
/// <para>Purpose: Proves an edit is answered to its own seat, refused with a reason when the rules or the turn say so, and refused while the seat is Ready.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionEditTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>An edit changes the sender's view and sends nobody else anything.</summary>
    /// <remarks>
    /// <para>Purpose: Proves an edit that other seats cannot see does not tell them that it happened.</para>
    /// <para>When to use: Run it after a change to how edits are answered.</para>
    /// <para>Expected outcome: The sender's view holds the new standing order, and the other seat receives nothing between two barrier rejections.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EditIsAnsweredToItsOwnSeatOnly()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        MatchView opening = (await first.WaitForViewAsync(_ => true)).View;
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Planning && SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Planning);
        await BarrierAsync(second);
        int before = second.Received.Count;

        await first.SendAsync(new EditRequest(1, MarchEdit(opening)));
        SeatViewUpdate answer = await first.WaitForViewAsync(update => update.View.Own.StandingOrders.Length == 1);
        await BarrierAsync(second);

        Assert.Single(answer.View.Own.StandingOrders);
        Assert.IsType<RequestRejected>(Assert.Single(second.Received.Skip(before)));
    }

    /// <summary>The rules' refusal comes back as the reason and changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a refused edit leaves the plan as it was and tells the player why.</para>
    /// <para>When to use: Run it after a change to how edits are refused.</para>
    /// <para>Expected outcome: A rejection with the invalid-edit reason and a text, and a later view with no standing order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task RefusedEditExplainsAndChangesNothing()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        MatchView opening = (await first.WaitForViewAsync(_ => true)).View;

        await first.SendAsync(new EditRequest(1, new CancelOrderEdit(opening.Own.Units[0].Id)));
        RequestRejected refusal = await first.WaitForAsync<RequestRejected>(_ => true);
        await first.SendAsync(new EditRequest(1, MarchEdit(opening)));
        SeatViewUpdate after = await first.WaitForViewAsync(update => update.View.Own.StandingOrders.Length == 1);

        Assert.Equal(RejectionReason.InvalidEdit, refusal.Reason);
        Assert.False(string.IsNullOrWhiteSpace(refusal.Detail));
        Assert.Equal(1, after.View.TurnNumber);
    }

    /// <summary>A Ready seat cannot edit until it takes Ready back.</summary>
    /// <remarks>
    /// <para>Purpose: Proves Ready commits a plan, and that withdrawing it opens the plan again.</para>
    /// <para>When to use: Run it after a change to Ready or to edits.</para>
    /// <para>Expected outcome: The edit while Ready is rejected as seat-ready, and the same edit after un-Ready succeeds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EditWhileReadyIsRefusedUntilReadyIsTakenBack()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        MatchView opening = (await first.WaitForViewAsync(_ => true)).View;
        await first.SendAsync(new ReadyRequest(1, []));
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);

        await first.SendAsync(new EditRequest(1, MarchEdit(opening)));
        RequestRejected refused = await first.WaitForAsync<RequestRejected>(_ => true);
        await first.SendAsync(new UnreadyRequest(1));
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Planning);
        await first.SendAsync(new EditRequest(1, MarchEdit(opening)));
        SeatViewUpdate accepted = await first.WaitForViewAsync(update => update.View.Own.StandingOrders.Length == 1);

        Assert.Equal(RejectionReason.SeatReady, refused.Reason);
        Assert.Single(accepted.View.Own.StandingOrders);
    }

    /// <summary>An edit for another turn is a stale turn.</summary>
    /// <remarks>
    /// <para>Purpose: Proves an edit made for a turn that has passed, or has not come, never changes the current plan.</para>
    /// <para>When to use: Run it after a change to edits.</para>
    /// <para>Expected outcome: A rejection with the stale-turn reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EditForAnotherTurnIsStale()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        MatchView opening = (await first.WaitForViewAsync(_ => true)).View;

        await first.SendAsync(new EditRequest(7, MarchEdit(opening)));
        RequestRejected refused = await first.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.StaleTurn, refused.Reason);
    }

    /// <summary>A queue edit that applies in part gives the reason and then the new queue.</summary>
    /// <remarks>
    /// <para>Purpose: The rules keep the entries that fit, so a rejection alone would leave the client with a queue it no longer has.</para>
    /// <para>When to use: Run it after a change to how edits are answered.</para>
    /// <para>Expected outcome: A rejection for the ship, and after it a view whose queue holds the infantry only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task PartlyAppliedQueueEditIsExplainedAndShown()
    {
        HexCell hex = default;
        await using var harness = new SessionTestHarness(maps.Map, "HH", prepare: state =>
        {
            hex = state.Control.First(pair => pair.Value == Owner.Of(new SeatId(1)) && BuildRules.AvailableItems(maps.Map, state, pair.Key, new HashSet<HexCell>()) is var items && items.Contains(QueueItem.Infantry) && !items.Contains(QueueItem.Naval)).Key;
            return state;
        });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);

        await first.SendAsync(new EditRequest(1, new SetQueueEdit(hex, [new QueueEntry(QueueItem.Infantry, 7), new QueueEntry(QueueItem.Naval, 1)])));
        RequestRejected refusal = await first.WaitForAsync<RequestRejected>(_ => true);
        SeatViewUpdate after = await first.WaitForViewAsync(_ => true);

        Assert.Equal(RejectionReason.InvalidEdit, refusal.Reason);
        Assert.Equal([new QueueEntry(QueueItem.Infantry, 7)], after.View.Own.Queues.Single(plan => plan.Cell == hex).Queue);
    }

    /// <summary>Makes an edit that the rules accept on turn 1: a march of the first unit to its first step.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests one edit that succeeds without naming a unit or a hex of the map.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: A standing march order.</para>
    /// </remarks>
    /// <param name="opening">The seat's view of turn 1.</param>
    private AssignOrderEdit MarchEdit(MatchView opening)
    {
        UnitMove move = TestPlans.FirstMove(opening, maps.Map);
        return new AssignOrderEdit(move.Unit, StandingOrderType.March, move.To, null, null, [], null);
    }

    /// <summary>Waits until the host has handled everything the client sent before.</summary>
    /// <remarks>
    /// <para>Purpose: A second claim by a seated client is always rejected, and the host handles requests in order, so the rejection shows that earlier requests are done.</para>
    /// <para>When to use: Before and after the step a test watches.</para>
    /// <para>Expected outcome: The rejection has arrived.</para>
    /// </remarks>
    /// <param name="client">A client that holds a seat.</param>
    private static async Task BarrierAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }
}
