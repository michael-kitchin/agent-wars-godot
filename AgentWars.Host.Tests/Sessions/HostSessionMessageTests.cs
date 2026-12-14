using AgentWars.Core.Diplomacy;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the requests that write and cancel a player's messages.</summary>
/// <remarks>
/// <para>Purpose: Proves that a draft waits for its turn, that it can be replaced and cancelled, that a Ready seat must take Ready back first, that a client can write only for its own seat, that nobody else is told, and that drafts go out with the orders of a seat that was Ready.</para>
/// <para>When to use: Run with the session tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the matches are played on.</param>
public sealed class HostSessionMessageTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Waits until the host has handled everything that the client sent before.</summary>
    /// <remarks>
    /// <para>Purpose: A second claim by a seated client is always rejected, and the host handles requests in order, so the rejection shows that earlier requests are done.</para>
    /// <para>When to use: Before and after the step a test watches.</para>
    /// <para>Expected outcome: The rejection has arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">A client that holds a seat.</param>
    private static async Task BarrierAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await client.WaitForAsync<RequestRejected>(rejection => rejection.Reason == RejectionReason.AlreadySeated || rejection.Reason == RejectionReason.SeatTaken);
    }

    /// <summary>A draft waits for the turn, can be replaced and cancelled, and is refused while the seat is Ready.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the host side of staging, replacing and cancelling a draft, and then delivery when the turn resolves.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Nothing is delivered before the turn resolves. The second draft to the same side replaces the first, a Ready seat is refused, the cancel removes the draft, and the last draft goes out as a message of turn 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ADraftWaitsForTheTurnAndCanBeReplacedAndCancelled()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 1);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        await first.SendAsync(new StageMessageRequest(1, new SeatId(2), "First draft."));
        await first.SendAsync(new StageMessageRequest(1, new SeatId(2), "Second draft."));
        await first.SendAsync(new StageMessageRequest(1, null, "To all."));
        await BarrierAsync(first);
        string[] before = [.. harness.Match.State.Diplomacy.Drafts.Select(draft => draft.Text)];
        int deliveredBefore = harness.Match.State.Diplomacy.Messages.Length;
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);
        await first.SendAsync(new StageMessageRequest(1, new SeatId(3), "Too late."));
        RequestRejected refused = await first.WaitForAsync<RequestRejected>(rejection => rejection.Reason == RejectionReason.SeatReady);
        await first.SendAsync(new UnreadyRequest(1));
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Planning);
        await first.SendAsync(new CancelMessageRequest(1, null));
        await first.SendAsync(new CancelMessageRequest(1, new SeatId(3)));
        await BarrierAsync(first);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        MatchState final = await harness.Running;

        Assert.Equal(["Second draft.", "To all."], before.Order(StringComparer.Ordinal));
        Assert.Equal(0, deliveredBefore);
        Assert.Equal(RejectionReason.SeatReady, refused.Reason);
        Assert.Equal(["Second draft."], final.Diplomacy.Messages.Select(message => message.Text));
        Assert.Equal((new SeatId(1), new SeatId(2), 1), (final.Diplomacy.Messages[0].From, final.Diplomacy.Messages[0].To, final.Diplomacy.Messages[0].TurnNumber));
        Assert.Empty(final.Diplomacy.Drafts);
    }

    /// <summary>A refused draft says why, and the rules of the turn and the seat are checked first.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the refusals: a stale turn, an unknown recipient, the sender as recipient, Public with no other human, and nothing to say.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A stale turn is refused as stale, the others as a message refusal with the frozen text, and a client with no seat is told to claim one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task RefusalsNameTheirReason()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 1);
        TestClient lone = await harness.ConnectClientAsync();
        await lone.SendAsync(new StageMessageRequest(1, new SeatId(2), "Hello."));
        RequestRejected noSeat = await lone.WaitForAsync<RequestRejected>(_ => true);
        TestClient human = await harness.ConnectSeatedClientAsync(1);

        await human.SendAsync(new StageMessageRequest(2, new SeatId(2), "Hello."));
        RequestRejected stale = await human.WaitForAsync<RequestRejected>(_ => true);
        await human.SendAsync(new StageMessageRequest(1, new SeatId(1), "Hello."));
        RequestRejected itself = await human.WaitForAsync<RequestRejected>(_ => true);
        await human.SendAsync(new StageMessageRequest(1, null, "Hello."));
        RequestRejected publicAlone = await human.WaitForAsync<RequestRejected>(_ => true);
        await human.SendAsync(new StageMessageRequest(1, new SeatId(2), "   "));
        RequestRejected empty = await human.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.NoSeat, noSeat.Reason);
        Assert.Equal(RejectionReason.StaleTurn, stale.Reason);
        Assert.Equal((RejectionReason.MessageRefused, HumanDrafts.RecipientGone), (itself.Reason, itself.Detail));
        Assert.Equal((RejectionReason.MessageRefused, HumanDrafts.RecipientGone), (publicAlone.Reason, publicAlone.Detail));
        Assert.Equal((RejectionReason.MessageRefused, HumanDrafts.Empty), (empty.Reason, empty.Detail));
        Assert.Empty(harness.Match.State.Diplomacy.Drafts);
    }

    /// <summary>A client writes only for the seat it holds, and nobody else is told.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the sender is never read from a message, and that a draft is private to its writer.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The second client's draft is from seat 2, and the first client receives no view while it is written and cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AClientWritesOnlyForItsOwnSeatAndNobodyElseIsTold()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.Seats.Length == 3 && SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Planning && SessionTestHarness.PhaseOf(update, 3) == SeatPhase.Ready);
        await BarrierAsync(first);
        int before = first.Received.Count;

        await second.SendAsync(new StageMessageRequest(1, new SeatId(1), "From the second seat."));
        await second.WaitForViewAsync(_ => true);
        await second.SendAsync(new CancelMessageRequest(1, new SeatId(3)));
        await BarrierAsync(first);
        MessageDraft draft = Assert.Single(harness.Match.State.Diplomacy.Drafts);
        await second.SendAsync(new CancelMessageRequest(1, new SeatId(1)));
        await second.WaitForViewAsync(_ => true);
        await BarrierAsync(first);

        Assert.Equal(new SeatId(2), draft.From);
        Assert.Empty(first.Received.Skip(before).OfType<SeatViewUpdate>());
        Assert.Empty(harness.Match.State.Diplomacy.Drafts);
    }

    /// <summary>A player who drops while Ready has the drafts delivered, and one who drops while planning has them kept.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the rules of delivery for a player who left: drafts go out with the orders that were confirmed, and wait when they were not.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The turn resolves with the Ready seat's draft delivered and the planning seat's draft still waiting, also in the match file, and it goes out after that seat comes back and is Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task DraftsOfADroppedPlayerGoOutOnlyIfTheyWereReady()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHHA", turnLimit: 2);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        await first.SendAsync(new StageMessageRequest(1, new SeatId(4), "From one."));
        await second.SendAsync(new StageMessageRequest(1, new SeatId(4), "From two."));
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await third.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);
        await BarrierAsync(first);
        await first.DisposeAsync();
        await third.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);
        await second.DisposeAsync();
        await third.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Vacant);
        await third.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        while (harness.Store.States.Count < 2)
        {
            await Task.Delay(10, harness.Token);
        }

        MatchState resolved = harness.Store.States[1];
        TestClient back = await harness.ConnectSeatedClientAsync(2);
        await back.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await back.SendAsync(new ReadyRequest(2, OrderSet.Empty));
        await third.SendAsync(new ReadyRequest(2, OrderSet.Empty));
        MatchState final = await harness.Running;

        Assert.Equal(["From one."], resolved.Diplomacy.Messages.Select(message => message.Text));
        Assert.Equal(["From two."], resolved.Diplomacy.Drafts.Select(draft => draft.Text));
        Assert.Equal([("From one.", 1), ("From two.", 2)], final.Diplomacy.Messages.Select(message => (message.Text, message.TurnNumber)));
        Assert.Empty(final.Diplomacy.Drafts);
    }
}
