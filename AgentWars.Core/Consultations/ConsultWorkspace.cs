using AgentWars.Core.Briefings;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Consultations;

/// <summary>The copy of the match that one consultation works on.</summary>
/// <remarks>
/// <para>Purpose: Tools and replies change this copy and not the match, so a consultation that runs long, fails or is cut off leaves the match as it was.</para>
/// <para>When to use: Created when a consultation starts, and closed when the host takes its result.</para>
/// <para>Expected outcome: A view that never changes and a state that tools change under a lock.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultWorkspace
{
    /// <summary>Guards the state.</summary>
    /// <remarks>
    /// <para>Purpose: Several tool calls of one round may run together.</para>
    /// <para>When to use: Used by every member that reads or changes the state.</para>
    /// <para>Expected outcome: A lock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lock _gate = new();

    /// <summary>The state the tools work on.</summary>
    /// <remarks>
    /// <para>Purpose: Starts as the match's state and changes with each applied change.</para>
    /// <para>When to use: Read and written under the lock.</para>
    /// <para>Expected outcome: A match state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchState _state;

    /// <summary>Whether the host has taken the result.</summary>
    /// <remarks>
    /// <para>Purpose: After that, nothing may change the state.</para>
    /// <para>When to use: Read and written under the lock.</para>
    /// <para>Expected outcome: True after <c>Close</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _closed;

    /// <summary>Starts a workspace.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the commander's view once, so that the prompt describes the match as it stood when the consultation began.</para>
    /// <para>When to use: Called when a consultation starts.</para>
    /// <para>Expected outcome: A workspace holding the state.</para>
    /// <para>Exceptions: An argument null exception when the map or the state is missing.</para>
    /// </remarks>
    /// <param name="map">The loaded map</param>
    /// <param name="state">The match state</param>
    /// <param name="seat">The seat that is consulted</param>
    public ConsultWorkspace(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Opening a consultation workspace for {0}", seat);
        Map = map;
        Seat = seat;
        _state = state;
        View = CommanderView.For(map, state, seat);
    }

    /// <summary>The loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: Tools read the map and never change it.</para>
    /// <para>When to use: Read by the tools.</para>
    /// <para>Expected outcome: The map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameMap Map { get; }

    /// <summary>The seat that is consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Every tool acts for this seat only.</para>
    /// <para>When to use: Read by the tools.</para>
    /// <para>Expected outcome: A seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId Seat { get; }

    /// <summary>What the seat knew when the consultation began.</summary>
    /// <remarks>
    /// <para>Purpose: The prompt and the codes read it, and it does not change.</para>
    /// <para>When to use: Read by the prompt and the tools.</para>
    /// <para>Expected outcome: A view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderView View { get; }

    /// <summary>The state as the tools have changed it so far.</summary>
    /// <remarks>
    /// <para>Purpose: Tools read their answers from it.</para>
    /// <para>When to use: Read by the tools.</para>
    /// <para>Expected outcome: A match state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState State
    {
        get
        {
            lock (_gate)
            {
                return _state;
            }
        }
    }

    /// <summary>Changes the state.</summary>
    /// <remarks>
    /// <para>Purpose: Applies a tool's or a reply's change to the workspace, once and in order.</para>
    /// <para>When to use: Called by the tools that change something.</para>
    /// <para>Expected outcome: True when the change was applied, and false after the workspace was closed.</para>
    /// <para>Exceptions: An exception from the change itself.</para>
    /// </remarks>
    /// <param name="change">The function that makes the new state from the old</param>
    public bool TryApply(Func<MatchState, MatchState> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        lock (_gate)
        {
            if (_closed)
            {
                GameLog.Debug("A closed workspace refused a change for {0}", Seat);
                return false;
            }

            _state = change(_state);
            return true;
        }
    }

    /// <summary>Closes the workspace.</summary>
    /// <remarks>
    /// <para>Purpose: The host takes the state, and a late call can no longer change it.</para>
    /// <para>When to use: Called when the host takes the result of a consultation.</para>
    /// <para>Expected outcome: The final state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState Close()
    {
        lock (_gate)
        {
            _closed = true;
            return _state;
        }
    }
}
