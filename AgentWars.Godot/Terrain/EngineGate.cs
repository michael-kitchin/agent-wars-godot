namespace AgentWars.Godot.Terrain;

/// <summary>Lets a worker make engine calls only while the program is not closing.</summary>
/// <remarks>
/// <para>Purpose: A worker thread that creates an <c>Image</c> while Godot shuts down can crash the engine. Each such call runs under a lock after a check of a closed flag and the cancellation, and closing sets the flag under the same lock, so closing waits for one call at most. Work that makes no engine call stays outside the lock.</para>
/// <para>When to use: Make one for each view that loads on a worker, call <see cref="TryRun"/> for each engine call, and call <see cref="Close"/> in <c>_ExitTree</c> before cancelling the work.</para>
/// <para>Expected outcome: No engine call starts after <see cref="Close"/> returns.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class EngineGate
{
    /// <summary>The lock that engine calls and closing share.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the closed flag and the calls mutually exclusive.</para>
    /// <para>When to use: By <see cref="TryRun"/> and <see cref="Close"/>.</para>
    /// <para>Expected outcome: An object nobody else locks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _lock = new();

    /// <summary>Whether the gate is closed.</summary>
    /// <remarks>
    /// <para>Purpose: Set once, under the lock.</para>
    /// <para>When to use: By <see cref="TryRun"/>.</para>
    /// <para>Expected outcome: False until <see cref="Close"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _closed;

    /// <summary>Runs an engine call if the gate is open and the work is not cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: The only way a worker touches the engine.</para>
    /// <para>When to use: For each engine call on a worker.</para>
    /// <para>Expected outcome: The call's result, or the default when the gate was closed or cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="call">The engine call.</param>
    /// <param name="cancellation">The work's cancellation.</param>
    public T? TryRun<T>(Func<T> call, CancellationToken cancellation)
    {
        lock (_lock)
        {
            return _closed || cancellation.IsCancellationRequested ? default : call();
        }
    }

    /// <summary>Closes the gate.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for a running call and stops later ones.</para>
    /// <para>When to use: In <c>_ExitTree</c>, before cancelling the work.</para>
    /// <para>Expected outcome: No engine call runs after it returns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        lock (_lock)
        {
            _closed = true;
        }
    }
}
