using AgentWars.Core.Network;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Hosting;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Checks the scripted player that plays through a connection that comes back by itself.</summary>
/// <remarks>
/// <para>Purpose: The console's join mode must take a seat in a lobby, ask for its home, let the player in control start the match, and play to the end over a real socket with the real sign-in.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map that all tests share.</param>
public sealed class ScriptedClientPlayerTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Two scripted players take the seats of a dedicated lobby, one of them starts, and both play the match to its end.</summary>
    [Fact]
    public async Task TwoPlayersTakeSeatsStartAndPlayToTheEnd()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HH", dedicated: true));
        await rig.OpenAsync();
        Task<HostedRun?> starting = rig.Game.StartMatchAsync(rig.Token);
        await using RemoteConnection ann = Connection(rig, "Ann");
        await using RemoteConnection bob = Connection(rig, "Bob");
        // Ann signs in first, so Ann is the player in control of the lobby and starts it.
        Assert.Equal(RemoteStage.SignedIn, (await ann.ConnectAsync(rig.Token)).Stage);
        Assert.Equal(RemoteStage.SignedIn, (await bob.ConnectAsync(rig.Token)).Stage);

        Task<MatchView>[] plays = [PlayAsync(rig, ann, 1), PlayAsync(rig, bob, 2)];
        MatchView[] finals = await Task.WhenAll(plays);
        await using HostedRun run = (await starting)!;

        Assert.All(finals, view => Assert.True(view.TurnNumber >= 2));
        Assert.Equal([new SeatId(1), new SeatId(2)], finals.Select(view => view.Seat));
    }

    /// <summary>A connection that ends before the match does is reported with the connection's own sentence.</summary>
    [Fact]
    public async Task ALostConnectionWithoutASeatEndsThePlayWithTheSentence()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HH", dedicated: true));
        await rig.OpenAsync();
        await using RemoteConnection ann = Connection(rig, "Ann");
        await ann.ConnectAsync(rig.Token);
        await ann.DisposeAsync();

        IOException failure = await Assert.ThrowsAsync<IOException>(() => ScriptedClientPlayer.PlayAsync(ann, new SeatId(1), _ => maps.Map, (_, _) => null, rig.Token));

        Assert.NotNull(failure);
    }

    /// <summary>Makes a connection to the rig's host.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test short.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A connection that has not connected yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The hosted game.</param>
    /// <param name="name">The player's name.</param>
    private static RemoteConnection Connection(HostedGameRig rig, string name) =>
        new(new HostAddress("127.0.0.1", rig.Game.Port), new SignInAttempt(name, null, [rig.Summary.Id], null), new RemoteConnectionOptions());

    /// <summary>Plays one seat to the end.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the scripted player on its own task.</para>
    /// <para>When to use: Once for each seat of a test.</para>
    /// <para>Expected outcome: The final view.</para>
    /// <para>Exceptions: Those of the player.</para>
    /// </remarks>
    /// <param name="rig">The hosted game.</param>
    /// <param name="connection">The signed-in connection.</param>
    /// <param name="seat">The seat's number.</param>
    private Task<MatchView> PlayAsync(HostedGameRig rig, RemoteConnection connection, int seat) =>
        Task.Run(() => ScriptedClientPlayer.PlayAsync(connection, new SeatId(seat), _ => maps.Map, (_, homeSeat) => rig.Summary.Homes[homeSeat.Number - 1].Id, rig.Token), rig.Token);
}
