using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;

namespace AgentWars.Host.Tests.Support;

/// <summary>A match store that keeps every state it is given in a list.</summary>
/// <remarks>
/// <para>Purpose: Lets session tests see what a session stores without any file.</para>
/// <para>When to use: Given to a session by <see cref="SessionTestHarness"/>.</para>
/// <para>Expected outcome: <see cref="States"/> holds the states in the order they were stored.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordingMatchStore : IMatchStore
{
    /// <summary>Guards the list.</summary>
    /// <remarks>
    /// <para>Purpose: The session stores from a pool thread while a test reads.</para>
    /// <para>When to use: Around every read and write.</para>
    /// <para>Expected outcome: Held only for a moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _lock = new();

    /// <summary>The stored states.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every state, and not only the newest one as the real store does.</para>
    /// <para>When to use: By <see cref="States"/>.</para>
    /// <para>Expected outcome: Oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<MatchState> _states = [];

    /// <summary>Gets a copy of the stored states, oldest first.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check what was stored.</para>
    /// <para>When to use: After the match has ended.</para>
    /// <para>Expected outcome: The opening state, then one state for each resolved turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<MatchState> States
    {
        get
        {
            lock (_lock)
            {
                return [.. _states];
            }
        }
    }

    /// <summary>The steps that were appended, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tests read the events and the frames that the session recorded.</para>
    /// <para>When to use: After the session ran.</para>
    /// <para>Expected outcome: A copy of the steps so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<MatchStep> Steps
    {
        get
        {
            lock (_lock)
            {
                return [.. _steps];
            }
        }
    }

    /// <summary>The steps that were appended, oldest first.</summary>
    private readonly List<MatchStep> _steps = [];

    /// <summary>Every write in the order it was made.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="States"/> and <see cref="Steps"/> are two lists, so they lose the order of the loose stores among the steps. A file that stopped at any write holds exactly the writes up to it.</para>
    /// <para>When to use: By tests that write a file as it was at a chosen moment.</para>
    /// <para>Expected outcome: One entry for each call of <see cref="Append"/> or <see cref="Store"/>, in call order. A step has its record, and a loose store has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<StoredOperation> Operations
    {
        get
        {
            lock (_lock)
            {
                return [.. _operations];
            }
        }
    }

    private readonly List<StoredOperation> _operations = [];

    /// <summary>Keeps a step, and its state as the newest state.</summary>
    /// <remarks>
    /// <para>Purpose: Records the whole step and counts its state as a stored state, as the file does.</para>
    /// <para>When to use: By the session.</para>
    /// <para>Expected outcome: <see cref="Steps"/> and <see cref="States"/> both grow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recorded">The step.</param>
    public void Append(MatchStep recorded)
    {
        lock (_lock)
        {
            _steps.Add(recorded);
            _states.Add(recorded.State);
            _operations.Add(new StoredOperation(recorded, recorded.State));
        }
    }

    /// <summary>Adds a state to the list.</summary>
    /// <remarks>
    /// <para>Purpose: Records the state.</para>
    /// <para>When to use: By the session.</para>
    /// <para>Expected outcome: The state is in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public void Store(MatchState state)
    {
        lock (_lock)
        {
            _states.Add(state);
            _operations.Add(new StoredOperation(null, state));
        }
    }

    /// <summary>Never waits.</summary>
    /// <remarks>
    /// <para>Purpose: A list in memory always has room.</para>
    /// <para>When to use: By the session, before each turn or beat.</para>
    /// <para>Expected outcome: A finished task.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cancellationToken">Not used.</param>
    public Task WaitForRoomAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task<T> ReadRecordsAsync<T>(Func<MatchRecordReader, T> read, CancellationToken cancellationToken) => Task.FromException<T>(new MatchStorageException("This store keeps no file."));
}

/// <summary>One write to a match store.</summary>
/// <remarks>
/// <para>Purpose: Lets a test write a file as it stood after any write.</para>
/// <para>When to use: Read from <see cref="RecordingMatchStore.Operations"/>.</para>
/// <para>Expected outcome: The state that the write left, and the step when it was an append.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Step">The step that was appended, or null for a store of the state alone.</param>
/// <param name="State">The state after the write.</param>
public sealed record StoredOperation(MatchStep? Step, MatchState State);
