using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Records;

/// <summary>What waits to be written: whole steps in order, and the newest loose state.</summary>
/// <remarks>
/// <para>Purpose: Lets a step leave the list only through its own successful write, while a loose state may be replaced by a newer one.</para>
/// <para>When to use: By the match database, from the session's thread and from the writer's thread.</para>
/// <para>Expected outcome: One lock guards both. An appended step discards an older loose state, and a state stored after a step is written after it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StoreQueue
{
    /// <summary>Guards everything below, because the session adds while the writer takes.</summary>
    private readonly object _lock = new();

    /// <summary>The steps that wait, oldest first.</summary>
    private readonly List<MatchStep> _steps = [];

    /// <summary>The newest loose state that waits, or null. It is always newer than every step that waits.</summary>
    private MatchState? _state;

    /// <summary>Whether the last write failed and none has worked since.</summary>
    private bool _failing;

    /// <summary>Completed when the list is short enough again, or null while nobody waits.</summary>
    private TaskCompletionSource? _room;

    /// <summary>The length that <see cref="_room"/> waits for.</summary>
    private int _roomLimit;

    /// <summary>How many steps wait.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the database warn when the writer falls far behind.</para>
    /// <para>When to use: After an append.</para>
    /// <para>Expected outcome: The count at this moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StepCount
    {
        get
        {
            lock (_lock)
            {
                return _steps.Count;
            }
        }
    }

    /// <summary>Puts a step at the end of the list.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every turn, where a loose state keeps only the newest.</para>
    /// <para>When to use: By <see cref="IMatchStore.Append"/>.</para>
    /// <para>Expected outcome: The step waits behind the earlier ones, and a loose state older than it is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <returns>How many steps wait now.</returns>
    public int Append(MatchStep step)
    {
        lock (_lock)
        {
            _steps.Add(step);
            _state = null;
            return _steps.Count;
        }
    }

    /// <summary>Keeps a loose state as the newest one to write.</summary>
    /// <remarks>
    /// <para>Purpose: A change inside a turn needs no step of its own.</para>
    /// <para>When to use: By <see cref="IMatchStore.Store"/>.</para>
    /// <para>Expected outcome: Any older loose state is replaced. It is written after the waiting steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public void Keep(MatchState state)
    {
        lock (_lock)
        {
            _state = state;
        }
    }

    /// <summary>Gives the oldest waiting step without removing it.</summary>
    /// <remarks>
    /// <para>Purpose: A step leaves only after its write succeeded.</para>
    /// <para>When to use: By the writer.</para>
    /// <para>Expected outcome: The step, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchStep? Head()
    {
        lock (_lock)
        {
            return _steps.Count > 0 ? _steps[0] : null;
        }
    }

    /// <summary>Removes the oldest step after it was written.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the step's wait.</para>
    /// <para>When to use: Only after the commit of that step.</para>
    /// <para>Expected outcome: The next step is the head.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Done()
    {
        lock (_lock)
        {
            _steps.RemoveAt(0);
            _failing = false;
            if (_steps.Count <= _roomLimit)
            {
                Release();
            }
        }
    }

    /// <summary>Notes that a write failed.</summary>
    /// <remarks>
    /// <para>Purpose: A match must go on when its file cannot be written, so nobody may wait for room then.</para>
    /// <para>When to use: By the writer, after a failed write and when it stops.</para>
    /// <para>Expected outcome: Who waits goes on, and nobody waits again until a step was written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Failed()
    {
        lock (_lock)
        {
            _failing = true;
            Release();
        }
    }

    /// <summary>Gives a task that ends when at most a number of steps wait.</summary>
    /// <remarks>
    /// <para>Purpose: Slows a session that resolves turns faster than the disk takes them.</para>
    /// <para>When to use: By <see cref="IMatchStore.WaitForRoomAsync"/>, for one waiting session.</para>
    /// <para>Expected outcome: A completed task when the list is short enough or the writes fail.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="limit">How many steps may still wait.</param>
    public Task WhenAtMostAsync(int limit)
    {
        lock (_lock)
        {
            if (_failing || _steps.Count <= limit)
            {
                return Task.CompletedTask;
            }

            _roomLimit = limit;
            _room ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return _room.Task;
        }
    }

    /// <summary>Lets who waits for room go on.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by a successful and a failed write.</para>
    /// <para>When to use: Only under the lock.</para>
    /// <para>Expected outcome: The waiting task, if any, completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Release()
    {
        _room?.TrySetResult();
        _room = null;
    }

    /// <summary>Takes the loose state, unless a step waits.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the writer write it, and put it back when the write fails. A step that came since the writer looked is older than the state, so the state stays until that step is written. Written first, it would be replaced by the older step.</para>
    /// <para>When to use: By the writer, after the steps.</para>
    /// <para>Expected outcome: The state, or null when there is none or a step waits. The step's own wake brings the writer back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState? TakeState()
    {
        lock (_lock)
        {
            if (_steps.Count > 0)
            {
                return null;
            }

            MatchState? state = _state;
            _state = null;
            return state;
        }
    }

    /// <summary>Puts a state back after a failed write, unless a newer one came.</summary>
    /// <remarks>
    /// <para>Purpose: A failed write must not lose the state.</para>
    /// <para>When to use: By the writer.</para>
    /// <para>Expected outcome: The state waits again, unless a newer state or step came meanwhile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public void Return(MatchState state)
    {
        lock (_lock)
        {
            _state ??= _steps.Count == 0 ? state : null;
        }
    }

    /// <summary>The turns of the steps that still wait.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the database log what a close could not write.</para>
    /// <para>When to use: At the close.</para>
    /// <para>Expected outcome: One number for each step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int[] WaitingTurns()
    {
        lock (_lock)
        {
            return [.. _steps.Select(step => step.State.TurnNumber)];
        }
    }
}
