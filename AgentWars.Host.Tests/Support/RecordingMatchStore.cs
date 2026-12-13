using AgentWars.Core.State;
using AgentWars.Core.Storage;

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
    private readonly object _lock = new();

    private readonly List<MatchState> _states = [];

    /// <summary>Gets a copy of the stored states, oldest first.</summary>
    /// <remarks><para>Purpose: Lets a test check what was stored.</para><para>When to use: After the match has ended.</para><para>Expected outcome: The opening state, then one state for each resolved turn.</para><para>Exceptions: None.</para></remarks>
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

    /// <summary>Adds a state to the list.</summary>
    /// <remarks><para>Purpose: Records the state.</para><para>When to use: By the session.</para><para>Expected outcome: The state is in the list.</para><para>Exceptions: None.</para></remarks>
    /// <param name="state">The state.</param>
    public void Store(MatchState state)
    {
        lock (_lock)
        {
            _states.Add(state);
        }
    }
}
