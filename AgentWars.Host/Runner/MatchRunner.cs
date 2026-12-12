using AgentWars.Core.Commanders;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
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

    /// <summary>Plays the match the options describe, in the mode they name.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the session and one scripted player for each seat this process plays, and waits for all of them so the first failure is seen at once. A failed player never leaves the session waiting, because the rest are cancelled.</para>
    /// <para>When to use: Once for each program run.</para>
    /// <para>Expected outcome: The number of turns played. One line is logged for each player in this process.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="cancellationToken">Ends the match early.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled, or the listener failed.</exception>
    /// <exception cref="TimeoutException">A joiner found no host.</exception>
    public static async Task<int> RunAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        GameLog.Debug("Running a {0} match of {1} turns", options.Mode, options.Turns);
        int turnsPlayed = options.Mode switch
        {
            RunnerMode.Local => await RunLocalAsync(options, cancellationToken).ConfigureAwait(false),
            RunnerMode.Host => await HostMatch.RunAsync(options, cancellationToken).ConfigureAwait(false),
            _ => await JoinMatch.RunAsync(options, cancellationToken).ConfigureAwait(false),
        };
        if (options.Mode != RunnerMode.Join)
        {
            GameLog.Info("Match finished after {0} turns", turnsPlayed);
        }

        return turnsPlayed;
    }

    /// <summary>Makes the session for a hosting mode.</summary>
    /// <remarks>
    /// <para>Purpose: Gives local and host mode the same seeded random source and commander pool.</para>
    /// <para>When to use: Called by the hosting modes.</para>
    /// <para>Expected outcome: A session that has not started.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    internal static HostSession CreateSession(RunnerOptions options)
    {
        var pool = new CommanderPool(new ScriptedCommander(ThinkingTime), ConsultationDeadline);
        return new HostSession(SeatList.Create(options.Seats), options.Turns, pool, new SeededRandomSource(options.Seed));
    }

    /// <summary>Waits for tasks so the first failure is seen at once.</summary>
    /// <remarks>
    /// <para>Purpose: A failed player must never leave the session waiting.</para>
    /// <para>When to use: Called by the hosting modes.</para>
    /// <para>Expected outcome: Returns when all have finished, or throws the first failure after cancelling and draining the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tasks">The session and the players of this process.</param>
    /// <param name="stop">Cancels the rest when one task fails.</param>
    internal static async Task AwaitAllAsync(IReadOnlyCollection<Task> tasks, CancellationTokenSource stop)
    {
        try
        {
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
    }

    /// <summary>Plays a match in this process.</summary>
    /// <remarks>
    /// <para>Purpose: Attaches one scripted player for each human seat over an in-process pair.</para>
    /// <para>When to use: Called by <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: The turns played.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="cancellationToken">Ends the match early.</param>
    private static async Task<int> RunLocalAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        HostSession session = CreateSession(options);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<GameState> running = session.RunAsync(stop.Token);
        List<Task> tasks = [running];
        foreach (Seat seat in SeatList.Create(options.Seats).Seats.Where(seat => seat.Kind == SeatKind.Human))
        {
            InProcessConnection connection = InProcessConnection.Create();
            await session.AttachAsync(connection.HostEnd, stop.Token).ConfigureAwait(false);
            tasks.Add(LoggedPlayer.PlayAsync(connection.ClientEnd, seat.Id, stop.Token));
        }

        await AwaitAllAsync(tasks, stop).ConfigureAwait(false);
        return (await running.ConfigureAwait(false)).TurnNumber - 1;
    }
}
