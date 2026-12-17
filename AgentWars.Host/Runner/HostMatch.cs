using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Host.Protocol;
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
    /// <exception cref="System.Net.Sockets.SocketException">The port is in use or cannot be opened.</exception>
    /// <exception cref="MatchStorageException">The match file cannot be made.</exception>
    /// <exception cref="InvalidOperationException">The session rejected this process's own player, such as when a joiner had already claimed its seat.</exception>
    /// <exception cref="IOException">The session failed and closed this process's own player.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled, or the listener failed during the match.</exception>
    public static async Task<int> RunAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        GameLog.Debug("Hosting on port {0}", options.Port);
        if (options.Load is not null)
        {
            return await RunLoadedAsync(options, cancellationToken).ConfigureAwait(false);
        }

        SeatList seats = SeatList.Create(options.Seats);
        GameMap map = await PackFolders.LoadAsync(options, options.MapId).ConfigureAwait(false);
        using var listener = new SocketListener(options.Port);
        GameLog.Info("Listening on port {0}", listener.Port);
        // The listener comes first, so a busy port leaves no empty match file.
        await using MatchDatabase database = await MatchRunner.CreateDatabaseAsync(options, map, cancellationToken).ConfigureAwait(false);
        using ModelWiring wiring = await ModelWiring.CreateAsync(options, seats, cancellationToken).ConfigureAwait(false);
        HostSession session = MatchRunner.CreateSession(options, seats, map, database, wiring);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task accepting = AcceptAllAsync(listener, session, stop);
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
        using var listener = new SocketListener(options.Port);
        GameLog.Info("Listening on port {0}", listener.Port);
        await using LoadedParts parts = await LoadedRun.OpenAsync(options, cancellationToken).ConfigureAwait(false);
        if (parts.Session is not { } session)
        {
            return -1;
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task accepting = AcceptAllAsync(listener, session, stop);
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

    /// <summary>Accepts clients and attaches each one until the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps accepting for the whole match, so a seat can be reclaimed. If accepting itself fails, the error is logged and the match is cancelled, because nobody could join any more.</para>
    /// <para>When to use: Started by <see cref="RunAsync"/>, which ignores the cancellation that ends it.</para>
    /// <para>Expected outcome: It runs until the match ends or is cancelled, or accepting fails.</para>
    /// </remarks>
    /// <param name="listener">The listener.</param>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="stop">Ends the match if the listener fails, and tells this loop when the match is over.</param>
    /// <exception cref="OperationCanceledException">The match ended or was cancelled.</exception>
    private static async Task AcceptAllAsync(SocketListener listener, HostSession session, CancellationTokenSource stop)
    {
        try
        {
            while (true)
            {
                ITransport<HostMessage, ClientMessage> transport = await listener.AcceptAsync(stop.Token).ConfigureAwait(false);
                await session.AttachAsync(transport, stop.Token).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            GameLog.Error(exception, "The listener failed, so the match is cancelled");
            await stop.CancelAsync().ConfigureAwait(false);
        }
    }
}
