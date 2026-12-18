using AgentWars.Core.Battles.Tools;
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

    /// <summary>The state before the reply that is being applied, or null when none is.</summary>
    /// <remarks>
    /// <para>Purpose: A reply is applied in many steps, and a seat must never keep only some of them.</para>
    /// <para>When to use: Read and written under the lock.</para>
    /// <para>Expected outcome: A state between <see cref="BeginReply"/> and <see cref="KeepReply"/> or <see cref="DropReply"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchState? _beforeReply;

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
    /// <param name="withBattleView">Whether a seat that fights in the state's battle gets the battle's view. A consultation about the turn passes false, so a battle that stands open during planning changes neither its prompt nor its tools.</param>
    public ConsultWorkspace(GameMap map, MatchState state, SeatId seat, bool withBattleView = true)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Opening a consultation workspace for {0}", seat);
        Map = map;
        Seat = seat;
        _state = state;
        View = CommanderView.For(map, state, seat);
        Battle = withBattleView && state.Battle is { } battle && battle.IsParty(Owner.Of(seat)) ? BattleView.For(map, state, seat) : null;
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

    /// <summary>The seat's view of the battle, when the match holds one that the seat fights in.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the battle form of the commander's view: the footprint's cells, the sub-units with cargo placed on its carrier, and no fog. The tools answer from it during a battle consultation.</para>
    /// <para>When to use: Read by the tool dispatcher and the battle briefing.</para>
    /// <para>Expected outcome: Null in a strategic consultation, also while the state holds a battle that the seat fights in. It is fixed when the workspace opens, because a battle consultation applies no orders to the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleView? Battle { get; }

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

    /// <summary>Starts applying a reply.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the state, so that an error or a deadline in the middle of the reply can take back all of it. What the tools changed before stays.</para>
    /// <para>When to use: Before the first row of a final reply is applied. A repair of that reply belongs to it.</para>
    /// <para>Expected outcome: The reply counts as unfinished until <see cref="KeepReply"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void BeginReply()
    {
        GameLog.Debug("Starting to apply a reply of {0}", Seat);
        lock (_gate)
        {
            _beforeReply ??= _state;
        }
    }

    /// <summary>Keeps everything a reply changed.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the reply as applied in full.</para>
    /// <para>When to use: After the last step of a reply.</para>
    /// <para>Expected outcome: The state stays as it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void KeepReply()
    {
        GameLog.Debug("Keeping the reply of {0}", Seat);
        lock (_gate)
        {
            _beforeReply = null;
        }
    }

    /// <summary>Takes back a reply that was not applied in full.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves no half of a reply behind when a step fails.</para>
    /// <para>When to use: When applying a reply ended early. <see cref="Close"/> does it too.</para>
    /// <para>Expected outcome: The state from before the reply. Nothing changes when no reply is unfinished.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void DropReply()
    {
        GameLog.Debug("Dropping an unfinished reply of {0}, if there is one", Seat);
        lock (_gate)
        {
            _state = _beforeReply ?? _state;
            _beforeReply = null;
        }
    }

    /// <summary>Closes the workspace.</summary>
    /// <remarks>
    /// <para>Purpose: The host takes the state, and a late call can no longer change it. A reply that is still being applied is taken back.</para>
    /// <para>When to use: Called when the host takes the result of a consultation.</para>
    /// <para>Expected outcome: The final state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState Close()
    {
        lock (_gate)
        {
            DropReply();
            _closed = true;
            return _state;
        }
    }
}
