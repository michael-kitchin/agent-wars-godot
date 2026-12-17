using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage.Records;

namespace AgentWars.Host.Recording;

/// <summary>Collects the events of a match for the next step that is written.</summary>
/// <remarks>
/// <para>Purpose: Holds what happened since the last step, in order, so the keeper can append it with the state. It reads results and changes nothing, so it never touches a draw.</para>
/// <para>When to use: One per session, on the session's thread. The keeper writes the events when it writes a step.</para>
/// <para>Expected outcome: <see cref="Take"/> empties the list. A battle that opens between two observations is recorded once, with a frame.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchRecorder
{
    private readonly List<MatchRecord> _events = [];

    private bool _frame;

    private AgentWars.Core.Battles.BattleId? _open;

    /// <summary>Starts with the battle that is open in the first state.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that was open when the match was loaded is not a new battle.</para>
    /// <para>When to use: Once, when the session begins.</para>
    /// <para>Expected outcome: Later observations compare with this battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state the session starts with.</param>
    public MatchRecorder(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _open = state.Battle?.Id;
    }

    /// <summary>Tells whether anything waits for the next write.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper write a step instead of a loose state.</para>
    /// <para>When to use: At each write.</para>
    /// <para>Expected outcome: True when an event or a frame is pending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Pending => _events.Count > 0 || _frame;

    /// <summary>Adds an event.</summary>
    /// <remarks>
    /// <para>Purpose: Records a fact of the step that is being written.</para>
    /// <para>When to use: By the parts of the session that see a fact happen.</para>
    /// <para>Expected outcome: The event waits for the next step. With <paramref name="first"/> it goes before the events that wait already.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step the event belongs to.</param>
    /// <param name="type">The event's type.</param>
    /// <param name="seat">The only seat that may see it, or null.</param>
    /// <param name="payload">The facts.</param>
    /// <param name="first">Whether to put it before the events that wait.</param>
    public void Add(StepKey step, string type, SeatId? seat, object payload, bool first = false)
    {
        GameLog.Trace("Recording a {0} of {1}", type, step.ToString());
        var record = new MatchRecord(step, type, seat, payload);
        if (first)
        {
            _events.Insert(0, record);
        }
        else
        {
            _events.Add(record);
        }
    }

    /// <summary>Asks for a frame in the next step.</summary>
    /// <remarks>
    /// <para>Purpose: A frame shows the state that a step led to.</para>
    /// <para>When to use: When a battle starts or ends, a seat changes hands, or a turn resolves.</para>
    /// <para>Expected outcome: The next step carries a frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void WantFrame() => _frame = true;

    /// <summary>Notices a battle that opened since the last observation.</summary>
    /// <remarks>
    /// <para>Purpose: A battle can open from a request, from the answer to an offer or from a queue, so the keeper looks at the state at every write.</para>
    /// <para>When to use: By the keeper before each write.</para>
    /// <para>Expected outcome: One <c>battle_started</c> and a frame for a new battle, after any event that waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state about to be written.</param>
    public void Observe(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Battle is { } battle && battle.Id != _open)
        {
            Add(StepKey.Of(state), RecordTypes.BattleStarted, null, new BattleStartedFacts(battle.Id, battle.Hex, battle.Parties));
            _frame = true;
        }

        _open = state.Battle?.Id;
    }

    /// <summary>Empties the list into a step.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the events to the writer.</para>
    /// <para>When to use: At a write, after <see cref="Observe"/>.</para>
    /// <para>Expected outcome: A step with the events in order, and a frame when one was asked for or <paramref name="withFrame"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state to write.</param>
    /// <param name="withFrame">Whether to force a frame.</param>
    public MatchStep Take(MatchState state, bool withFrame)
    {
        var step = new MatchStep(state, [.. _events], withFrame || _frame);
        _events.Clear();
        _frame = false;
        return step;
    }
}
