using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Hosting;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Runs a hosted game with no window and no player of its own.</summary>
/// <remarks>
/// <para>Purpose: The dedicated mode. It opens a lobby from the settings file, lets the people who join gather in it, plays the match that the person in control starts, and ends with the match. A stop, from Ctrl+C or the system, says goodbye and finishes the match file before the program ends.</para>
/// <para>When to use: Through <see cref="MatchRunner.RunAsync"/>, in <see cref="RunnerMode.Dedicated"/>.</para>
/// <para>Expected outcome: The program waits in the lobby, keeps running when everybody leaves, and returns when the match has ended and its last messages are out.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> after a stop, once the goodbyes and the file are done.</para>
/// </remarks>
internal static class DedicatedHost
{
    /// <summary>The longest that the end of a match waits for its last messages.</summary>
    /// <remarks>
    /// <para>Purpose: A client that does not read must not keep the program from ending.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: 30 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly TimeSpan EndLimit = TimeSpan.FromSeconds(30);

    /// <summary>The longest that a stop may take.</summary>
    /// <remarks>
    /// <para>Purpose: Windows ends the program about 5 seconds after its console window is closed, so the goodbye and the match file must be done well inside that.</para>
    /// <para>When to use: By <see cref="RunAsync"/> when it is cancelled.</para>
    /// <para>Expected outcome: 4 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly TimeSpan StopLimit = TimeSpan.FromSeconds(4);

    /// <summary>Plays the hosted game that the options describe.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: Once for each program run.</para>
    /// <para>Expected outcome: 0 turns for a normal end, or -1 when a loaded match was finished and so not played.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> after a stop. <see cref="LoadRefusedException"/> for a match file that is refused. <see cref="System.Net.Sockets.SocketException"/> when the port is busy.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="cancellationToken">Stops the host.</param>
    /// <param name="listening">Called with the port once the door is open, so a test that asked for port 0 can find it.</param>
    public static async Task<int> RunAsync(RunnerOptions options, CancellationToken cancellationToken, Action<int>? listening = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        DedicatedSettings settings = (options.Dedicated ?? throw new ArgumentException("The options hold no dedicated settings.", nameof(options))).Settings;
        using ModelShelf? shelf = await ShelfAsync(options, cancellationToken).ConfigureAwait(false);
        HostedLobby? lobby = await MakeLobbyAsync(options, shelf, cancellationToken).ConfigureAwait(false);
        if (lobby is null)
        {
            return -1;
        }

        if (settings.Listen == ListenScope.EveryNetwork && options.Dedicated!.Password is null)
        {
            GameLog.Info("Listening on every network with no password. {0}", ConnectionWarning.Text);
        }

        var game = new HostedGame();
        try
        {
            game.BeginLobby(lobby);
            int port;
            try
            {
                port = await game.OpenAsync(settings.Port, options.Dedicated!.Password, settings.Listen, cancellationToken).ConfigureAwait(false);
            }
            catch (System.Net.Sockets.SocketException exception)
            {
                throw ListenRefusedException.From(exception, settings.Port);
            }

            GameLog.Info("Listening on port {0}", port);
            listening?.Invoke(port);
            await PlayAsync(game, cancellationToken).ConfigureAwait(false);
            return 0;
        }
        catch (OperationCanceledException)
        {
            GameLog.Info("Stopping: saying goodbye and finishing the match file");
            await CloseAsync(game, StopLimit).ConfigureAwait(false);
            throw;
        }
        finally
        {
            await CloseAsync(game, EndLimit).ConfigureAwait(false);
        }
    }

    /// <summary>Waits for the start and the end of each match until one ends by its own rules.</summary>
    private static async Task PlayAsync(HostedGame game, CancellationToken cancellationToken)
    {
        HostedRun? run;
        do
        {
            // A start that could not be built returns to the lobby and says so to the players, so the wait goes on.
            run = await game.StartMatchAsync(cancellationToken).ConfigureAwait(false);
        }
        while (run is null);

        GameLog.Info("The match has started");
        await run.Running.WaitAsync(cancellationToken).ConfigureAwait(false);
        if (run.Failed)
        {
            var failure = new InvalidOperationException("The match ended by a fault, which is logged above.");
            LoggedFaults.Mark(failure);
            throw failure;
        }

        GameLog.Info("The match ended");
    }

    /// <summary>Closes the game with a limit, so that a client that does not read cannot hold the program.</summary>
    private static async Task CloseAsync(HostedGame game, TimeSpan limit)
    {
        try
        {
            await game.CloseAsync().WaitAsync(limit).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            GameLog.Info("The close took longer than {0} seconds, so the program ends without waiting", (int)limit.TotalSeconds);
        }
    }

    /// <summary>Makes the lobby, or finds that a loaded match is finished.</summary>
    private static async Task<HostedLobby?> MakeLobbyAsync(RunnerOptions options, ModelShelf? shelf, CancellationToken cancellationToken)
    {
        string folder = PackFolders.Find(options);
        if (options.Load is not { } load)
        {
            return DedicatedLobby.ForNew(options, GameMapLoader.ReadSummary(folder, options.MapId), shelf);
        }

        OpenedMatch opened = await LoadedRun.OpenFileAsync(options, load, cancellationToken).ConfigureAwait(false);
        if (opened.State.Phase == MatchPhase.Ended)
        {
            GameLog.Info("The match ended on turn {0}: {1}", opened.State.TurnNumber, opened.State.Result?.Reason);
            GameLog.Info("The match is finished and cannot be played on");
            await opened.DiscardAsync().ConfigureAwait(false);
            return null;
        }

        try
        {
            return DedicatedLobby.ForLoaded(options, opened, GameMapLoader.ReadSummary(folder, opened.Map.Profile.Id), shelf);
        }
        catch
        {
            await opened.DiscardAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Makes the shelf of the model service when a seat or the stand-in needs a model, and loads the model list.</summary>
    private static async Task<ModelShelf?> ShelfAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        DedicatedSettings settings = options.Dedicated!.Settings;
        bool modelsNamed = settings.Seats.Any(seat => seat.Commander.Model is not null) || settings.StandIn.UsesModel || options.Load is not null;
        ApiKey? key = RunnerOptions.TryReadKey(options.EnvironmentReader, out _);
        if (!modelsNamed || key is null)
        {
            return null;
        }

        var shelf = new ModelShelf(options.ModelServiceAddress);
        try
        {
            // The list is a courtesy: when it cannot be loaded, the commanders still play with what each model reports.
            _ = await shelf.RefreshAsync(key, cancellationToken).ConfigureAwait(false);
            return shelf;
        }
        catch
        {
            shelf.Dispose();
            throw;
        }
    }
}
