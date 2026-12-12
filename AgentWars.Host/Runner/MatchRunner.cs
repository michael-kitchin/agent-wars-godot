using AgentWars.Core.Commanders;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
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
    /// <para>Purpose: Makes AI seats take real time.</para>
    /// <para>When to use: Used when the commander is made.</para>
    /// <para>Expected outcome: Twenty milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan ThinkingTime = TimeSpan.FromMilliseconds(20);

    /// <summary>How long a consultation may take.</summary>
    /// <remarks>
    /// <para>Purpose: Settles a stuck commander.</para>
    /// <para>When to use: Used when the pool is made.</para>
    /// <para>Expected outcome: Five seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan ConsultationDeadline = TimeSpan.FromSeconds(5);

    /// <summary>Plays the match the options describe.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the session and one scripted player for each human seat, and waits for all of them so the first failure is seen at once. A failed player never leaves the session waiting, because the rest are cancelled.</para>
    /// <para>When to use: Once for each program run.</para>
    /// <para>Expected outcome: The number of turns played. One line is logged for each player and one for the match.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="cancellationToken">Ends the match early.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<int> RunAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        GameLog.Debug("Running a {0} match of {1} turns", options.Mode, options.Turns);
        SeatList seats = SeatList.Create(options.Seats);
        var pool = new CommanderPool(new ScriptedCommander(ThinkingTime), ConsultationDeadline);
        var session = new HostSession(seats, options.Turns, pool, new SeededRandomSource(options.Seed));
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<GameState> running = session.RunAsync(stop.Token);
        List<Task> tasks = [running];
        try
        {
            foreach (Seat seat in seats.Seats.Where(seat => seat.Kind == SeatKind.Human))
            {
                InProcessConnection connection = InProcessConnection.Create();
                await session.AttachAsync(connection.HostEnd, stop.Token).ConfigureAwait(false);
                tasks.Add(PlayAsync(connection.ClientEnd, seat.Id, stop.Token));
            }

            await foreach (Task task in Task.WhenEach(tasks).ConfigureAwait(false))
            {
                await task.ConfigureAwait(false);
            }
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            await Task.WhenAll(tasks).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        int turnsPlayed = (await running.ConfigureAwait(false)).TurnNumber - 1;
        GameLog.Info("Match finished after {0} turns", turnsPlayed);
        return turnsPlayed;
    }

    /// <summary>Plays one scripted seat and logs how it ended.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each player's result its own log line.</para>
    /// <para>When to use: Started by <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: The line reads "seat1 finished 10 turns".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="transport">The player's end of the connection.</param>
    /// <param name="seat">The seat to play.</param>
    /// <param name="cancellationToken">Ends the player early.</param>
    private static async Task PlayAsync(ITransport<ClientMessage, HostMessage> transport, SeatId seat, CancellationToken cancellationToken)
    {
        SeatView final = await ScriptedPlayer.PlayAsync(transport, seat, cancellationToken).ConfigureAwait(false);
        GameLog.Info("{0} finished {1} turns", seat, final.TurnNumber - 1);
    }
}
