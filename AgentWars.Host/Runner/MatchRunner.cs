using AgentWars.Core.Commanders;
using AgentWars.Core.Maps;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Plays a whole match for the console program.</summary>
/// <remarks>
/// <para>Purpose: Wires a session, its commanders and its scripted players together for a mode, and reports how many turns were played.</para>
/// <para>When to use: Called by the program, and by tests, with parsed options.</para>
/// <para>Expected outcome: The match plays to its last turn and the log says so.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchRunner
{
    /// <summary>How long a scripted commander thinks.</summary>
    /// <remarks>
    /// <para>Purpose: Makes AI seats take real time, so their answers arrive while humans plan.</para>
    /// <para>When to use: Given to the <see cref="ScriptedCommander"/>.</para>
    /// <para>Expected outcome: Twenty milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan ThinkingTime = TimeSpan.FromMilliseconds(20);

    /// <summary>How long a consultation may take.</summary>
    /// <remarks>
    /// <para>Purpose: Limits how long a stuck commander can hold up a turn.</para>
    /// <para>When to use: Given to the <see cref="CommanderPool"/>.</para>
    /// <para>Expected outcome: Five seconds, far above the thinking time, so it passes only on a fault.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan ConsultationDeadline = TimeSpan.FromSeconds(5);

    /// <summary>Plays the match the options describe, in the mode they name.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the chosen mode and logs the end of a hosted match, in a line that the two-process test reads. A load counts from the start of the match, not from the load, so its line says so.</para>
    /// <para>When to use: Once for each program run.</para>
    /// <para>Expected outcome: The number of turns played. One line is logged for each player in this process, and one for the match unless this process joined it.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="cancellationToken">Ends the match early.</param>
    /// <exception cref="ArgumentNullException">The options are null.</exception>
    /// <exception cref="System.Net.Sockets.SocketException">A host could not open its port.</exception>
    /// <exception cref="TimeoutException">A joiner found no host.</exception>
    /// <exception cref="FormatException">A joiner received a line that is not a message.</exception>
    /// <exception cref="InvalidOperationException">The host rejected a player's request.</exception>
    /// <exception cref="IOException">A player's connection ended before the match did.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled, or a host could no longer accept clients.</exception>
    public static async Task<int> RunAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        GameLog.Debug("Running a {0} match of {1} turns", options.Mode, options.Turns);
        int turnsPlayed = options.Mode switch
        {
            RunnerMode.Local => await RunLocalAsync(options, cancellationToken).ConfigureAwait(false),
            RunnerMode.Host => await HostMatch.RunAsync(options, cancellationToken).ConfigureAwait(false),
            RunnerMode.Dedicated => await DedicatedHost.RunAsync(options, cancellationToken).ConfigureAwait(false),
            _ => await JoinMatch.RunAsync(options, cancellationToken).ConfigureAwait(false),
        };
        if (options.Mode != RunnerMode.Join && turnsPlayed >= 0)
        {
            GameLog.Info(options.Load is null ? "Match finished after {0} turns" : "The run ended after turn {0} of the match", turnsPlayed);
        }

        return turnsPlayed;
    }

    /// <summary>Makes the session for a hosting mode.</summary>
    /// <remarks>
    /// <para>Purpose: Gives local and host mode the same seeded random source and commander pool.</para>
    /// <para>When to use: Once for each match, before <see cref="PlayAsync"/>.</para>
    /// <para>Expected outcome: A session that has not started.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="seats">The seat list made from the options.</param>
    /// <param name="map">The map of the match.</param>
    /// <param name="store">Keeps the opening state and each resolved turn.</param>
    /// <param name="wiring">The model-led seats and the doctrines, or null when every seat is scripted.</param>
    /// <exception cref="ArgumentOutOfRangeException">The options hold a turn count below 1.</exception>
    internal static HostSession CreateSession(RunnerOptions options, SeatList seats, GameMap map, IMatchStore store, ModelWiring? wiring = null)
    {
        AgentWars.Host.Recording.FullDetail? detail = AgentWars.Host.Recording.FullDetail.When(options.FullDetail);
        var random = AgentWars.Host.Recording.FullDetail.SourcesFor(detail);
        var match = new HostedMatch(map, seats, options.Seed, random, wiring?.Doctrines ?? default, options.Diplomacy);
        match.Adopt(match.State with { Settings = match.State.Settings with { Battles = options.Battles, Humans = options.Humans, SightCues = options.SightCues, StepLosses = options.StepLosses } });
        var commanders = new CommanderOptions { Calls = wiring?.Calls, Setups = wiring?.Setups, Board = wiring?.Board ?? new CommanderStatusBoard(null, TimeProvider.System) { LogsFailures = true } };
        return new HostSession(seats, new SessionOptions(options.Turns, wiring?.Led) { HostSeat = FirstHuman(seats), Commanders = commanders, Detail = detail, StandIn = options.StandIn.SetupFor(options.StandInKey) }, CreateCommanderPool(), match, store);
    }

    /// <summary>Names the seat whose holder may change the options during the match.</summary>
    /// <remarks>
    /// <para>Purpose: As the multiplayer document says for a dedicated host, the first human seat is the host seat.</para>
    /// <para>When to use: When a session is made.</para>
    /// <para>Expected outcome: The first human seat, or null for a match with no human.</para>
    /// <para>Exceptions: An argument null exception when the seats are missing.</para>
    /// </remarks>
    /// <param name="seats">The seats of the match.</param>
    internal static SeatId? FirstHuman(SeatList seats)
    {
        ArgumentNullException.ThrowIfNull(seats);
        return seats.Seats.FirstOrDefault(seat => seat.Kind == SeatKind.Human)?.Id;
    }

    /// <summary>Makes the pool of scripted commanders that the host's AI seats use.</summary>
    /// <remarks>
    /// <para>Purpose: The scripted commander plays every AI seat that no model leads, in the console and in the client. It needs no key and calls no model. A seat that a model leads is named in the session's options instead.</para>
    /// <para>When to use: When a session is created.</para>
    /// <para>Expected outcome: A new pool.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static CommanderPool CreateCommanderPool() => new(new ScriptedCommander(ThinkingTime), ConsultationDeadline);

    /// <summary>Creates the file of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the match's file in the folder of the options, or in the default folder, and says where it is.</para>
    /// <para>When to use: In the hosting modes, before the session is made. The caller owns the database and closes it with <c>await using</c>, so the last state is written after the match ends, fails or is cancelled.</para>
    /// <para>Expected outcome: An open database whose path was logged.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="map">The map of the match.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <exception cref="MatchStorageException">The folder or file cannot be made.</exception>
    internal static async Task<MatchDatabase> CreateDatabaseAsync(RunnerOptions options, GameMap map, CancellationToken cancellationToken)
    {
        MatchDatabase database = await MatchDatabase.CreateAsync(MatchesFolder.For(options), map, cancellationToken).ConfigureAwait(false);
        GameLog.Info("Match database: {0}", database.FilePath);
        return database;
    }

    /// <summary>Runs a session with one in-process scripted player for each given seat.</summary>
    /// <remarks>
    /// <para>Purpose: Awaits the session and its players in the order they finish, so the first failure is seen at once. However it ends, it cancels whatever still runs and waits for it, so a failed player never leaves the session waiting.</para>
    /// <para>When to use: In the hosting modes, with the human seats this process plays. Other human seats wait for clients attached elsewhere.</para>
    /// <para>Expected outcome: The number of turns played. The session and the players have ended, and <paramref name="stop"/> is cancelled.</para>
    /// </remarks>
    /// <param name="session">A session that has not started.</param>
    /// <param name="ownSeats">The human seats to play in this process, possibly none.</param>
    /// <param name="map">The map the players use to plan.</param>
    /// <param name="stop">Ends the match early when cancelled, and is cancelled here when the match ends.</param>
    /// <exception cref="OperationCanceledException">The match was cancelled.</exception>
    /// <exception cref="InvalidOperationException">The host rejected a player's request.</exception>
    /// <exception cref="IOException">The session closed a player's connection before the match ended.</exception>
    internal static async Task<int> PlayAsync(HostSession session, IEnumerable<Seat> ownSeats, GameMap map, CancellationTokenSource stop)
    {
        Task<MatchState> running = session.RunAsync(stop.Token);
        List<Task> tasks = [running];
        try
        {
            foreach (Seat seat in ownSeats)
            {
                InProcessConnection connection = InProcessConnection.Create();
                await session.AttachAsync(connection.HostEnd, stop.Token).ConfigureAwait(false);
                tasks.Add(LoggedPlayer.PlayAsync(connection.ClientEnd, seat.Id, _ => map, stop.Token));
            }

            await foreach (Task task in Task.WhenEach(tasks).ConfigureAwait(false))
            {
                await task.ConfigureAwait(false);
            }

            return (await running.ConfigureAwait(false)).TurnNumber - 1;
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            await Task.WhenAll(tasks).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>Plays a match with every seat in this process.</summary>
    /// <remarks>
    /// <para>Purpose: The local mode. Every human seat gets a scripted player, so nothing waits for a joiner.</para>
    /// <para>When to use: Through <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: The number of turns played.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="cancellationToken">Ends the match early.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    private static async Task<int> RunLocalAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        if (options.Load is not null)
        {
            return await RunLoadedAsync(options, cancellationToken).ConfigureAwait(false);
        }

        SeatList seats = SeatList.Create(options.Seats);
        GameMap map = await PackFolders.LoadAsync(options, options.MapId).ConfigureAwait(false);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await using MatchDatabase database = await CreateDatabaseAsync(options, map, cancellationToken).ConfigureAwait(false);
        using ModelWiring wiring = await ModelWiring.CreateAsync(options, seats, cancellationToken).ConfigureAwait(false);
        return await PlayAsync(CreateSession(options, seats, map, database, wiring), seats.Seats.Where(seat => seat.Kind == SeatKind.Human), map, stop).ConfigureAwait(false);
    }

    /// <summary>Plays a saved match in one process.</summary>
    /// <remarks>
    /// <para>Purpose: The local mode of <c>--load</c>: one scripted player for each active human seat, as for a new match.</para>
    /// <para>When to use: By <see cref="RunAsync"/> when the options hold a load.</para>
    /// <para>Expected outcome: The turns played, or -1 for a match that was finished and so was not played.</para>
    /// <para>Exceptions: <see cref="LoadRefusedException"/> for a load that is refused.</para>
    /// </remarks>
    /// <param name="options">The options.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    private static async Task<int> RunLoadedAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        await using LoadedParts parts = await LoadedRun.OpenAsync(options, cancellationToken).ConfigureAwait(false);
        if (parts.Session is not { } session)
        {
            return -1;
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        int turns = await PlayAsync(session, parts.ActiveHumans, parts.Opened.Map, stop).ConfigureAwait(false);
        LoadedRun.LogEnd(parts.Match!);
        return turns;
    }
}
