using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Hosting;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A hosted game on loopback, with helpers to connect players and to describe its lobby.</summary>
/// <remarks>
/// <para>Purpose: Lets the tests of the hosted game read as what the players do: sign in, take a seat, pick a home and start.</para>
/// <para>When to use: Make one for each test and dispose it at the end.</para>
/// <para>Expected outcome: A game whose door is closed until a test opens it, with the match files in a folder of its own.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HostedGameRig : IAsyncDisposable
{
    /// <summary>A limit that only catches a hang.</summary>
    private static readonly TimeSpan TestLimit = TimeSpan.FromMinutes(5);

    /// <summary>Ends every wait of the test.</summary>
    private readonly CancellationTokenSource _cancellation = new(TestLimit);

    /// <summary>The clients made by the rig, disposed with it.</summary>
    private readonly List<TestClient> _clients = [];

    /// <summary>The match files of the game.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The loaded map, shared with every match of the game.</summary>
    private readonly GameMap _map;

    /// <summary>Makes a game around a loaded map.</summary>
    /// <param name="map">The map.</param>
    public HostedGameRig(GameMap map)
    {
        _map = map;
        Summary = GameMapLoader.ReadSummary(PackFolder.Root(), map.Profile.Id);
    }

    /// <summary>The game under test.</summary>
    public HostedGame Game { get; } = new();

    /// <summary>The map as the lobby lists it.</summary>
    public MapSummary Summary { get; }

    /// <summary>Stops every wait of the test after minutes, so that a hang fails and does not freeze.</summary>
    public CancellationToken Token => _cancellation.Token;

    /// <summary>The folder of the match files.</summary>
    public string Folder => _folder.Path;

    /// <summary>Makes the plan of a new match.</summary>
    /// <param name="turns">The number of turns to play.</param>
    /// <param name="loadMap">Loads the map, or null to share the rig's.</param>
    public HostedMatchPlan Plan(int turns = 2, Func<string, GameMap>? loadMap = null) =>
        new(loadMap ?? (_ => _map), MatchOpening.DefaultSettings, 1, _folder.Path) { TurnLimit = turns };

    /// <summary>Makes the lobby of a new match. Each letter is a seat: H for a human, A for an AI side and C for a closed seat.</summary>
    /// <param name="seats">The seats.</param>
    /// <param name="dedicated">Whether the host plays no seat.</param>
    /// <param name="plan">The plan, or null for the default one.</param>
    public HostedLobby Lobby(string seats, bool dedicated = false, HostedMatchPlan? plan = null)
    {
        var content = new LobbyContent(Summary, LobbyHarness.Specs(seats), new LobbySettings(null, AgentWars.Core.State.PlayerDrops.StandingOrders, AgentWars.Core.State.PauseOnDisconnect.AnyMatch, AgentWars.Core.State.KnockedOutSee.OwnView, 50, AgentWars.Core.Battles.HumanBattles.Every), dedicated, false)
        {
            FindMap = id => string.Equals(id, Summary.Id, StringComparison.Ordinal) ? Summary : null,
        };
        return new HostedLobby(content, plan ?? Plan());
    }

    /// <summary>Opens the door on a free port of this computer.</summary>
    public Task<int> OpenAsync(string? password = null) => Game.OpenAsync(0, password, ListenScope.ThisComputer, Token);

    /// <summary>Signs a guest in over a socket.</summary>
    /// <param name="name">The guest's name.</param>
    /// <param name="rejoin">The token to rejoin with, or null for a new player.</param>
    public async Task<TestClient> JoinAsync(string name, RejoinToken? rejoin = null)
    {
        var attempt = new SignInAttempt(name, null, [Summary.Id], rejoin);
        ITransport<ClientMessage, HostMessage> transport = await SocketConnector.ConnectAsync(Game.Port, TimeSpan.FromSeconds(30), attempt, Token);
        return Track(new TestClient(transport, Token));
    }

    /// <summary>Connects the host player's own client.</summary>
    public async Task<TestClient> LocalAsync() => Track(new TestClient(await Game.AttachLocalAsync(Token), Token));

    /// <summary>Takes a seat and picks the home with the same index.</summary>
    /// <param name="client">The client.</param>
    /// <param name="seat">The seat number, from 1.</param>
    public async Task SitAsync(TestClient client, int seat)
    {
        await client.SendAsync(new LobbyTakeSeatRequest(seat));
        await client.SendAsync(new LobbyHomeRequest(seat, Summary.Homes[seat - 1].Id));
    }

    /// <summary>Waits until the lobby tells a client that a start would be allowed, with or without a confirmation.</summary>
    /// <param name="client">The client.</param>
    public static async Task<LobbyStateUpdate> CanStartAsync(TestClient client)
    {
        static bool Startable(LobbyStateUpdate state) => state.CanStart || state.StartNeedsConfirmation;

        // The host sends only the newest of several states, so the one that a test read last may already be the startable one.
        return client.Received.OfType<LobbyStateUpdate>().LastOrDefault() is { } last && Startable(last) ? last : await client.WaitForAsync<LobbyStateUpdate>(Startable);
    }

    /// <summary>Makes the token that lets a player rejoin.</summary>
    /// <param name="seat">The seat that the player holds in the match.</param>
    /// <param name="token">The seat token that the player received.</param>
    public RejoinToken TokenOf(int seat, SeatToken token) =>
        new(Game.RunId, Game.Players.HolderOf(new SeatId(seat)) ?? throw new InvalidOperationException("Nobody holds the seat."), token.Token);

    /// <summary>Waits until the register says that a player's connection is gone.</summary>
    /// <remarks>
    /// <para>Purpose: A rejoin is refused while the old connection still counts, so a test waits for the host to notice the drop.</para>
    /// <para>When to use: After a client was disposed and before it signs in again.</para>
    /// <para>Expected outcome: Returns when the player is away. It polls the condition and does not sleep for a fixed time.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the rig's limit passes.</para>
    /// </remarks>
    /// <param name="playerId">The register's ID of the player.</param>
    public async Task WaitUntilAwayAsync(string playerId)
    {
        while (Game.Players.Players().First(player => player.Id == playerId).Connected)
        {
            await Task.Delay(10, Token);
        }
    }

    /// <summary>Closes the game and every client.</summary>
    public async ValueTask DisposeAsync()
    {
        await _cancellation.CancelAsync();
        await Game.DisposeAsync();
        foreach (TestClient client in _clients)
        {
            await client.DisposeAsync();
        }

        _folder.Dispose();
        _cancellation.Dispose();
    }

    /// <summary>Remembers a client so that the rig disposes it.</summary>
    /// <param name="client">The client.</param>
    private TestClient Track(TestClient client)
    {
        _clients.Add(client);
        return client;
    }
}
