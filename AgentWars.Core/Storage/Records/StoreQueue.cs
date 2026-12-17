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
    private readonly object _lock = new();

    private readonly List<MatchStep> _steps = [];

    private MatchState? _state;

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
        }
    }

    /// <summary>Takes the loose state, unless a newer one came.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the writer write it, and put it back when the write fails.</para>
    /// <para>When to use: By the writer, after the steps.</para>
    /// <para>Expected outcome: The state, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState? TakeState()
    {
        lock (_lock)
        {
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
