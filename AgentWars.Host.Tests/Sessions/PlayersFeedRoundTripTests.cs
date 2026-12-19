using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>How often the list of players is sent when only a round trip changes.</summary>
/// <remarks>
/// <para>Purpose: Proves the limit of one message every 5 seconds for a change in round trips alone, that a change in a row is not held back, and that a timer wakes the loop when the limit ends.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes on a manual clock.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases use.</param>
public sealed class PlayersFeedRoundTripTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Makes a feed with one signed-in player who holds seat 1, and a way to change their round trip.</summary>
    private async Task<(PlayersFeed Feed, TestClient Client, ManualTimeProvider Clock, int[] Wakes, TimeSpan?[] Trip)> StartAsync()
    {
        var clock = new ManualTimeProvider();
        SeatList seats = SessionTestHarness.SeatsFor("HA");
        var match = new HostedMatch(maps.Map, seats, 1, new SeededRandomSources());
        var register = new PlayerRegister();
        PlayerConnection player = register.TryAdd("Halyard", 12)!.Value;
        var seating = new SessionSeats(seats);
        var claims = new SeatClaims(seating, null, register);
        var observers = new Observers();
        InProcessConnection link = InProcessConnection.Create();
        var client = new ClientConnection(link.HostEnd, _ => Task.CompletedTask, clock) { PlayerId = player.PlayerId };
        client.Start();
        claims.TryClaim(client, new SeatId(1));
        int[] wakes = [0];
        TimeSpan?[] trip = [TimeSpan.FromMilliseconds(10)];
        var parts = new PlayersFeedParts
        {
            Claims = claims,
            Observers = observers,
            Players = register,
            Control = new HostControl(new SeatId(1), false, register, seating),
            Time = clock,
            Clients = () => [client],
            Wake = () => wakes[0]++,
            RoundTrips = _ => trip[0],
        };
        return (new PlayersFeed(match, parts), new TestClient(link.ClientEnd, CancellationToken.None), clock, wakes, trip);
    }

    /// <summary>A round trip that changes inside five seconds is held back, and sent when they have passed, when the timer has woken the loop.</summary>
    [Fact]
    public async Task ARoundTripAloneIsSentAtMostEveryFiveSeconds()
    {
        (PlayersFeed feed, TestClient client, ManualTimeProvider clock, int[] wakes, TimeSpan?[] trip) = await StartAsync();
        feed.Poll();
        await client.WaitForAsync<PlayersUpdate>(update => update.Rows[0].RoundTripMilliseconds == 10);

        trip[0] = TimeSpan.FromMilliseconds(20);
        clock.Advance(TimeSpan.FromSeconds(4));
        feed.Poll();
        Assert.Equal(0, wakes[0]);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1, wakes[0]);
        feed.Poll();

        await client.WaitForAsync<PlayersUpdate>(update => update.Rows[0].RoundTripMilliseconds == 20);
        // Messages arrive in order, so a message sent inside the gap would be here before the one that was sent after it.
        Assert.Equal([10L, 20L], client.Received.OfType<PlayersUpdate>().Select(update => update.Rows[0].RoundTripMilliseconds ?? -1));
    }
}
