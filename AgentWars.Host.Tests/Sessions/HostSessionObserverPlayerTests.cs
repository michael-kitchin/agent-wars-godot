using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks who may watch a match that people join over the network, and whose request for the next turn counts.</summary>
/// <remarks>
/// <para>Purpose: Proves that a player who holds no seat cannot observe, that a knocked-out player who holds a seat can, and that on a dedicated host only the watcher with control has to ask for the turn.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class HostSessionObserverPlayerTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A player with no seat cannot read every side, but a client of this process with none still can.</summary>
    [Fact]
    public async Task APlayerWithoutASeatCannotObserve()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3, waitsForObserver: true);
        PlayerLink stranger = await PlayerLink.ConnectAsync(harness, "Stranger");
        TestClient local = await harness.ConnectLocalClientAsync();

        await stranger.Client.SendAsync(new ObserveRequest(null));
        RequestRejected refused = await stranger.Client.WaitForAsync<RequestRejected>(_ => true);
        await local.SendAsync(new ObserveRequest(null));
        await local.WaitForAsync<ObserverViewUpdate>(_ => true);

        Assert.Equal(RejectionReason.ObserveRefused, refused.Reason);
        Assert.Empty(stranger.Client.Received.OfType<ObserverViewUpdate>());
    }

    /// <summary>A player who holds a seat that was knocked out can observe.</summary>
    [Fact]
    public async Task AKnockedOutPlayerWhoHoldsASeatCanObserve()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 3, waitsForObserver: true, prepare: state => KnockOut(state, 1));
        PlayerLink player = await PlayerLink.ConnectAsync(harness, "Halyard");
        await player.ClaimAsync(1);

        await player.Client.SendAsync(new ObserveRequest(null));

        await player.Client.WaitForAsync<ObserverViewUpdate>(_ => true);
    }

    /// <summary>On a dedicated host the watcher with control alone moves the match on, and another watcher's ask changes nothing.</summary>
    [Fact]
    public async Task OnlyTheWatcherWithControlHasToAsk()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3, waitsForObserver: true, prepare: state => KnockOut(KnockOut(state, 1), 2), configure: options => options with { Dedicated = true });
        PlayerLink first = await PlayerLink.ConnectAsync(harness, "Halyard");
        PlayerLink second = await PlayerLink.ConnectAsync(harness, "Keel");
        await first.ClaimAsync(1);
        await second.ClaimAsync(2);
        await first.Client.SendAsync(new ObserveRequest(null));
        await first.Client.WaitForAsync<ObserverViewUpdate>(_ => true);
        await second.Client.SendAsync(new ObserveRequest(null));
        await second.Client.WaitForAsync<ObserverViewUpdate>(_ => true);

        await second.Client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        // The loop reads requests one at a time, so the answer to a later request proves that the Ready was handled.
        await second.Client.SendAsync(new StageMessageRequest(1, null, "Hello."));
        await second.Client.WaitForAsync<RequestRejected>(_ => true);
        Assert.DoesNotContain(second.Client.Received.OfType<ObserverViewUpdate>(), update => update.View.TurnNumber > 1);

        await first.Client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.Client.WaitForAsync<ObserverViewUpdate>(update => update.View.TurnNumber == 2);
    }

    /// <summary>Knocks a seat out of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a human who can only watch.</para>
    /// <para>When to use: As a prepare step of a harness.</para>
    /// <para>Expected outcome: The seat is out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seatNumber">The seat.</param>
    private static MatchState KnockOut(MatchState state, int seatNumber) =>
        KnockoutConsequences.Apply(state.WithSeat(new SeatId(seatNumber), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(seatNumber));
}
