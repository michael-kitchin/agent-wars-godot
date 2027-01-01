using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Host.Connections;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Hosts a match and accepts clients over a loopback socket.</summary>
/// <remarks>
/// <para>Purpose: The host mode. This process owns the session, plays the first human seat itself, and leaves the other human seats for joiners.</para>
/// <para>When to use: Called by <see cref="MatchRunner"/>.</para>
/// <para>Expected outcome: The match plays to the end while the listener keeps accepting, so a seat can be reclaimed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HostMatch
{
    /// <summary>Runs the match with a listener.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the port, plays the first human seat here if there is one, and accepts joiners until the match ends.</para>
    /// <para>When to use: Through <see cref="MatchRunner.RunAsync"/>, in host mode.</para>
    /// <para>Expected outcome: The number of turns played. The port is closed again.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="cancellationToken">Ends the match early.</param>
    /// <exception cref="ListenRefusedException">The port is in use or cannot be opened.</exception>
    /// <exception cref="MatchStorageException">The match file cannot be made.</exception>
    /// <exception cref="InvalidOperationException">The session rejected this process's own player, such as when a joiner had already claimed its seat.</exception>
    /// <exception cref="IOException">The session failed and closed this process's own player.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<int> RunAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        GameLog.Debug("Hosting on port {0}", options.Port);
        if (options.Load is not null)
        {
            return await RunLoadedAsync(options, cancellationToken).ConfigureAwait(false);
        }

        SeatList seats = SeatList.Create(options.Seats);
        GameMap map = await PackFolders.LoadAsync(options, options.MapId).ConfigureAwait(false);
        using SocketListener listener = Listen(options);
        using var certificate = HostCertificate.Create(TimeProvider.System);
        // The listener comes first, so a busy port leaves no empty match file.
        await using MatchDatabase database = await MatchRunner.CreateDatabaseAsync(options, map, cancellationToken).ConfigureAwait(false);
        using ModelWiring wiring = await ModelWiring.CreateAsync(options, seats, cancellationToken).ConfigureAwait(false);
        HostSession session = MatchRunner.CreateSession(options, seats, map, database, wiring);
        ConnectionGate gate = HostGates.Create(options, map.Profile.Id, session.Players);
        gate.SeatOpen = () => session.AnySeatOpen;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task accepting = SocketAccepting.AcceptAllAsync(listener, certificate, gate, session, stop);

        // Said only now, because a joiner that reads it connects at once and needs somebody to answer.
        GameLog.Info("Listening on port {0}", listener.Port);
        try
        {
            return await MatchRunner.PlayAsync(session, seats.Seats.Where(seat => seat.Kind == SeatKind.Human).Take(1), map, stop).ConfigureAwait(false);
        }
        finally
        {
            // The end of the match cancels the accept loop, so its cancellation is not a failure to report.
            await stop.CancelAsync().ConfigureAwait(false);
            await accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>Opens the listener, or says in one sentence why it cannot be opened.</summary>
    /// <remarks>
    /// <para>Purpose: A busy or refused port is a sentence for the operator, not a socket exception with its stack.</para>
    /// <para>When to use: Before anything else is made, so a refused port leaves no match file.</para>
    /// <para>Expected outcome: The listener.</para>
    /// <para>Exceptions: <see cref="ListenRefusedException"/> when the port is in use or refused.</para>
    /// </remarks>
    /// <param name="options">The options.</param>
    private static SocketListener Listen(RunnerOptions options)
    {
        try
        {
            return new SocketListener(options.Port, options.Network.Listen);
        }
        catch (System.Net.Sockets.SocketException exception)
        {
            throw ListenRefusedException.From(exception, options.Port);
        }
    }

    /// <summary>Hosts a saved match.</summary>
    /// <remarks>
    /// <para>Purpose: The host mode of <c>--load</c>: the host plays the first active human seat itself, and the others join over the socket.</para>
    /// <para>When to use: By <see cref="RunAsync"/> when the options hold a load.</para>
    /// <para>Expected outcome: The turns played, or -1 for a match that was finished and so was not played. The listener comes first, so a busy port leaves no copy of the file.</para>
    /// <para>Exceptions: <see cref="LoadRefusedException"/> for a load that is refused.</para>
    /// </remarks>
    /// <param name="options">The options.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    private static async Task<int> RunLoadedAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        using SocketListener listener = Listen(options);
        using var certificate = HostCertificate.Create(TimeProvider.System);
        await using LoadedParts parts = await LoadedRun.OpenAsync(options, cancellationToken).ConfigureAwait(false);
        if (parts.Session is not { } session)
        {
            return -1;
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        ConnectionGate gate = HostGates.Create(options, parts.Opened.Map.Profile.Id, session.Players);
        gate.SeatOpen = () => session.AnySeatOpen;
        Task accepting = SocketAccepting.AcceptAllAsync(listener, certificate, gate, session, stop);

        // Said only now, because a joiner that reads it connects at once and needs somebody to answer.
        GameLog.Info("Listening on port {0}", listener.Port);
        try
        {
            int turns = await MatchRunner.PlayAsync(session, parts.ActiveHumans.Take(1), parts.Opened.Map, stop).ConfigureAwait(false);
            LoadedRun.LogEnd(parts.Match!);
            return turns;
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            await accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }
}
