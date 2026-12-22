using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>What a joined client is told about the players of the match.</summary>
/// <remarks>
/// <para>Purpose: Proves who gets the list of players, what a row holds, who holds the host's controls, and that a player who dropped shows as away.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes, over a loopback sign-in with no fixed port.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class PlayersUpdateTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Every signed-in player is told the same rows, with only their own control differing.</summary>
    [Fact]
    public async Task EverySignedInPlayerIsToldTheSameRows()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, topology: new GateTopology(), hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient guest = await harness.ConnectSeatedClientAsync(2);

        PlayersUpdate seenByHost = await host.WaitForAsync<PlayersUpdate>(update => update.Rows.All(row => row.Presence == PlayerPresence.Connected) && update.Rows.Length == 2);
        PlayersUpdate seenByGuest = await guest.WaitForAsync<PlayersUpdate>(update => update.Rows.Length == 2 && update.Rows.All(row => row.Presence == PlayerPresence.Connected));

        Assert.Equal([new SeatId(1), new SeatId(2)], seenByHost.Rows.Select(row => row.Seat));
        Assert.Equal(seenByHost.Rows.Select(row => (row.Seat, row.Name, row.Presence)), seenByGuest.Rows.Select(row => (row.Seat, row.Name, row.Presence)));
        Assert.True(seenByHost.YouControl);
        Assert.False(seenByGuest.YouControl);
    }

    /// <summary>A player who dropped shows as away to the others, and the seat is still listed.</summary>
    [Fact]
    public async Task ADroppedPlayerShowsAsAway()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, topology: new GateTopology());
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient guest = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForAsync<PlayersUpdate>(update => update.Rows.Length == 2 && update.Rows.All(row => row.Presence == PlayerPresence.Connected));

        await guest.DisposeAsync();

        PlayersUpdate away = await host.WaitForAsync<PlayersUpdate>(update => update.Rows.Any(row => row.Seat == new SeatId(2) && row.Presence == PlayerPresence.Away));
        Assert.Equal(2, away.Rows.Length);
    }

    /// <summary>A match played in one process with no sign-in sends no list of players.</summary>
    [Fact]
    public async Task AMatchWithNoSignInSendsNoList()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 1);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        Assert.DoesNotContain(client.Received, message => message is PlayersUpdate);
    }

    /// <summary>A loaded match that waits for a seat tells every client that the seat can go to the AI.</summary>
    /// <remarks>
    /// <para>Purpose: The host decides the rule once, and each row carries it, so a client never judges eligibility.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every signed-in client sees the vacant seat's row flagged and the claimed rows not. After the handover no row is flagged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALoadedMatchFlagsTheVacantSeatForEveryClientUntilItIsHandedOver()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHHA", turnLimit: 3, topology: new GateTopology(), hostSeat: 1, isLoaded: true);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient guest = await harness.ConnectSeatedClientAsync(2);

        PlayersUpdate seenByHost = await host.WaitForAsync<PlayersUpdate>(update => update.Rows.Count(row => row.CanHandToAi) == 1);
        PlayersUpdate seenByGuest = await guest.WaitForAsync<PlayersUpdate>(update => update.Rows.Count(row => row.CanHandToAi) == 1);

        Assert.Equal([new SeatId(3)], seenByHost.Rows.Where(row => row.CanHandToAi).Select(row => row.Seat));
        Assert.Equal([new SeatId(3)], seenByGuest.Rows.Where(row => row.CanHandToAi).Select(row => row.Seat));

        await host.SendAsync(new HandSeatToAiRequest(new SeatId(3)));
        PlayersUpdate after = await host.WaitForAsync<PlayersUpdate>(update => update.Rows.All(row => !row.CanHandToAi) && update.Rows.Length == 2);

        Assert.DoesNotContain(after.Rows, row => row.CanHandToAi);
    }

    /// <summary>Nothing is flagged once every human seat is claimed, or in a match that was not loaded.</summary>
    /// <remarks>
    /// <para>Purpose: The flag follows the host's rule for both cases.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No row is flagged in either match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoRowIsFlaggedWhenEverySeatIsClaimedOrTheMatchWasNotLoaded()
    {
        await using var claimed = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, topology: new GateTopology(), hostSeat: 1, isLoaded: true);
        TestClient first = await claimed.ConnectSeatedClientAsync(1);
        await claimed.ConnectSeatedClientAsync(2);
        PlayersUpdate all = await first.WaitForAsync<PlayersUpdate>(update => update.Rows.Length == 2 && update.Rows.All(row => row.Presence == PlayerPresence.Connected));

        await using var fresh = new SessionTestHarness(maps.Map, "HHHA", turnLimit: 3, topology: new GateTopology(), hostSeat: 1);
        TestClient host = await fresh.ConnectSeatedClientAsync(1);
        await fresh.ConnectSeatedClientAsync(2);
        PlayersUpdate open = await host.WaitForAsync<PlayersUpdate>(update => update.Rows.Length == 3 && update.Rows.Any(row => row.Presence == PlayerPresence.Open));

        Assert.DoesNotContain(all.Rows, row => row.CanHandToAi);
        Assert.DoesNotContain(open.Rows, row => row.CanHandToAi);
    }
}
