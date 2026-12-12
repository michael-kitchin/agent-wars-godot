using Godot;
using HexToy.Logic;

namespace HexToy.Client;

/// <summary>Runs the board survey on a worker thread and reports back on the main thread.</summary>
/// <remarks>
/// <para>Purpose: Shows the one safe route from background work to the scene tree: the worker never touches a node, and every report returns through <c>CallDeferred</c> by way of a <see cref="MainThreadGate"/>.</para>
/// <para>When to use: It is a child of the main scene; call <see cref="Configure"/> once, then <see cref="Toggle"/> from the survey button.</para>
/// <para>Expected outcome: At most one survey runs, and <see cref="StatusChanged"/> fires only on the main thread.</para>
/// </remarks>
public sealed partial class SurveyRunner : Node
{
    /// <summary>One survey in flight, identified by reference so late reports from an older survey can be told apart.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs a survey with the cancellation source that stops it.</para>
    /// <para>When to use: Created by <see cref="Start"/>.</para>
    /// <para>Expected outcome: Disposed on the main thread once its task has ended, or left to the garbage collector when the runner leaves the tree first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Source">Cancels this survey's work; it is never disposed before the worker is done with it.</param>
    private sealed record SurveyRun(CancellationTokenSource Source);

    /// <summary>Carries the worker's results to the main thread until this node leaves the tree.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a survey that is still stopping from calling the engine during shutdown.</para>
    /// <para>When to use: For every result the worker reports.</para>
    /// <para>Expected outcome: Closed by <c>_ExitTree</c> and open before that.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MainThreadGate _mainThread = new();

    /// <summary>The board to survey.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each survey its input.</para>
    /// <para>When to use: Set by <see cref="Configure"/>.</para>
    /// <para>Expected outcome: Null until the runner is configured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HexBoard? _board;

    /// <summary>How long the survey works on each hex.</summary>
    /// <remarks>
    /// <para>Purpose: Sets how long a survey lasts.</para>
    /// <para>When to use: Set by <see cref="Configure"/>.</para>
    /// <para>Expected outcome: Zero until the runner is configured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TimeSpan _workPerHex;

    /// <summary>The survey the player may still cancel, or null when none is running.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a current report from a late one, and gives the button something to cancel.</para>
    /// <para>When to use: Only on the main thread.</para>
    /// <para>Expected outcome: Null once a survey finishes, fails or is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SurveyRun? _active;

    /// <summary>Raised on the main thread whenever the survey's status changes.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the status to the main script through a plain C# event, because a record cannot be a signal parameter.</para>
    /// <para>When to use: Subscribe with <c>+=</c> before the first <see cref="Toggle"/>.</para>
    /// <para>Expected outcome: Progress, then one of the finished, cancelled or failed texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SurveyStatus>? StatusChanged;

    /// <summary>Sets what the survey covers and how long it takes.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the runner its input without a constructor argument, because the engine creates the node.</para>
    /// <para>When to use: Once, before the first <see cref="Toggle"/>.</para>
    /// <para>Expected outcome: Later surveys use this board and work time.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The board is null.</exception>
    public void Configure(HexBoard board, TimeSpan workPerHex)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
        _workPerHex = workPerHex;
    }

    public override void _ExitTree()
    {
        // Close first, so the cancelled worker cannot call the engine while it shuts down. Then cancel without waiting.
        _mainThread.Close();
        _active?.Source.Cancel();
        _active = null;
    }

    /// <summary>Starts a survey, or cancels the one that is running.</summary>
    /// <remarks>
    /// <para>Purpose: The single entry point behind the survey button.</para>
    /// <para>When to use: On each press of the button, on the main thread.</para>
    /// <para>Expected outcome: A new survey starts, or the running one is cancelled and reported as cancelled at once.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The runner was not configured.</exception>
    public void Toggle()
    {
        if (_board is null)
        {
            throw new InvalidOperationException("Configure must run before Toggle.");
        }

        if (_active is { } running)
        {
            _active = null;
            running.Source.Cancel();
            Publish("Survey cancelled", isRunning: false);
            return;
        }

        Start(_board);
    }

    /// <summary>Begins a survey on a worker thread.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the task and leaves the main thread free.</para>
    /// <para>When to use: Only from <see cref="Toggle"/>.</para>
    /// <para>Expected outcome: Progress arrives later through deferred calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Start(HexBoard board)
    {
        var run = new SurveyRun(new CancellationTokenSource());
        _active = run;
        Publish($"Survey 0/{board.Hexes.Length}", isRunning: true);
        TimeSpan workPerHex = _workPerHex;
        _ = Task.Run(() => Execute(run, board, workPerHex));
    }

    /// <summary>Runs the survey on the worker thread and queues every result for the main thread.</summary>
    /// <remarks>
    /// <para>Purpose: The worker side of the route. It touches no node; each result is a deferred call. Cancellation is a normal result, and any other exception is queued to be logged.</para>
    /// <para>When to use: Only from the task started by <see cref="Start"/>.</para>
    /// <para>Expected outcome: A final deferred call disposes the cancellation source on the main thread, unless the runner has left the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Execute(SurveyRun run, HexBoard board, TimeSpan workPerHex)
    {
        try
        {
            BoardSurvey.Run(
                board,
                workPerHex,
                progress => _mainThread.Post(() => OnProgress(run, progress)),
                run.Source.Token);
            _mainThread.Post(() => OnFinished(run));
        }
        catch (OperationCanceledException)
        {
            // Cancelling is a normal outcome; Toggle has already reported it.
        }
        catch (Exception exception)
        {
            _mainThread.Post(() => OnFailed(run, exception));
        }
        finally
        {
            // Disposed on the main thread, after the task is done, so Toggle can never cancel a disposed source.
            _mainThread.Post(run.Source.Dispose);
        }
    }

    /// <summary>Shows progress, unless the survey was cancelled or replaced.</summary>
    /// <remarks>
    /// <para>Purpose: Ignores late reports from a survey that is no longer the active one.</para>
    /// <para>When to use: As a deferred call from the worker.</para>
    /// <para>Expected outcome: A progress status for the active survey, nothing otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnProgress(SurveyRun run, SurveyProgress progress)
    {
        if (IsInstanceValid(this) && ReferenceEquals(_active, run))
        {
            Publish($"Survey {progress.Completed}/{progress.Total}", isRunning: true);
        }
    }

    /// <summary>Shows that the survey finished.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the active survey and reports it.</para>
    /// <para>When to use: As a deferred call from the worker.</para>
    /// <para>Expected outcome: A finished status, only when the survey is still the active one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnFinished(SurveyRun run)
    {
        if (IsInstanceValid(this) && ReferenceEquals(_active, run))
        {
            _active = null;
            Publish("Survey done", isRunning: false);
        }
    }

    /// <summary>Logs a failed survey and shows that it failed.</summary>
    /// <remarks>
    /// <para>Purpose: Surfaces any exception other than cancellation, which the load check also sees.</para>
    /// <para>When to use: As a deferred call from the worker.</para>
    /// <para>Expected outcome: An error log and a failed status, the status only when the survey is still the active one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnFailed(SurveyRun run, Exception exception)
    {
        ToyLog.Error("Survey failed", exception);
        if (IsInstanceValid(this) && ReferenceEquals(_active, run))
        {
            _active = null;
            Publish("Survey failed", isRunning: false);
        }
    }

    /// <summary>Raises <see cref="StatusChanged"/> with a status.</summary>
    /// <remarks>
    /// <para>Purpose: One place that builds and raises the event.</para>
    /// <para>When to use: On the main thread only.</para>
    /// <para>Expected outcome: Every subscriber receives the status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Publish(string text, bool isRunning) => StatusChanged?.Invoke(new SurveyStatus(text, isRunning));
}
