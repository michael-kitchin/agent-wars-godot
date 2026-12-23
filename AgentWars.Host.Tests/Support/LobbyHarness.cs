using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Connections;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>Starts a lobby for a test, with clients in the roles that the lobby knows.</summary>
/// <remarks>
/// <para>Purpose: Shares the setup of the lobby tests: a made-up map, a register, a clock that the test moves, and clients that the test plays by hand.</para>
/// <para>When to use: Make one for each test with <c>await using</c>.</para>
/// <para>Expected outcome: A running lobby. Every wait is bound by the test's own limit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LobbyHarness : IAsyncDisposable
{
    /// <summary>The longest any test may take.</summary>
    private static readonly TimeSpan TestLimit = TimeSpan.FromMinutes(5);

    /// <summary>Ends everything when the limit passes or the test ends.</summary>
    private readonly CancellationTokenSource _cancellation = new(TestLimit);

    /// <summary>The lobby's task.</summary>
    private readonly Task<LobbyStart?> _running;

    /// <summary>Makes a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the lobby's loop.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: The loop is running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats.</param>
    /// <param name="dedicated">Whether the host has no player of its own.</param>
    /// <param name="loaded">Whether the lobby is that of a saved match.</param>
    public LobbyHarness(ImmutableArray<LobbySeatSpec> seats, bool dedicated = false, bool loaded = false)
    {
        var content = new LobbyContent(Map, seats, new LobbySettings(null, AgentWars.Core.State.PlayerDrops.StandingOrders, AgentWars.Core.State.PauseOnDisconnect.AnyMatch, AgentWars.Core.State.KnockedOutSee.OwnView, 50, AgentWars.Core.Battles.HumanBattles.Every), dedicated, loaded)
        {
            FindMap = id => id == OtherMap.Id ? OtherMap : id == Map.Id ? Map : null,
        };
        Session = new LobbySession(content, Register, Clock) { OpenRequested = open => Opened.Add(open) };
        _running = Task.Run<LobbyStart?>(async () =>
        {
            try
            {
                return await Session.RunAsync(_cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                return null;
            }
        });
    }

    /// <summary>The map of the lobby.</summary>
    public static MapSummary Map { get; } = new("western_europe", "Western Europe", 4, [.. Enumerable.Range(1, 5).Select(number => new HomeSummary($"a{number}", $"Home {number}"))]);

    /// <summary>Another map, for a change of map.</summary>
    public static MapSummary OtherMap { get; } = new("south_asia", "South Asia", 3, [.. Enumerable.Range(1, 4).Select(number => new HomeSummary($"b{number}", $"Area {number}"))]);

    /// <summary>The clock of every limit.</summary>
    public ManualTimeProvider Clock { get; } = new();

    /// <summary>The players of the run.</summary>
    public PlayerRegister Register { get; } = new();

    /// <summary>The lobby.</summary>
    internal LobbySession Session { get; }

    /// <summary>What the host player asked for the door.</summary>
    public List<bool> Opened { get; } = [];

    /// <summary>The start, once the lobby has passed its checks, or null when it ended without one.</summary>
    internal Task<LobbyStart?> Started => _running;

    /// <summary>The test's token.</summary>
    public CancellationToken Token => _cancellation.Token;

    /// <summary>Makes the specs of seats from a code of letters.</summary>
    /// <remarks>
    /// <para>Purpose: Writes a seat list in one short string.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: H is human, A is AI and C is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The letters.</param>
    public static ImmutableArray<LobbySeatSpec> Specs(string code) =>
        [.. code.Select(letter => new LobbySeatSpec { Kind = letter == 'H' ? LobbySeatKind.Human : letter == 'A' ? LobbySeatKind.Ai : LobbySeatKind.Closed, CommanderName = letter == 'A' ? "Commander" : string.Empty })];

    /// <summary>Connects the host player's own client.</summary>
    /// <remarks>
    /// <para>Purpose: The host player never signs in.</para>
    /// <para>When to use: By tests of the host's rights.</para>
    /// <para>Expected outcome: A client that the lobby knows as local.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async Task<TestClient> ConnectLocalAsync()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await Session.AttachAsync(connection.HostEnd, Token, local: true);
        return new TestClient(connection.ClientEnd, Token);
    }

    /// <summary>Connects a player who signed in.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test a player with an ID in the register.</para>
    /// <para>When to use: By tests of players.</para>
    /// <para>Expected outcome: The client and the player's ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    /// <param name="maps">The maps the player has, or null.</param>
    public async Task<(TestClient Client, string PlayerId)> ConnectPlayerAsync(string name, IReadOnlyList<string>? maps = null)
    {
        PlayerConnection player = Register.TryAdd(name, 12, maps)!.Value;
        return (await AttachAsync(player), player.PlayerId);
    }

    /// <summary>Connects a player who comes back with the ID of the register.</summary>
    /// <remarks>
    /// <para>Purpose: Tests a player who dropped in the lobby and returns.</para>
    /// <para>When to use: After the earlier client was disposed.</para>
    /// <para>Expected outcome: A client for the same player.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the register does not keep the player.</para>
    /// </remarks>
    /// <param name="playerId">The ID.</param>
    public async Task<TestClient> RejoinAsync(string playerId) =>
        await AttachAsync(Register.TryRejoin(playerId) ?? throw new InvalidOperationException("The register does not keep the player."));

    /// <summary>Waits until the lobby has handled everything that a client sent before.</summary>
    /// <remarks>
    /// <para>Purpose: A request of a match, which a lobby always refuses as not in a lobby, shows that earlier requests of the client are done, because the lobby answers in order. It waits for one more refusal of that kind than the client had, so that a refusal of an earlier lobby request that arrives late is not taken for it, and the test's own limit ends the wait.</para>
    /// <para>When to use: Before a test counts what a client has received.</para>
    /// <para>Expected outcome: The rejection has arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public async Task BarrierAsync(TestClient client)
    {
        // Only the barrier's own kind of refusal counts, because a refusal of an earlier lobby request may still be on its way.
        int Barriers() => client.Received.OfType<RequestRejected>().Count(rejected => rejected.Reason == RejectionReason.NotInLobby);
        int seen = Barriers();
        await client.SendAsync(new ReadyRequest(0, AgentWars.Core.Orders.OrderSet.Empty));
        while (Barriers() <= seen)
        {
            await Task.Delay(1, Token);
        }
    }

    /// <summary>Stops the lobby and frees what the harness holds.</summary>
    /// <remarks>
    /// <para>Purpose: Cleans up after each test, so that no task outlives it.</para>
    /// <para>When to use: At the end of the test, through <c>await using</c>.</para>
    /// <para>Expected outcome: The loop and the clients are done.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        await _cancellation.CancelAsync();
        await ((Task)_running).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await Session.CloseClientsAsync(GoodbyeReason.HostStopped);
        _cancellation.Dispose();
    }

    /// <summary>Attaches a registered player.</summary>
    /// <param name="player">The player.</param>
    private async Task<TestClient> AttachAsync(PlayerConnection player)
    {
        InProcessConnection connection = InProcessConnection.Create();
        await Session.AttachAsync(new RegisteredTransport(connection.HostEnd, Register, player), Token, false, player.PlayerId);
        return new TestClient(connection.ClientEnd, Token);
    }
}
