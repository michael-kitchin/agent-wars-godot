using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>A store that passes every write on and keeps a short line for each.</summary>
/// <remarks>
/// <para>Purpose: Lets a failed comparison say what the loaded run wrote, as the uninterrupted run's operations say what it wrote.</para>
/// <para>When to use: Around the file of a loaded run.</para>
/// <para>Expected outcome: Every call reaches the inner store, and <see cref="Lines"/> holds the turn, battle and queue of each write.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="inner">The store that does the writing.</param>
internal sealed class TracingStore(IMatchStore inner) : IMatchStore
{
    /// <summary>Guards the list, because the session writes from several tasks.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the lines in order.</para>
    /// <para>When to use: Around every use of the list.</para>
    /// <para>Expected outcome: One writer at a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lock _gate = new();

    /// <summary>The lines written so far.</summary>
    /// <remarks>
    /// <para>Purpose: The trace itself.</para>
    /// <para>When to use: Read after the run.</para>
    /// <para>Expected outcome: One line for each write.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<string> _lines = [];

    /// <summary>The writes themselves, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test load the file of a loaded run again from one of its own writes.</para>
    /// <para>When to use: Read after the run.</para>
    /// <para>Expected outcome: One entry for each write, with the step when it was an append.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<StoredOperation> _operations = [];

    /// <summary>Gets a copy of the lines.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the trace safely.</para>
    /// <para>When to use: After the run.</para>
    /// <para>Expected outcome: The lines in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (_gate)
            {
                return [.. _lines];
            }
        }
    }

    /// <summary>Gets a copy of the writes.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the writes safely.</para>
    /// <para>When to use: After the run.</para>
    /// <para>Expected outcome: The writes in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<StoredOperation> Operations
    {
        get
        {
            lock (_gate)
            {
                return [.. _operations];
            }
        }
    }

    /// <inheritdoc />
    public void Store(MatchState state)
    {
        Note("store", state, null);
        inner.Store(state);
    }

    /// <inheritdoc />
    public void Append(MatchStep recorded)
    {
        ArgumentNullException.ThrowIfNull(recorded);
        Note("step", recorded.State, recorded);
        inner.Append(recorded);
    }

    /// <inheritdoc />
    public Task WaitForRoomAsync(CancellationToken cancellationToken) => inner.WaitForRoomAsync(cancellationToken);

    /// <inheritdoc />
    public Task<T> ReadRecordsAsync<T>(Func<MatchRecordReader, T> read, CancellationToken cancellationToken) => inner.ReadRecordsAsync(read, cancellationToken);

    /// <summary>Describes a state in one line.</summary>
    /// <remarks>
    /// <para>Purpose: Names the facts that a battle test cares about.</para>
    /// <para>When to use: By <see cref="Store"/> and <see cref="Append"/>.</para>
    /// <para>Expected outcome: The kind of write, the turn, the phase, the open battle with its beat, and the number of waiting battles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">Whether the write was a store or a step.</param>
    /// <param name="state">The state that the write left.</param>
    /// <param name="step">The step when the write was an append.</param>
    private void Note(string kind, MatchState state, MatchStep? step)
    {
        string line = $"{kind} turn {state.TurnNumber} {state.Phase} battle {(state.Battle is { } battle ? $"{battle.Hex} beat {battle.Beat}" : "none")} waiting {state.ChosenBattles.Length}";
        lock (_gate)
        {
            _lines.Add(line);
            _operations.Add(new StoredOperation(step, state));
        }
    }
}
