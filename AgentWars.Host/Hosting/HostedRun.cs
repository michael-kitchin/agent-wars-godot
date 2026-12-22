using AgentWars.Core.Logging;
using AgentWars.Core.Storage;
using AgentWars.Host.Commanders;
using AgentWars.Host.Replay;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Hosting;

/// <summary>A match that a hosted game is playing.</summary>
/// <remarks>
/// <para>Purpose: Owns the session's task, its stop signal and the match file, so that closing it ends the match and closes the file in order.</para>
/// <para>When to use: Returned by <see cref="HostedGame.StartMatchAsync"/>. The hosted game disposes it when the next lobby opens or the game closes.</para>
/// <para>Expected outcome: <see cref="Running"/> completes when the match ends, fails or is cancelled. A failure is logged once and does not leave the task.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostedRun : IAsyncDisposable
{
    /// <summary>The session.</summary>
    private readonly HostSession _session;

    /// <summary>The match file.</summary>
    private readonly MatchDatabase _database;

    /// <summary>Stops the session.</summary>
    private readonly CancellationTokenSource _stop;

    /// <summary>1 once the run was disposed, so a second disposal does nothing.</summary>
    private int _disposed;

    /// <summary>Starts the session on the thread pool.</summary>
    /// <param name="built">The session and its file.</param>
    /// <param name="lifetime">The token of the whole hosted game, which also stops this match.</param>
    internal HostedRun(BuiltMatch built, CancellationToken lifetime)
    {
        _session = built.Session;
        _database = built.Database;
        Files = new MatchFileAccess(built.Database, built.Session.Map);
        _stop = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
        Running = Task.Run(RunAsync, CancellationToken.None);
    }

    /// <summary>The session of the match.</summary>
    internal HostSession Session => _session;

    /// <summary>Gets the handle for saving a copy of the match and for reading its recorded steps.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player on the computer that hosts the match save and replay without a client message.</para>
    /// <para>When to use: By the client of the host player.</para>
    /// <para>Expected outcome: Works until the run is disposed, also after the session has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchFileAccess Files { get; }

    /// <summary>What the host player's client calls to start and stop the commanders and to change one.</summary>
    /// <remarks>
    /// <para>Purpose: Each call posts a command to the session's loop.</para>
    /// <para>When to use: From the host player's client, while the match runs.</para>
    /// <para>Expected outcome: The calls never block and never throw for a match that has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderControls Commanders => _session.Commanders;

    /// <summary>Whether the match ended by a fault.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Running"/> does not throw, so that a game in a window goes on, but a host program must report the fault in its exit code.</para>
    /// <para>When to use: After <see cref="Running"/> has completed.</para>
    /// <para>Expected outcome: False for a match that ended by its rules or was cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Failed { get; private set; }

    /// <summary>Completes when the match ends, fails or is cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller wait for the end of the match.</para>
    /// <para>When to use: Awaited by the host program and by tests.</para>
    /// <para>Expected outcome: Never faults.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task Running { get; }

    /// <summary>Ends the match and closes its file.</summary>
    /// <remarks>
    /// <para>Purpose: Cancels the session, waits for it, which says goodbye to its clients, and then closes the match file.</para>
    /// <para>When to use: When the next lobby opens, or the hosted game closes.</para>
    /// <para>Expected outcome: Nothing of the match is left running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            await Running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            return;
        }

        await _stop.CancelAsync().ConfigureAwait(false);
        await Running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await _database.DisposeAsync().ConfigureAwait(false);
        _stop.Dispose();
    }

    /// <summary>Runs the session and logs a failure once.</summary>
    private async Task RunAsync()
    {
        try
        {
            await _session.RunAsync(_stop.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            GameLog.Debug("The hosted match was cancelled");
        }
        catch (Exception exception)
        {
            Failed = true;
            if (LoggedFaults.IsMarked(exception))
            {
                GameLog.Debug("The hosted match ended by the fault logged above");
            }
            else
            {
                GameLog.Error(exception, "The hosted match failed");
            }
        }
    }
}
