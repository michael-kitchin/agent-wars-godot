using Godot;

namespace HexToy.Client;

/// <summary>The one way from a worker thread back to the main thread, which can be closed for good.</summary>
/// <remarks>
/// <para>Purpose: Wraps <c>CallDeferred</c> so that no worker calls into the engine once its node has left the tree. A worker that does so while Godot shuts down crashes the process with an access violation.</para>
/// <para>When to use: Give each node that starts background work its own gate. Workers call <see cref="Post"/>, and the node calls <see cref="Close"/> in <c>_ExitTree</c>, before it cancels the work.</para>
/// <para>Expected outcome: Posted actions run on the main thread until the gate closes, and later ones are dropped.</para>
/// </remarks>
public sealed class MainThreadGate
{
    /// <summary>Guards <see cref="_isClosed"/> and every engine call the gate makes.</summary>
    /// <remarks>
    /// <para>Purpose: Makes closing wait for a post that is already in progress, so none can overlap the shutdown.</para>
    /// <para>When to use: Around every read or write of the flag.</para>
    /// <para>Expected outcome: Held only briefly, because queuing a call does not run it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _lock = new();

    /// <summary>Whether the gate has been closed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells late workers to drop their results.</para>
    /// <para>When to use: Only while holding the lock.</para>
    /// <para>Expected outcome: Starts false and never returns to false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _isClosed;

    /// <summary>Queues work to run later on the main thread.</summary>
    /// <remarks>
    /// <para>Purpose: Hands a worker's result to the scene tree through <c>CallDeferred</c>, unless the gate is closed.</para>
    /// <para>When to use: From any thread. The action must still check that its node is valid, because the node can be freed while the action waits.</para>
    /// <para>Expected outcome: The action runs once, on the main thread, during idle time, or never when the gate is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Post(Action action)
    {
        lock (_lock)
        {
            if (!_isClosed)
            {
                Callable.From(action).CallDeferred();
            }
        }
    }

    /// <summary>Closes the gate, so that later posts are dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps workers that are still stopping away from an engine that may be shutting down.</para>
    /// <para>When to use: On the main thread in <c>_ExitTree</c>. A closed gate cannot be opened again.</para>
    /// <para>Expected outcome: No worker calls the engine through this gate after the method returns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        lock (_lock)
        {
            _isClosed = true;
        }
    }
}
