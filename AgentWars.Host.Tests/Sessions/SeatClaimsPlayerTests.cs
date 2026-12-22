using AgentWars.Core.Seats;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks the seats that a session keeps for the players who signed in.</summary>
/// <remarks>
/// <para>Purpose: Proves that a player who takes a seat gets a token for it, that nobody else can take it while it is kept, that a returning player holds it again at once and without a drop, that the host can open it or remove its player, and that nothing about a player or a token reaches another client.</para>
/// <para>When to use: Runs with the host tests. Players attach over the in-process transport with an ID from the register, as the gate does.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class SeatClaimsPlayerTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A player who takes an open seat keeps it and gets a token, which nobody else gets.</summary>
    [Fact]
    public async Task ThePlayerWhoTakesASeatKeepsItAndGetsATokenAlone()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        PlayerLink first = await PlayerLink.ConnectAsync(harness, "Halyard");
        PlayerLink second = await PlayerLink.ConnectAsync(harness, "Keel");

        await first.ClaimAsync(1);
        await second.ClaimAsync(2);

        // The token is sent before the view that answers the claim, so it has arrived.
        SeatToken token = first.Client.Received.OfType<SeatToken>().Single();
        Assert.Equal((new SeatId(1), 32), (token.Seat, token.Token.Length));
        Assert.Equal(first.PlayerId, harness.Session.Players.HolderOf(new SeatId(1)));
        Assert.Equal(token.Token, harness.Session.Players.TokenOf(first.PlayerId));
        SeatToken other = second.Client.Received.OfType<SeatToken>().Single();
        Assert.Equal(new SeatId(2), other.Seat);
        Assert.NotEqual(token.Token, other.Token);
    }

    /// <summary>A seat that its player left stays theirs, and another player is refused it.</summary>
    [Fact]
    public async Task ASeatOfAnAwayPlayerIsKeptAgainstOthers()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        PlayerLink first = await PlayerLink.ConnectAsync(harness, "Halyard");
        PlayerLink second = await PlayerLink.ConnectAsync(harness, "Keel");
        await first.ClaimAsync(1);
        await second.ClaimAsync(2);
        await first.Client.DisposeAsync();
        await second.Client.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);

        PlayerLink third = await PlayerLink.ConnectAsync(harness, "Mast");
        await third.Client.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        RequestRejected refused = await third.Client.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.SeatKept, refused.Reason);
        Assert.Equal(first.PlayerId, harness.Session.Players.HolderOf(new SeatId(1)));
    }

    /// <summary>A returning player holds their seat again with no claim, and the seat is Planning and not Vacant.</summary>
    [Fact]
    public async Task AReturningPlayerHoldsTheSeatAgainWithoutAClaim()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        PlayerLink first = await PlayerLink.ConnectAsync(harness, "Halyard");
        PlayerLink other = await PlayerLink.ConnectAsync(harness, "Keel");
        await first.ClaimAsync(1);
        await other.ClaimAsync(2);
        await first.Client.DisposeAsync();
        await other.Client.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);

        PlayerLink back = await PlayerLink.RejoinAsync(harness, first.PlayerId);
        SeatViewUpdate view = await back.Client.WaitForViewAsync(_ => true);

        Assert.Equal(new SeatId(1), view.View.Seat);
        Assert.Equal(SeatPhase.Planning, SessionTestHarness.PhaseOf(view, 1));
        await other.Client.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Planning);
        Assert.Empty(back.Client.Received.OfType<SeatToken>());
    }

    /// <summary>A connection that the host still counts is replaced by the new one with no drop that anyone sees.</summary>
    [Fact]
    public async Task AHalfOpenConnectionIsReplacedWithNoDropSeenByAnyone()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        PlayerLink first = await PlayerLink.ConnectAsync(harness, "Halyard");
        PlayerLink other = await PlayerLink.ConnectAsync(harness, "Keel");
        await first.ClaimAsync(1);
        await other.ClaimAsync(2);

        PlayerLink back = await PlayerLink.RejoinAsync(harness, first.PlayerId);
        SeatViewUpdate view = await back.Client.WaitForViewAsync(_ => true);
        await first.Client.Closed;
        // The old connection's end is handled in the loop. A request that is answered after it proves that it was handled.
        await other.Client.SendAsync(new ClaimSeatRequest(new SeatId(2)));
        await other.Client.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(new SeatId(1), view.View.Seat);
        Assert.DoesNotContain(other.Client.Received.OfType<SeatViewUpdate>(), update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);
        Assert.Equal(harness.Session.Players.Players().Single(player => player.Id == first.PlayerId).Seat, new SeatId(1));
        Assert.True(harness.Session.Players.Players().Single(player => player.Id == first.PlayerId).Connected);
    }

    /// <summary>The seat that a rejoining player keeps is only ever sent to that player.</summary>
    [Fact]
    public async Task TwoSeatsNeverGetEachOthersViewAcrossARejoin()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        PlayerLink first = await PlayerLink.ConnectAsync(harness, "Halyard");
        PlayerLink other = await PlayerLink.ConnectAsync(harness, "Keel");
        await first.ClaimAsync(1);
        await other.ClaimAsync(2);
        PlayerLink back = await PlayerLink.RejoinAsync(harness, first.PlayerId);
        await back.Client.WaitForViewAsync(_ => true);
        await first.Client.Closed;
        await other.Client.WaitForViewAsync(update => update.View.TurnNumber == 1);

        Assert.All(back.Client.Received.OfType<SeatViewUpdate>(), update => Assert.Equal(new SeatId(1), update.View.Seat));
        Assert.All(other.Client.Received.OfType<SeatViewUpdate>(), update => Assert.Equal(new SeatId(2), update.View.Seat));
        Assert.DoesNotContain(other.Client.Received.OfType<SeatToken>(), token => token.Seat != new SeatId(2));
    }

    /// <summary>A client of this process, with no sign-in, claims as it always did and gets no token.</summary>
    [Fact]
    public async Task AClientOfThisProcessGetsNoToken()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient local = await harness.ConnectLocalClientAsync();

        await local.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await local.WaitForViewAsync(update => update.View.Seat == new SeatId(1));

        Assert.Empty(local.Received.OfType<SeatToken>());
        Assert.Null(harness.Session.Players.HolderOf(new SeatId(1)));
    }

    /// <summary>The host opens the seat of a player who is away, and the old token fails.</summary>
    [Fact]
    public async Task AReleasedSeatCanBeTakenByAnotherPlayerAndTheOldTokenFails()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", hostSeat: 1);
        TestClient host = await harness.ConnectLocalClientAsync();
        await host.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        PlayerLink away = await PlayerLink.ConnectAsync(harness, "Halyard");
        await away.ClaimAsync(2);
        await away.Client.DisposeAsync();
        await host.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Vacant);

        await host.SendAsync(new ReleaseSeatRequest(new SeatId(2)));
        PlayerLink newcomer = await PlayerLink.ConnectAsync(harness, "Keel");
        SeatViewUpdate taken = await newcomer.ClaimAsync(2);

        Assert.Equal(new SeatId(2), taken.View.Seat);
        Assert.Null(harness.Session.Players.TokenOf(away.PlayerId));
        Assert.Null(harness.Session.Players.TryRejoin(away.PlayerId));
        Assert.Equal(newcomer.PlayerId, harness.Session.Players.HolderOf(new SeatId(2)));
    }

    /// <summary>A seat whose player is connected cannot be released, and only the host may ask.</summary>
    [Fact]
    public async Task AConnectedPlayerCannotBeReleasedAndOnlyTheHostMayAsk()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", hostSeat: 1);
        TestClient host = await harness.ConnectLocalClientAsync();
        await host.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        PlayerLink player = await PlayerLink.ConnectAsync(harness, "Halyard");
        PlayerLink third = await PlayerLink.ConnectAsync(harness, "Keel");
        await player.ClaimAsync(2);
        await third.ClaimAsync(3);

        await host.SendAsync(new ReleaseSeatRequest(new SeatId(2)));
        RequestRejected connected = await host.WaitForAsync<RequestRejected>(_ => true);
        await third.Client.SendAsync(new ReleaseSeatRequest(new SeatId(2)));
        RequestRejected notHost = await third.Client.WaitForAsync<RequestRejected>(_ => true);
        await third.Client.SendAsync(new RemovePlayerRequest(new SeatId(2)));
        RequestRejected notHostEither = await third.Client.WaitForAsync<RequestRejected>(rejected => !ReferenceEquals(rejected, notHost));

        Assert.Equal((RejectionReason.PlayerConnected, RejectionReason.NotHostSeat, RejectionReason.NotHostSeat), (connected.Reason, notHost.Reason, notHostEither.Reason));
        Assert.Equal(player.PlayerId, harness.Session.Players.HolderOf(new SeatId(2)));
    }

    /// <summary>Removing a connected player closes their connection and ends their token, and the player is forgotten.</summary>
    [Fact]
    public async Task RemovingAConnectedPlayerClosesTheConnectionAndOpensTheSeat()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", hostSeat: 1);
        TestClient host = await harness.ConnectLocalClientAsync();
        await host.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        PlayerLink removed = await PlayerLink.ConnectAsync(harness, "Halyard");
        await removed.ClaimAsync(2);

        await host.SendAsync(new RemovePlayerRequest(new SeatId(2)));
        await removed.Client.Closed;
        await host.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Vacant);

        await harness.WaitUntilAsync(() => harness.Session.Players.Players().All(player => player.Id != removed.PlayerId));
        Assert.Null(harness.Session.Players.HolderOf(new SeatId(2)));
        PlayerLink again = await PlayerLink.ConnectAsync(harness, "Halyard");
        Assert.Equal(new SeatId(2), (await again.ClaimAsync(2)).View.Seat);
    }

    /// <summary>Removing a player who is away forgets them at once.</summary>
    [Fact]
    public async Task RemovingAnAwayPlayerForgetsThem()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", hostSeat: 1);
        TestClient host = await harness.ConnectLocalClientAsync();
        await host.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        PlayerLink away = await PlayerLink.ConnectAsync(harness, "Halyard");
        await away.ClaimAsync(2);
        await away.Client.DisposeAsync();
        await host.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Vacant);

        await host.SendAsync(new RemovePlayerRequest(new SeatId(2)));
        await harness.WaitUntilAsync(() => harness.Session.Players.HolderOf(new SeatId(2)) is null);

        Assert.DoesNotContain(harness.Session.Players.Players(), player => player.Id == away.PlayerId);
    }

    /// <summary>The host's own seat cannot be removed, and a seat with no player has none to release.</summary>
    [Fact]
    public async Task TheHostSeatCannotBeRemovedAndASeatWithoutAPlayerHasNoneToRelease()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", hostSeat: 1);
        TestClient host = await harness.ConnectLocalClientAsync();
        await host.SendAsync(new ClaimSeatRequest(new SeatId(1)));

        await host.SendAsync(new RemovePlayerRequest(new SeatId(1)));
        RequestRejected own = await host.WaitForAsync<RequestRejected>(_ => true);
        await host.SendAsync(new ReleaseSeatRequest(new SeatId(2)));
        RequestRejected none = await host.WaitForAsync<RequestRejected>(rejected => !ReferenceEquals(rejected, own));

        Assert.Equal((RejectionReason.HostSeatKept, RejectionReason.NoSuchPlayer), (own.Reason, none.Reason));
    }

    /// <summary>A release or removal does not mention a player's ID or token to any client.</summary>
    [Fact]
    public async Task NoMessageCarriesAPlayerIdOrToken()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH", hostSeat: 1);
        TestClient host = await harness.ConnectLocalClientAsync();
        await host.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        PlayerLink player = await PlayerLink.ConnectAsync(harness, "Halyard");
        await player.ClaimAsync(2);
        byte[] token = harness.Session.Players.TokenOf(player.PlayerId)!;
        await host.SendAsync(new RemovePlayerRequest(new SeatId(2)));
        await host.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Vacant);

        string everything = string.Concat(host.Received.ToArray().Select(message => System.Text.Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(message))));
        Assert.DoesNotContain(player.PlayerId, everything, StringComparison.Ordinal);
        Assert.DoesNotContain(Convert.ToBase64String(token), everything, StringComparison.Ordinal);
    }
}
