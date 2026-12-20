using AgentWars.Host.Clients;
using AgentWars.Host.Hosting;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests of the lobby that opens for another match over the connections of the last one.</summary>
/// <remarks>
/// <para>Purpose: Proves that New match gathers the same people at the same seats with the same options, that a guest who left is shown as away and can be released, and that a dedicated host offers no New match.</para>
/// <para>When to use: Run them after a change to the hosted game, the next lobby or the lobby's seating.</para>
/// <para>Expected outcome: Every test plays over loopback sockets with TLS and the host player's own client over the in-process transport.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostedGameNewMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Plays one match of a host and a guest to its end.</summary>
    /// <param name="rig">The rig.</param>
    /// <returns>The host's client, the guest's client and the guest's seat token.</returns>
    private static async Task<(TestClient Host, TestClient Guest, SeatToken Token)> PlayOneAsync(HostedGameRig rig)
    {
        rig.Game.BeginLobby(rig.Lobby("HHA"));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        SeatToken token = await guest.WaitForAsync<SeatToken>(_ => true);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);
        return (host, guest, token);
    }

    /// <summary>New match seats the same people at the same seats, with the same options, and the second match plays.</summary>
    [Fact]
    public async Task NewMatchGathersTheSamePeopleAtTheSameSeats()
    {
        await using var rig = new HostedGameRig(maps.Map);
        (TestClient host, TestClient guest, _) = await PlayOneAsync(rig);

        bool opened = await rig.Game.NewMatchAsync(rig.Token);

        Assert.True(opened);
        LobbyStateUpdate forHost = await host.WaitForAsync<LobbyStateUpdate>(state => state.YourSeat == 1);
        LobbyStateUpdate forGuest = await guest.WaitForAsync<LobbyStateUpdate>(state => state.YourSeat == 2);
        Assert.Equal([LobbySeatKind.Human, LobbySeatKind.Human, LobbySeatKind.Ai], forHost.Seats.Select(seat => seat.Kind));
        Assert.Equal(forHost.Seats.Select(seat => seat.HomeId), forGuest.Seats.Select(seat => seat.HomeId));
        Assert.Equal(forHost.Settings, forGuest.Settings);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun again = (await rig.Game.StartMatchAsync(rig.Token))!;
        Assert.Equal(2, (await guest.WaitForAsync<MatchStarting>(_ => true)).Seat);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await again.Running.WaitAsync(rig.Token);
    }

    /// <summary>A guest who left before New match is shown as away at their seat, and the host can release the seat.</summary>
    [Fact]
    public async Task AGuestWhoLeftIsAwayInTheSecondLobbyAndTheSeatCanBeReleased()
    {
        await using var rig = new HostedGameRig(maps.Map);
        (TestClient host, TestClient guest, SeatToken token) = await PlayOneAsync(rig);
        string guestId = rig.TokenOf(2, token).PlayerId;
        await guest.DisposeAsync();
        await rig.WaitUntilAwayAsync(guestId);

        await rig.Game.NewMatchAsync(rig.Token);

        LobbyStateUpdate away = await host.WaitForAsync<LobbyStateUpdate>(state => state.YourSeat == 1 && state.Seats[1].Presence == PlayerPresence.Away);
        Assert.False(away.CanStart);
        await host.SendAsync(new ReleaseSeatRequest(new AgentWars.Core.Seats.SeatId(2)));
        LobbyStateUpdate open = await host.WaitForAsync<LobbyStateUpdate>(state => state.Seats[1].Presence == PlayerPresence.Open);
        Assert.Equal(LobbySeatKind.Human, open.Seats[1].Kind);
    }

    /// <summary>A dedicated host offers no New match, and a game that played nothing offers none either.</summary>
    [Fact]
    public async Task ADedicatedHostAndAGameWithNoMatchOfferNoNewMatch()
    {
        await using var rig = new HostedGameRig(maps.Map);
        Assert.False(await rig.Game.NewMatchAsync(rig.Token));
        rig.Game.BeginLobby(rig.Lobby("HHA", dedicated: true));

        Assert.False(await rig.Game.NewMatchAsync(rig.Token));
    }

    /// <summary>The seats of the second lobby keep the numbers and the closed seats of the first.</summary>
    /// <remarks>
    /// <para>Purpose: The host's choices for a seat, such as its model and key, are kept by seat number, and a closed seat can be opened again.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The guest is back at seat 3 with seats 2 and 4 closed, and the second match asks for the commander of seat 5.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task SeatNumbersAndClosedSeatsComeBack()
    {
        await using var rig = new HostedGameRig(maps.Map);
        var asked = new System.Collections.Concurrent.ConcurrentQueue<int>();
        HostedMatchPlan plan = rig.Plan() with
        {
            CommanderFor = number =>
            {
                asked.Enqueue(number);
                return null;
            },
        };
        rig.Game.BeginLobby(rig.Lobby("HCHCA", plan: plan));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 3);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);

        await rig.Game.NewMatchAsync(rig.Token);

        await host.WaitForAsync<LobbyStateUpdate>(state => state.YourSeat == 1 && state.Seats.Length == 5);
        LobbyStateUpdate state = await guest.WaitForAsync<LobbyStateUpdate>(update => update.YourSeat == 3);
        Assert.Equal([LobbySeatKind.Human, LobbySeatKind.Closed, LobbySeatKind.Human, LobbySeatKind.Closed, LobbySeatKind.Ai], state.Seats.Select(seat => seat.Kind));
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun again = (await rig.Game.StartMatchAsync(rig.Token))!;
        Assert.Equal(2, (await guest.WaitForAsync<MatchStarting>(_ => true)).Seat);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await again.Running.WaitAsync(rig.Token);
        Assert.Equal([5, 5], asked);
    }
}
