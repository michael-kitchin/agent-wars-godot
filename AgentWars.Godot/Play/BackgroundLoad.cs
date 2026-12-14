namespace AgentWars.Godot.Play;

/// <summary>A load that runs on a worker, can be cancelled at once, and frees what it makes when it arrives late.</summary>
/// <remarks>
/// <para>Purpose: Owns the task, its cancellation and the step text that the loading screen reads. Cancel returns at once and never waits, and a result that arrives after it is passed to the callback that frees it. A new load may start while an old one is still ending.</para>
/// <para>When to use: One for each kind of load: a match start and a recording open. The main thread polls it every frame, and a worker never touches the scene tree.</para>
/// <para>Expected outcome: <see cref="Poll"/> gives the finished task once, on the main thread.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="T">What the load makes.</typeparam>
internal sealed class BackgroundLoad<T>
{
    /// <summary>Frees a result that nobody will use.</summary>
    private readonly Action<T> _free;

    /// <summary>The running load, or null.</summary>
    private Task<T>? _task;

    /// <summary>Cancels the running load. The source holds no timer, so it needs no disposal.</summary>
    private Action? _cancel;

    /// <summary>The step that the worker has reached.</summary>
    private volatile string _step = string.Empty;

    /// <summary>Creates a load.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers how to free a result that arrives after Cancel.</para>
    /// <para>When to use: Once, with the screen.</para>
    /// <para>Expected outcome: An idle load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="free">Frees a result. It runs on the thread pool.</param>
    public BackgroundLoad(Action<T> free) => _free = free;

    /// <summary>Tells whether a load is running or waits to be taken.</summary>
    /// <remarks>
    /// <para>Purpose: A second start is refused while this holds.</para>
    /// <para>When to use: Before a start, and in the frame loop.</para>
    /// <para>Expected outcome: True from <see cref="Begin"/> until the result is taken or cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRunning => _task is not null;

    /// <summary>The step the worker has reached, for the loading screen.</summary>
    /// <remarks>
    /// <para>Purpose: Read every frame while a load runs.</para>
    /// <para>When to use: By the client's frame loop.</para>
    /// <para>Expected outcome: The newest step text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Step => _step;

    /// <summary>Starts a load on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the work with a token and a way to report steps. An older load that still runs is abandoned first.</para>
    /// <para>When to use: When Start or a recording is chosen.</para>
    /// <para>Expected outcome: <see cref="IsRunning"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="firstStep">The step text before the worker reports one.</param>
    /// <param name="work">The work. It gets the token and a function that sets the step text.</param>
    public void Begin(string firstStep, Func<CancellationToken, Action<string>, Task<T>> work)
    {
        Cancel();
        _step = firstStep;
        CancellationTokenSource source = new();
        _cancel = source.Cancel;
        CancellationToken token = source.Token;
        _task = Task.Run(() => work(token, text => _step = text), token);
    }

    /// <summary>Takes the load once it has finished.</summary>
    /// <remarks>
    /// <para>Purpose: The main thread finishes the load without waiting for it.</para>
    /// <para>When to use: Every frame while <see cref="IsRunning"/>.</para>
    /// <para>Expected outcome: The finished task once, which may be faulted or cancelled, and null while it runs or when idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task<T>? Poll()
    {
        if (_task is not { IsCompleted: true } done)
        {
            return null;
        }

        _task = null;
        _cancel = null;
        return done;
    }

    /// <summary>Cancels the running load and frees what it makes, whenever it ends.</summary>
    /// <remarks>
    /// <para>Purpose: A load that finishes after Cancel must not leave a match or an open pack behind. The main thread does not wait for it.</para>
    /// <para>When to use: On Cancel, on exit and before a new load.</para>
    /// <para>Expected outcome: Nothing runs for the caller, and a late result is freed on the thread pool.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Cancel()
    {
        _cancel?.Invoke();
        _cancel = null;
        if (_task is { } task)
        {
            Action<T> free = _free;
            _ = task.ContinueWith(
                done =>
                {
                    if (done.IsCompletedSuccessfully)
                    {
                        free(done.Result);
                    }
                },
                TaskScheduler.Default);
        }

        _task = null;
    }
}
