using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks when a player's messages written in a battle go out.</summary>
/// <remarks>
/// <para>Purpose: Proves that a human party's draft goes out with the next beat, marked with the battle and the beat, and that a human who is not a party keeps their draft until the turn resolves.</para>
/// <para>When to use: Run by the test runner, after a change to the delivery of drafts or to the beat loop.</para>
/// <para>Expected outcome: Every case passes. Each wait is for a condition and not for a duration.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BeatMessageDeliveryTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A party's draft goes out at the beat with its mark, and the draft of a human outside the battle waits.</summary>
    [Fact]
    public async Task APartysDraftGoesOutWithTheNextBeatAndAnOutsidersWaits()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, 20, HumanBattles.Every), 1, 2));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient outsider = await harness.ConnectSeatedClientAsync(3);
        await outsider.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await first.WaitForAsync<BattleOfferUpdate>(_ => true);
        await first.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        await first.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);

        await first.SendAsync(new StageMessageRequest(harness.Match.State.TurnNumber, new SeatId(2), "In the battle."));
        await outsider.SendAsync(new StageMessageRequest(harness.Match.State.TurnNumber, new SeatId(1), "From outside."));
        await first.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await first.WaitForAsync<RequestRejected>(rejection => rejection.Reason == RejectionReason.AlreadySeated || rejection.Reason == RejectionReason.SeatTaken);
        Assert.DoesNotContain(first.Received.OfType<RequestRejected>(), rejection => rejection.Reason is RejectionReason.SeatReady or RejectionReason.StaleTurn);
        await outsider.SendAsync(new ClaimSeatRequest(new SeatId(3)));
        await outsider.WaitForAsync<RequestRejected>(rejection => rejection.Reason == RejectionReason.AlreadySeated || rejection.Reason == RejectionReason.SeatTaken);
        Assert.Contains(harness.Match.State.Diplomacy.Drafts, draft => draft.From == new SeatId(1));
        Assert.Contains(harness.Match.State.Diplomacy.Drafts, draft => draft.From == new SeatId(3));
        Assert.DoesNotContain(harness.Match.State.Diplomacy.Messages, message => message.Battle is not null);
        await second.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await first.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await harness.WaitUntilAsync(() => harness.Match.State.Diplomacy.Messages.Any(message => message.Text == "In the battle."));

        AgentWars.Core.Diplomacy.SideMessage sent = harness.Match.State.Diplomacy.Messages.Single(message => message.Text == "In the battle.");
        Assert.Equal((1, true), (sent.Beat, sent.Battle is not null));
        Assert.DoesNotContain(harness.Match.State.Diplomacy.Drafts, draft => draft.From == new SeatId(1));
        Assert.Contains(harness.Match.State.Diplomacy.Drafts, draft => draft.From == new SeatId(3));
        Assert.DoesNotContain(harness.Match.State.Diplomacy.Messages, message => message.Text == "From outside.");
    }

    /// <summary>While the battle offers are open, a Ready seat that fights no battle still may not write.</summary>
    [Fact]
    public async Task AReadySeatOutsideAnyBattleMayNotWriteWhileOffersAreOpen()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, 20, HumanBattles.Every), 1, 2));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient outsider = await harness.ConnectSeatedClientAsync(3);
        await outsider.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForAsync<BattleOfferUpdate>(_ => true);

        await outsider.SendAsync(new StageMessageRequest(harness.Match.State.TurnNumber, new SeatId(1), "From outside."));

        await outsider.WaitForAsync<RequestRejected>(rejection => rejection.Reason == RejectionReason.SeatReady);
        Assert.DoesNotContain(harness.Match.State.Diplomacy.Drafts, draft => draft.From == new SeatId(3));
    }
}
