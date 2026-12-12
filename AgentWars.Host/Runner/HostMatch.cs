using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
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
    /// <para>Purpose: Logs the port, plays the first human seat here, and accepts joiners until the match ends.</para>
    /// <para>When to use: Called by <see cref="MatchRunner.RunAsync"/>.</para>
    /// <para>Expected outcome: The turns played.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="cancellationToken">Ends the match early.</param>
    public static async Task<int> RunAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        GameLog.Debug("Hosting on port {0}", options.Port);
        HostSession session = MatchRunner.CreateSession(options);
        using var listener = new SocketListener(options.Port);
        GameLog.Info("Listening on port {0}", listener.Port);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<GameState> running = session.RunAsync(stop.Token);
        Task accepting = AcceptAllAsync(listener, session, stop);
        List<Task> tasks = [running];
        try
        {
            if (SeatList.Create(options.Seats).Seats.FirstOrDefault(seat => seat.Kind == SeatKind.Human) is { } own)
            {
                InProcessConnection connection = InProcessConnection.Create();
                await session.AttachAsync(connection.HostEnd, stop.Token).ConfigureAwait(false);
                tasks.Add(LoggedPlayer.PlayAsync(connection.ClientEnd, own.Id, stop.Token));
            }

            await MatchRunner.AwaitAllAsync(tasks, stop).ConfigureAwait(false);
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            await accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        return (await running.ConfigureAwait(false)).TurnNumber - 1;
    }

    /// <summary>Accepts clients and attaches each one until the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: A seat can be reclaimed during the match. If the listener itself fails, the error is logged and the match is cancelled.</para>
    /// <para>When to use: Started by <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: Ends quietly when the match ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="listener">The listener.</param>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="stop">Ends the match if the listener fails, and tells this loop when the match is over.</param>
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
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // The match ended, which is the normal way to stop accepting, so it is not logged as an error.
            GameLog.Debug("Stopped accepting clients");
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException or InvalidOperationException)
        {
            GameLog.Error(exception, "The listener failed, so the match is cancelled");
            await stop.CancelAsync().ConfigureAwait(false);
        }
    }
}
