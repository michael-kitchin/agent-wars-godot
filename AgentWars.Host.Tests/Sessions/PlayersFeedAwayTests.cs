using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>How long a player has been away, as the list of players says it.</summary>
/// <remarks>
/// <para>Purpose: Proves that an away row carries the time since the host first saw the seat away, as elapsed milliseconds, and that the time is gone once the player is back.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes on a manual clock.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases use.</param>
public sealed class PlayersFeedAwayTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>An away seat reports its time to a client that has not had the list, and a seat that is back reports none.</summary>
    [Fact]
    public async Task AnAwaySeatReportsItsTimeAndABackSeatNone()
    {
        var clock = new ManualTimeProvider();
        SeatList seats = SessionTestHarness.SeatsFor("HA");
        var match = new HostedMatch(maps.Map, seats, 1, new SeededRandomSources());
        var register = new PlayerRegister();
        PlayerConnection away = register.TryAdd("Halyard", 12)!.Value;
        register.TryTakeSeat(away.PlayerId, new SeatId(1), out _);
        PlayerConnection watcher = register.TryAdd("Corsair", 12)!.Value;
        var seating = new SessionSeats(seats);
        var claims = new SeatClaims(seating, null, register);
        InProcessConnection first = InProcessConnection.Create();
        var firstClient = new ClientConnection(first.HostEnd, _ => Task.CompletedTask, clock) { PlayerId = watcher.PlayerId };
        firstClient.Start();
        InProcessConnection second = InProcessConnection.Create();
        var secondClient = new ClientConnection(second.HostEnd, _ => Task.CompletedTask, clock) { PlayerId = watcher.PlayerId };
        secondClient.Start();
        List<ClientConnection> clients = [firstClient];
        var feed = new PlayersFeed(match, new PlayersFeedParts
        {
            Claims = claims,
            Observers = new Observers(),
            Players = register,
            Control = new HostControl(new SeatId(2), false, register, seating),
            Time = clock,
            Clients = () => [.. clients],
            Wake = () => { },
        });
        var firstView = new TestClient(first.ClientEnd, CancellationToken.None);
        var secondView = new TestClient(second.ClientEnd, CancellationToken.None);

        feed.Poll();
        PlayersUpdate opening = await firstView.WaitForAsync<PlayersUpdate>(_ => true);
        Assert.Equal(PlayerPresence.Away, opening.Rows[0].Presence);
        Assert.Equal(0, opening.Rows[0].AwayMilliseconds);

        clock.Advance(TimeSpan.FromSeconds(41));
        clients.Add(secondClient);
        feed.Poll();
        PlayersUpdate later = await secondView.WaitForAsync<PlayersUpdate>(_ => true);
        Assert.Equal(41_000, later.Rows[0].AwayMilliseconds);
    }

    /// <summary>A seat that goes away while no client is connected starts its clock all the same, so the first player back reads the true time.</summary>
    [Fact]
    public async Task AnAwaySeatsClockRunsWhileNoClientIsConnected()
    {
        var clock = new ManualTimeProvider();
        SeatList seats = SessionTestHarness.SeatsFor("HA");
        var match = new HostedMatch(maps.Map, seats, 1, new SeededRandomSources());
        var register = new PlayerRegister();
        PlayerConnection away = register.TryAdd("Halyard", 12)!.Value;
        register.TryTakeSeat(away.PlayerId, new SeatId(1), out _);
        PlayerConnection returning = register.TryAdd("Corsair", 12)!.Value;
        var seating = new SessionSeats(seats);
        List<ClientConnection> clients = [];
        var feed = new PlayersFeed(match, new PlayersFeedParts
        {
            Claims = new SeatClaims(seating, null, register),
            Observers = new Observers(),
            Players = register,
            Control = new HostControl(new SeatId(2), false, register, seating),
            Time = clock,
            Clients = () => [.. clients],
            Wake = () => { },
        });

        feed.Poll();
        clock.Advance(TimeSpan.FromSeconds(90));
        InProcessConnection link = InProcessConnection.Create();
        var client = new ClientConnection(link.HostEnd, _ => Task.CompletedTask, clock) { PlayerId = returning.PlayerId };
        client.Start();
        clients.Add(client);
        feed.Poll();

        PlayersUpdate update = await new TestClient(link.ClientEnd, CancellationToken.None).WaitForAsync<PlayersUpdate>(_ => true);
        Assert.Equal(PlayerPresence.Away, update.Rows[0].Presence);
        Assert.Equal(90_000, update.Rows[0].AwayMilliseconds);
    }
}
