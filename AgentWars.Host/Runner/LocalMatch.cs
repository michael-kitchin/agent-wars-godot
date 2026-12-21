using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Clients;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>What a client asks for to start a match in its own process.</summary>
/// <remarks>
/// <para>Purpose: The new-game screen's choices: the seats with their homes, a seed and where to keep the match file.</para>
/// <para>When to use: Pass it to <see cref="LocalMatch.StartAsync"/>.</para>
/// <para>Expected outcome: A value. It is checked when the match starts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seats">What each seat asks for, in seat order. At most one is human.</param>
/// <param name="Seed">The seed of the match.</param>
/// <param name="MatchesFolder">The folder for the match file, or null for the default folder.</param>
public sealed record LocalMatchRequest(ImmutableArray<SeatRequest> Seats, uint Seed, string? MatchesFolder)
{
    /// <summary>The match settings, or null for the host's defaults.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the new-game screen choose the size, the victory rule, the fog and the bonuses.</para>
    /// <para>When to use: When the start asks for anything but the defaults.</para>
    /// <para>Expected outcome: Null keeps today's values, so the console program and every test stay as they are.</para>
    /// <para>Exceptions: A start with a setting that is not offered throws <see cref="ArgumentException"/>.</para>
    /// </remarks>
    public MatchSettings? Settings { get; init; }

    /// <summary>The setups of the commanders, one for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: The key, model, effort and provider sort of each AI seat. Null for a human seat. A seat whose setup cannot plan is played by the built-in commander.</para>
    /// <para>When to use: When the client started commanders on the new-game screen.</para>
    /// <para>Expected outcome: Left empty, every AI seat is built-in, as before. It never crosses the protocol.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CommanderSetup?> Commanders { get; init; }

    /// <summary>The shelf whose client the led seats call.</summary>
    /// <remarks>
    /// <para>Purpose: One client serves the model list and the seats, so its notes on each model are shared.</para>
    /// <para>When to use: Whenever <see cref="Commanders"/> holds a setup that can plan.</para>
    /// <para>Expected outcome: The client's own shelf, which outlives the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ModelShelf? Models { get; init; }

    /// <summary>Whether the models plan from the first turn.</summary>
    /// <remarks>
    /// <para>Purpose: The Auto-start AI choice of the new-game screen, which is on in the reference.</para>
    /// <para>When to use: Set it from that choice.</para>
    /// <para>Expected outcome: When off, or when no AI side has a model and a key, the match starts with planning off and every led seat plays its standing orders until Start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AutoStartAi { get; init; } = true;

    /// <summary>Whether the match file keeps every prompt, reply and random draw.</summary>
    /// <remarks>
    /// <para>Purpose: The client's <c>full-detail=on</c> option, for one run.</para>
    /// <para>When to use: Set before <see cref="LocalMatch.StartAsync"/>.</para>
    /// <para>Expected outcome: False by default. It is not stored as a setting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FullDetail { get; init; }

    /// <summary>The full-detail choice of this run, or null. <see cref="LocalMatch"/> makes it from the switch before the match draws its first number.</summary>
    internal AgentWars.Host.Recording.FullDetail? Detail { get; init; }
}

/// <summary>A match that runs inside the client's process, and the one connection to it.</summary>
/// <remarks>
/// <para>Purpose: The client's only door into the host. It creates the match file, the scripted commanders and a session that waits for an observer, with no turn limit, so the match plays until someone wins. It shares the caller's map and never loads one.</para>
/// <para>When to use: Start it from the new-game screen and read <see cref="Client"/> with a <see cref="Clients.SeatClient"/>. Dispose it to end the match.</para>
/// <para>Expected outcome: The session runs on the thread pool. Disposing cancels it, waits for it and closes the match file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LocalMatch : IAsyncDisposable
{
    /// <summary>Stops the session.</summary>
    /// <remarks>
    /// <para>Purpose: Disposing cancels the session through it.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Cancelled once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _stop;

    /// <summary>The match file.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each turn's state. Disposing closes it.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Open until disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchDatabase _database;

    /// <summary>Creates the object around a running session.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what disposing must release.</para>
    /// <para>When to use: By <see cref="StartAsync"/>.</para>
    /// <para>Expected outcome: A match whose session runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session.</param>
    /// <param name="client">The client's end of the connection.</param>
    /// <param name="database">The match file.</param>
    /// <param name="stop">Stops the session.</param>
    private LocalMatch(HostSession session, ITransport<ClientMessage, HostMessage> client, MatchDatabase database, CancellationTokenSource stop, CommanderNews news, SeatId? humanSeat)
    {
        Client = client;
        HumanSeat = humanSeat;
        News = news;
        Commanders = session.Commanders;
        _database = database;
        _stop = stop;
        Running = Task.Run(() => RunAsync(session, stop.Token));
    }

    /// <summary>The client's end of the connection to the host.</summary>
    /// <remarks>
    /// <para>Purpose: Messages in, requests out.</para>
    /// <para>When to use: Give it to a <see cref="Clients.SeatClient"/>.</para>
    /// <para>Expected outcome: It ends when the session ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ITransport<ClientMessage, HostMessage> Client { get; }

    /// <summary>The seat that the person plays, or null when no person plays.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded match need not have its person in seat 1, so the client asks where to sit.</para>
    /// <para>When to use: When the client claims its seat.</para>
    /// <para>Expected outcome: The first human seat of a new match. After a load, the first active human seat, or in a finished match the first human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? HumanSeat { get; }

    /// <summary>What the client calls to start and stop the commanders and to change one.</summary>
    /// <remarks>
    /// <para>Purpose: Each call posts a command to the host's loop.</para>
    /// <para>When to use: From the client's thread, while the match runs.</para>
    /// <para>Expected outcome: The calls never block and never throw for a match that has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderControls Commanders { get; }

    /// <summary>What the client has not read yet about the commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Statuses, activity lines and stop reasons, read from the client's frame like the views.</para>
    /// <para>When to use: Poll <see cref="CommanderNews.TryRead"/> each frame.</para>
    /// <para>Expected outcome: Costs and tool counts start at zero in each match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderNews News { get; }

    /// <summary>The task that runs the session.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller see when the match is over. A failure is logged once and does not leave it.</para>
    /// <para>When to use: Awaited by tests, and by disposal.</para>
    /// <para>Expected outcome: Completes when the match ends, fails or is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task Running { get; }

    /// <summary>Starts a match.</summary>
    /// <remarks>
    /// <para>Purpose: Creates the match file, the session and the connection, and starts the session.</para>
    /// <para>When to use: When the player starts a new game.</para>
    /// <para>Expected outcome: A running match. The session is waiting for an observer or for the one human seat to claim.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for more than one human seat, too few or too many seats, or a home that cannot be given.</para>
    /// </remarks>
    /// <param name="request">The seats, the seed and the folder.</param>
    /// <param name="map">The loaded map. It is shared and never loaded again.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    public static async Task<LocalMatch> StartAsync(LocalMatchRequest request, GameMap map, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Starting a local match on {0} with {1} seats", map.Profile.Id, request.Seats.Length);
        if (request.Seats.Count(seat => seat.Kind == SeatKind.Human) > 1)
        {
            throw new ArgumentException("The client plays one human seat until networked play.", nameof(request));
        }

        SeatList seats = SeatList.Create(request.Seats.Select(seat => seat.Kind));
        AgentWars.Host.Recording.FullDetail? detail = AgentWars.Host.Recording.FullDetail.When(request.FullDetail);
        request = request with { Detail = detail };
        HostedMatch match = HostedMatch.Create(map, new MatchOpening(request.Seats, request.Settings ?? MatchOpening.DefaultSettings, request.Seed), AgentWars.Host.Recording.FullDetail.SourcesFor(detail));
        string matchesFolder = request.MatchesFolder ?? MatchesFolder.Default();
        MatchDatabase database = await MatchDatabase.CreateAsync(matchesFolder, map, cancellationToken, new AutosaveFolder(matchesFolder)).ConfigureAwait(false);
        return await LaunchAsync(request, seats, match, database, null, MatchRunner.FirstHuman(seats)).ConfigureAwait(false);
    }

    /// <summary>Goes on with a saved match.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the session around the state that a load prepared, with the same code as a new match after its state is known.</para>
    /// <para>When to use: After <see cref="SavedMatch.OpenAsync"/> succeeded. The match then owns the database and disposes it, also when this call fails.</para>
    /// <para>Expected outcome: A running match. The session waits for every active human seat to claim, as a new match does. A finished match only shows its result. The seats' stored models lead them where the key function gives a key, and the others play scripted and keep the stored settings.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for more than one active human seat in a match that is not finished, and <see cref="OperationCanceledException"/>. The file is closed either way.</para>
    /// </remarks>
    /// <param name="load">The opened match, the key function and the shelf.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    public static async Task<LocalMatch> LoadAsync(LocalMatchLoad load, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(load);
        OpenedMatch opened = load.Opened;
        MatchState state = opened.State;
        GameLog.Debug("Loading a local match on {0} with {1} seats", opened.Map.Profile.Id, state.Seats.Length);
        try
        {
            // Inside the block, so that a canceled load closes the file too.
            cancellationToken.ThrowIfCancellationRequested();
            if (state.Phase != MatchPhase.Ended && state.Seats.Count(seat => seat.Kind == SeatKind.Human && seat.IsActive) > 1)
            {
                throw new ArgumentException("The client plays one human seat until networked play.", nameof(load));
            }

            SeatList seats = SeatList.Create(state.Seats.Select(seat => seat.Kind));
            ImmutableArray<CommanderSetup?> setups =
            [
                .. state.Seats.Select(seat => seat.Kind == SeatKind.Ai && seat.Commander is { } commander
                    ? new CommanderSetup(load.KeyOf(seat.Id), commander.ModelId, commander.Effort, commander.Sort)
                    : null),
            ];
            AgentWars.Host.Recording.FullDetail? detail = AgentWars.Host.Recording.FullDetail.When(load.FullDetail);
            var request = new LocalMatchRequest([], state.Seed, null) { Commanders = setups, Models = load.Models, AutoStartAi = load.AutoStartAi, Detail = detail };
            HostedMatch match = new(opened.Map, state, AgentWars.Host.Recording.FullDetail.SourcesFor(detail));
            LoadedBirths.Seed(match, opened);
            SeatId? human = (state.Seats.FirstOrDefault(seat => seat.Kind == SeatKind.Human && seat.IsActive) ?? state.Seats.FirstOrDefault(seat => seat.Kind == SeatKind.Human))?.Id;
            return await LaunchAsync(request, seats, match, opened.Database, opened.Handed, human).ConfigureAwait(false);
        }
        catch
        {
            await opened.DiscardAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Starts the session for a match whose state is known.</summary>
    /// <remarks>
    /// <para>Purpose: The part of a start and of a load that is the same: the commanders, the session, the connection and the object that owns them.</para>
    /// <para>When to use: By <see cref="StartAsync"/> and <see cref="LoadAsync"/>.</para>
    /// <para>Expected outcome: A running match. On failure the database is disposed.</para>
    /// <para>Exceptions: Whatever the session's start throws.</para>
    /// </remarks>
    /// <param name="request">The commanders, the shelf and the planning switch.</param>
    /// <param name="seats">The seats.</param>
    /// <param name="match">The match.</param>
    /// <param name="database">The match file.</param>
    /// <param name="loadedHanded">The seats that a load handed over, or null when the match is new.</param>
    /// <param name="humanSeat">The seat the person plays, or null.</param>
    private static async Task<LocalMatch> LaunchAsync(LocalMatchRequest request, SeatList seats, HostedMatch match, MatchDatabase database, ImmutableArray<SeatId>? loadedHanded, SeatId? humanSeat)
    {
        var stop = new CancellationTokenSource();
        var news = new CommanderNews();
        var board = new CommanderStatusBoard(news, TimeProvider.System);
        try
        {
            GameLog.Info("Match database: {0}", database.FilePath);
            var session = new HostSession(seats, new SessionOptions(int.MaxValue, LedSeats(request, seats, board), WaitsForObserver: true) { HostSeat = humanSeat, Commanders = CommanderOptionsOf(request, seats, board), IsLoaded = loadedHanded is not null, HandedSeats = loadedHanded ?? [], Detail = request.Detail }, MatchRunner.CreateCommanderPool(), match, database);
            InProcessConnection connection = InProcessConnection.Create();
            await session.AttachAsync(connection.HostEnd, stop.Token, true).ConfigureAwait(false);
            return new LocalMatch(session, connection.ClientEnd, database, stop, news, humanSeat);
        }
        catch
        {
            stop.Dispose();
            await database.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Gives the seats that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a model seat for each setup that can plan, with the shelf's client.</para>
    /// <para>When to use: When the session is made.</para>
    /// <para>Expected outcome: Null when no setup can plan, so the match is built exactly as before.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when a setup can plan and the request has no shelf.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    /// <param name="seats">The seats.</param>
    private static CommanderOptions CommanderOptionsOf(LocalMatchRequest request, SeatList seats, CommanderStatusBoard board)
    {
        Dictionary<SeatId, CommanderSetup> setups = [];
        foreach (Seat seat in seats.Seats.Where(seat => seat.Kind == SeatKind.Ai))
        {
            if (!request.Commanders.IsDefaultOrEmpty && seat.Id.Number - 1 < request.Commanders.Length && request.Commanders[seat.Id.Number - 1] is { } setup)
            {
                setups[seat.Id] = setup;
            }
        }

        return new CommanderOptions { Calls = request.Models?.Client, Setups = setups, PlanningOn = request.AutoStartAi, Board = board };
    }

    /// <summary>Makes the model seats of a request.</summary>
    /// <remarks>
    /// <para>Purpose: Starts model-led commanders only when a setup can plan.</para>
    /// <para>When to use: By the match builder, once for each match.</para>
    /// <para>Expected outcome: A map of the seats that models lead, or null when none does.</para>
    /// </remarks>
    /// <param name="request">The request to play.</param>
    /// <param name="seats">The seats of the match.</param>
    /// <param name="board">The board that shows each commander's status.</param>
    /// <exception cref="ArgumentException">A setup can plan but the request holds no shelf of models.</exception>
    private static Dictionary<SeatId, ModelSeat>? LedSeats(LocalMatchRequest request, SeatList seats, CommanderStatusBoard board)
    {
        if (request.Commanders.IsDefaultOrEmpty || !request.Commanders.Any(setup => setup is { CanPlan: true }))
        {
            return null;
        }

        return SeatLeads.Led((request.Models ?? throw new ArgumentException("A led seat needs the shelf of the client.", nameof(request))).Client, seats, request.Commanders, board);
    }

    /// <summary>Ends the match for a player who leaves, and then closes the player's client.</summary>
    /// <remarks>
    /// <para>Purpose: A client that goes first leaves its seat vacant, and a vacant seat plays on standing orders. When every other side is ready, the host would then play the open turn and write it to the file before the match stops.</para>
    /// <para>When to use: In place of disposing the two, whenever the player leaves the match. Neither may be disposed again.</para>
    /// <para>Expected outcome: The file holds the turn that the player left, and nothing of the match or the client is left running.</para>
    /// <para>Exceptions: An argument null exception without a client.</para>
    /// </remarks>
    /// <param name="client">The client that took over <see cref="Client"/>.</param>
    public async Task LeaveAsync(SeatClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        GameLog.Debug("Leaving a local match");
        try
        {
            await DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            await client.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Ends the match and releases what it holds.</summary>
    /// <remarks>
    /// <para>Purpose: Cancels the session, waits for it, and closes the match file and the connection.</para>
    /// <para>When to use: When a match ends without a client of its own. A player who leaves goes through <see cref="LeaveAsync"/>.</para>
    /// <para>Expected outcome: Nothing of the match is left running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        GameLog.Debug("Disposing a local match");
        await _stop.CancelAsync().ConfigureAwait(false);
        await Running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await Client.DisposeAsync().ConfigureAwait(false);
        await _database.DisposeAsync().ConfigureAwait(false);
        _stop.Dispose();
    }

    /// <summary>Runs the session and logs a failure once.</summary>
    /// <remarks>
    /// <para>Purpose: A session that fails ends its clients' connections, which the client sees as a closed connection. The failure is logged here so it is not lost.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: Completes normally when the match ends, fails or is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session.</param>
    /// <param name="token">Stops the session.</param>
    private static async Task RunAsync(HostSession session, CancellationToken token)
    {
        try
        {
            await session.RunAsync(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            GameLog.Debug("The local match was cancelled");
        }
        catch (Exception exception)
        {
            GameLog.Error(exception, "The local match failed");
        }
    }
}
