using System.Collections.Immutable;
using AgentWars.Core.Consultations;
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
    /// <summary>The events that wait for the next step.</summary>
    private readonly List<MatchRecord> _events = [];

    /// <summary>Whether the next step needs a frame.</summary>
    private bool _frame;

    /// <summary>The battle that was open at the last write, or null.</summary>
    private AgentWars.Core.Battles.BattleId? _open;

    /// <summary>That battle as it was then, so that an end without a beat can still name its losses.</summary>
    private AgentWars.Core.Battles.Battle? _last;

    /// <summary>The battles whose last beat recorded their end already.</summary>
    private readonly HashSet<AgentWars.Core.Battles.BattleId> _ended = [];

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
        _last = state.Battle;
    }

    /// <summary>Tells whether anything waits for the next write.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper write a step instead of a loose state.</para>
    /// <para>When to use: At each write.</para>
    /// <para>Expected outcome: True when an event or a frame is pending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Pending => _events.Count > 0 || _frame || Consults is { Pending: true };

    /// <summary>The log that the model runs of the session report to.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a write take the summaries that came in since the last step.</para>
    /// <para>When to use: Set once by the session.</para>
    /// <para>Expected outcome: Null when no model could lead a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultRecords? Consults { get; set; }

    /// <summary>The random sources that keep their draws, in a full-detail match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a write take the draws made since the last step.</para>
    /// <para>When to use: Set once by the session, only when full detail is on.</para>
    /// <para>Expected outcome: Null when off, and then nothing is wrapped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal RecordingRandomSources? Draws { get; set; }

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

    /// <summary>Turns a kept exchange into an event.</summary>
    /// <remarks>
    /// <para>Purpose: A text that still held the key is not written.</para>
    /// <para>When to use: By <see cref="Take"/>.</para>
    /// <para>Expected outcome: An exchange event, or a failed record in its place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AddExchange(ModelExchange exchange, MatchState state)
    {
        ConsultPlace place = exchange.Place ?? new ConsultPlace(state.TurnNumber, null, 0);
        var step = new StepKey(place.Turn, place.Battle, place.Beat);
        if (exchange.Withheld)
        {
            // A text that still held the key is not written, and a failed record takes its place.
            Add(step, RecordTypes.RecordFailed, exchange.Seat, new LostRecordFacts(RecordTypes.ConsultationExchange));
            return;
        }

        Add(step, RecordTypes.ConsultationExchange, exchange.Seat, new ConsultationExchangeFacts(place, exchange.Request, exchange.Reply, exchange.HttpStatus, exchange.Elapsed.TotalSeconds));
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
        if (_open is { } was && state.Battle?.Id != was)
        {
            // A beat that ended the battle recorded its end already. Any other end is a party leaving, so it has no reason.
            if (_last is { } left && !_ended.Contains(was))
            {
                Add(new StepKey(state.TurnNumber, left.Id, left.Beat), RecordTypes.BattleEnded, null, new BattleEndedFacts(left.Id, null, left.DestroyedParents));
            }

            _frame = true;
        }

        if (state.Battle is { } battle && battle.Id != _open)
        {
            Add(StepKey.Of(state), RecordTypes.BattleStarted, null, new BattleStartedFacts(battle.Id, battle.Hex, battle.Parties));
            _frame = true;
        }

        _open = state.Battle?.Id;
        _last = state.Battle;
    }

    /// <summary>Notes that the end of a battle is recorded already.</summary>
    /// <remarks>
    /// <para>Purpose: A beat that ends a battle knows the reason and the destroyed parents, so the observation must not write a second end.</para>
    /// <para>When to use: When a beat's events are recorded and the beat ended the battle.</para>
    /// <para>Expected outcome: <see cref="Observe"/> writes no <c>battle_ended</c> for that battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle that ended.</param>
    public void MarkEnded(AgentWars.Core.Battles.BattleId battle) => _ended.Add(battle);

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
        if (Consults?.Drain() is { } taken)
        {
            foreach (ConsultSummary summary in taken.Summaries)
            {
                Add(new StepKey(summary.Place.Turn, summary.Place.Battle, summary.Place.Beat), RecordTypes.Consultation, summary.Seat, summary);
            }

            foreach (ModelExchange exchange in taken.Exchanges)
            {
                AddExchange(exchange, state);
            }
        }

        if (Draws?.Take() is { } draws)
        {
            Add(_events.FirstOrDefault()?.Step ?? StepKey.Of(state), RecordTypes.RandomDraws, null, draws);
        }

        var step = new MatchStep(state, [.. _events], withFrame || _frame);
        _events.Clear();
        _frame = false;
        return step;
    }
}
