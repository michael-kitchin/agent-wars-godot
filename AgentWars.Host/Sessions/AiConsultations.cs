using AgentWars.Core.Commanders;
using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Views;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Sessions;

/// <summary>Consults the commanders of the AI seats that are still in the match.</summary>
/// <remarks>
/// <para>Purpose: Starts one consultation for each such seat at the start of a turn, so AI seats plan at the same time as each other and as the humans, and lets the end of the match wait for those that are still running.</para>
/// <para>When to use: One for each session. Only the session's loop calls it.</para>
/// <para>Expected outcome: Each consultation posts a settled event later.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="commanders">The commander pool.</param>
/// <param name="match">The match, which gives each seat its view and the map.</param>
/// <param name="post">Posts an event to the session's queue.</param>
/// <param name="roster">The seats' commanders, which says which seats a model leads, whether planning is on, and where their states are shown.</param>
/// <param name="time">The clock of the round of talks.</param>
internal sealed partial class AiConsultations(CommanderPool commanders, HostedMatch match, Func<SessionEvent, Task> post, CommanderRoster roster, TimeProvider time)
{
    /// <summary>Shows each seat's state on the status board.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the board calls out of the consultation code.</para>
    /// <para>When to use: Wherever a seat starts planning, stops or settles.</para>
    /// <para>Expected outcome: One mark for each change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CommanderMarks _marks = new(roster);

    /// <summary>The round of talks of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the round off the loop and stores its results on it.</para>
    /// <para>When to use: By <see cref="Start"/> and <see cref="Settle"/>.</para>
    /// <para>Expected outcome: One event for each round.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TalkRounds _rounds = new(match, post, time);

    /// <summary>The numbered attempt of each led seat, so that a cancelled or restarted consultation's late answer is ignored.</summary>
    private readonly SeatAttempts _attempts = new();

    /// <summary>The seats stopped while they waited for the round of talks, whose standing orders are posted when the round settles.</summary>
    private ImmutableArray<SeatId> _cancelledTalking = [];

    /// <summary>The seats restarted without a model while the round of talks was open, whose plans wait for it.</summary>
    private ImmutableArray<SeatId> _restartAfterRound = [];

    /// <summary>How many consultations or talks the last Stop or cancel ended, which decides whether the stop sentence is written.</summary>
    private int _endedCalls;

    /// <summary>The consultation decision each led seat was given this turn, reused when the seat is consulted again.</summary>
    private readonly Dictionary<SeatId, ConsultDecision> _decisions = [];

    /// <summary>The seats whose own commander settled a plan this turn, which keep it when planning resumes.</summary>
    private readonly HashSet<SeatId> _own = [];

    /// <summary>The seats that hold the standing orders Stop or a failed restart gave them this turn.</summary>
    private readonly HashSet<SeatId> _standing = [];

    /// <summary>The seats that wait for the round of talks to end.</summary>
    /// <remarks>
    /// <para>Purpose: Their consultations open from the live state once the talks are stored.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Empty when no round is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableArray<WaitingConsultation> _waiting = [];

    /// <summary>Cancels what the session started.</summary>
    /// <remarks>
    /// <para>Purpose: The consultations that open after a round need the token of the turn.</para>
    /// <para>When to use: Set by <see cref="Start"/>.</para>
    /// <para>Expected outcome: The session's stop token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CancellationToken _stop;

    /// <summary>The number of the current round of consultations, which each start of them raises.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted answer made before a battle stopped the consultations must not be taken after they start again.</para>
    /// <para>When to use: Raised by <see cref="Start"/> and read by <see cref="Accept"/>, on the loop only.</para>
    /// <para>Expected outcome: Starts at 0 and only rises.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _round;

    /// <summary>The running consultations.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the end of the match wait for consultations that are still running.</para>
    /// <para>When to use: From the loop only. Finished ones are removed when a turn starts new ones.</para>
    /// <para>Expected outcome: This turn's consultations, and any of an earlier turn that had not quite finished.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<Task> _running = [];

    /// <summary>Tells whether a seat may be asked for its turn now.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is asked again while a battle is open and no plan is awaited waits until planning opens, so its call for the turn never meets its call for a beat.</para>
    /// <para>When to use: Set once by the session, and read when a seat starts or restarts.</para>
    /// <para>Expected outcome: Always true until set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool> MayAskNow { get; set; } = () => true;

    /// <summary>The seats whose answer for the turn is awaited.</summary>
    /// <remarks>
    /// <para>Purpose: The gate of the turn's opening reads it.</para>
    /// <para>When to use: Written here, read by the turn cycle.</para>
    /// <para>Expected outcome: The pending set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PendingSeats Pending { get; } = new();

    /// <summary>Runs the consultations and posts their answers.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the waiting for a commander apart from the bookkeeping of the loop.</para>
    /// <para>When to use: For every consultation that starts.</para>
    /// <para>Expected outcome: Each run posts one settled event.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConsultationRuns _runs = new(commanders, match, post, time);

    /// <summary>The seats that the stand-in commander left this round, whose late answers count for nothing.</summary>
    private readonly HashSet<SeatId> _released = [];

    /// <summary>Stops the consultation of a seat that its player took back from the stand-in.</summary>
    /// <remarks>
    /// <para>Purpose: Cancels the running call and drops the answer that may still arrive, with no plan committed in its place, because the seat is a person's again.</para>
    /// <para>When to use: When the player of a stand-in seat returns.</para>
    /// <para>Expected outcome: Nothing of the seat waits, and a late answer is ignored for the rest of the round.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Release(SeatId seat)
    {
        GameLog.Debug("The consultation of {0} was released to its player", seat);
        _attempts.Cancel(seat);
        _waiting = [.. _waiting.Where(waiting => waiting.Seat != seat)];
        _cancelledTalking = [.. _cancelledTalking.Where(other => other != seat)];
        _restartAfterRound = [.. _restartAfterRound.Where(other => other != seat)];
        _standing.Remove(seat);
        _own.Remove(seat);
        _released.Add(seat);
    }

    /// <summary>Starts the consultation of one seat that was handed to an AI commander.</summary>
    /// <remarks>
    /// <para>Purpose: The other seats' consultations and talks of the turn go on untouched.</para>
    /// <para>When to use: After the handover, while the turn is planned. The scripted commander leads the seat.</para>
    /// <para>Expected outcome: One settled event of the present round.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat, which is an AI seat now.</param>
    public void StartSeat(SeatId seat)
    {
        GameLog.Debug("Starting the consultation of a seat handed to an AI commander on turn {0}", match.State.TurnNumber);
        _marks.Mark(seat, CommanderState.BuiltIn);
        Pending.Add(seat);
        _running.Add(_runs.ConsultAsync(seat, match.State.TurnNumber, match.ViewFor(seat), _round, _stop));
    }

    /// <summary>Starts one consultation for each AI seat that is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out is never consulted.</para>
    /// <para>When to use: At the start of each turn, including the first.</para>
    /// <para>Expected outcome: Each consultation posts its answer later. The tasks are kept so the end of the match can wait for them.</para>
    /// </remarks>
    /// <param name="seats">The seats of the match, whose kinds decide who is consulted.</param>
    /// <param name="stop">Cancels the consultations.</param>
    /// <param name="leaveOut">Seats that are not asked now, because a load brought their plan back or because planning opening asks them later. Null asks every seat.</param>
    public void Start(SeatList seats, CancellationToken stop, IReadOnlySet<SeatId>? leaveOut = null)
    {
        GameLog.Debug("Starting the consultations of turn {0}", match.State.TurnNumber);
        _running.RemoveAll(task => task.IsCompleted);
        _round++;
        _stop = stop;
        _released.Clear();
        _waiting = [];
        _cancelledTalking = [];
        _restartAfterRound = [];
        _decisions.Clear();
        _own.Clear();
        _standing.Clear();
        Pending.Clear();
        roster.ApplyPending();
        match.SetLedSeats(roster.LedSeats);
        roster.FollowActive(match.IsActive);
        if (!roster.AnyCanPlan(match.IsActive))
        {
            roster.SetPlanning(false);
        }

        List<WaitingConsultation> led = [];
        if (roster.PlanningOn && roster.LedSeats.Any(match.IsActive))
        {
            roster.Board?.BeginRound();
        }

        foreach (Seat seat in seats.Seats.Where(seat => seat.Kind == SeatKind.Ai && leaveOut?.Contains(seat.Id) != true))
        {
            if (match.IsActive(seat.Id))
            {
                Pending.Add(seat.Id);
            }

            if (!match.IsActive(seat.Id))
            {
                _marks.Mark(seat.Id, CommanderState.Out);
            }
            else if (roster.SeatOf(seat.Id) is not { } model)
            {
                _marks.Mark(seat.Id, CommanderState.BuiltIn);
                _running.Add(_runs.ConsultAsync(seat.Id, match.State.TurnNumber, match.ViewFor(seat.Id), _round, stop));
            }
            else if (!roster.PlanningOn)
            {
                _marks.Mark(seat.Id, CommanderState.StandingOrders);
                _running.Add(PostStandingAsync(seat.Id));
            }
            else
            {
                _marks.Mark(seat.Id, CommanderState.Planning);
                if (Evaluate(seat.Id, model, _attempts.Begin(seat.Id, stop)) is { } waiting)
                {
                    led.Add(waiting);
                    _decisions[seat.Id] = waiting.Decision;
                }
            }
        }

        MatchState snapshot = match.State;
        // A load that brought plans back starts from a state that already holds the turn's round of talks, so no seat talks a second time.
        bool talked = leaveOut is { Count: > 0 };
        ImmutableArray<TalkJob> talks = talked || DiplomacyGates.Mode(snapshot, true) == SideMessageMode.Off
            ? []
            : [.. led.Where(waiting => waiting.Decision.Consult && waiting.Led.Commander.Settings.Messages)
                .Select(waiting => new TalkJob(waiting.Seat, token => waiting.TalkUntilCancelledAsync(match.Map, snapshot, token)))];
        if (talks.IsEmpty)
        {
            _rounds.Clear();
            OpenAll([.. led]);
            return;
        }

        _waiting = [.. led];
        _running.Add(_rounds.OpenAsync(snapshot.TurnNumber, talks, stop));
    }

    /// <summary>Stores the results of a round of talks and opens the consultations that waited for it.</summary>
    /// <remarks>
    /// <para>Purpose: The seats are consulted from the live state, which now holds the talks. A fault in the storing costs the round its results and nothing else.</para>
    /// <para>When to use: On the loop, when <see cref="TalkRoundSettled"/> arrives.</para>
    /// <para>Expected outcome: True when the round was the open one, so the loop sends every client a new view. False for an event of an earlier turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The event.</param>
    public bool Settle(TalkRoundSettled settled)
    {
        if (!_rounds.Store(settled))
        {
            return false;
        }

        ImmutableArray<WaitingConsultation> waiting = _waiting;
        _waiting = [];
        foreach (SeatId seat in _cancelledTalking)
        {
            _running.Add(PostStandingAsync(seat));
        }

        _cancelledTalking = [];
        foreach (SeatId seat in _restartAfterRound)
        {
            PostWithoutModel(seat);
        }

        _restartAfterRound = [];
        OpenAll(waiting);
        return true;
    }

    /// <summary>Decides by policy whether a led seat is consulted.</summary>
    /// <remarks>
    /// <para>Purpose: A fault costs only this seat its consultation, so it settles at once with no orders.</para>
    /// <para>When to use: By <see cref="Start"/>, for each seat that a model leads.</para>
    /// <para>Expected outcome: The seat with its decision, or null after a fault, when the seat has already settled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="led">The commander that leads it.</param>
    private WaitingConsultation? Evaluate(SeatId seat, ModelSeat led, (int Number, CancellationToken Token) attempt)
    {
        try
        {
            return new WaitingConsultation(seat, led, match.EvaluateConsultation(seat, led), attempt.Number, attempt.Token);
        }
#pragma warning disable CA1031 // One seat's fault must not stop the match for the others, whatever went wrong.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} on turn {1} could not be evaluated", seat, match.State.TurnNumber);
            _running.Add(_runs.PostModelAsync(seat, match.State.TurnNumber, new ModelPlan(null, SeatPlanning.Of(match.State, match.State, seat)), attempt.Number));
            return null;
        }
    }

    /// <summary>Opens the consultations of the seats that waited.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each consultation what is left of the model deadline after the round of talks, or all of it when there was no round.</para>
    /// <para>When to use: Right after the evaluations, or after the talks are stored.</para>
    /// <para>Expected outcome: Each seat settles later, or at once when it is not consulted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="waiting">The seats.</param>
    private void OpenAll(ImmutableArray<WaitingConsultation> waiting)
    {
        TimeSpan deadline = TimeSpan.FromMilliseconds(Math.Max(1, (CommanderPool.ModelDeadline - _rounds.Elapsed).TotalMilliseconds));
        _running.AddRange(waiting.Select(seat => _runs.ConsultModelAsync(seat, deadline, _stop)));
    }

    /// <summary>Waits for every consultation to settle.</summary>
    /// <remarks>
    /// <para>Purpose: No consultation of the session is left running when it ends. A consultation that failed or was cancelled is not rethrown.</para>
    /// <para>When to use: Once, when the session closes.</para>
    /// <para>Expected outcome: All tasks have settled.</para>
    /// </remarks>
    public async Task WhenAllAsync()
    {
        GameLog.Debug("Waiting for {0} consultations", _running.Count);
        await Task.WhenAll(_running).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _attempts.ReleaseAll();
    }

    /// <summary>Works out what a consultation event commits.</summary>
    /// <remarks>
    /// <para>Purpose: One place decides which answers count: the current attempt's answer, a scripted seat's answer, and the stand-in plan of a seat that was stopped. A late answer of a cancelled attempt gives nothing.</para>
    /// <para>When to use: On the session loop, for each <see cref="ConsultationSettled"/> and <see cref="CommanderCancelRequested"/>.</para>
    /// <para>Expected outcome: The settlement to commit, or null when the event changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sessionEvent">The event.</param>
    public ConsultationSettled? Take(SessionEvent sessionEvent) => sessionEvent switch
    {
        ConsultationSettled settled => Accept(settled) ? settled : null,
        CommanderCancelRequested cancel => CancelOne(cancel.Seat),
        _ => null,
    };

    /// <summary>Ends a seat's consultation and starts it again from its roster entry.</summary>
    /// <remarks>
    /// <para>Purpose: A change of the seat's model, effort or provider, or a key that gives or takes its model, counts at once while the seat still plans or holds only standing orders.</para>
    /// <para>When to use: On the session loop, after the seat's commitment was withdrawn.</para>
    /// <para>Expected outcome: True when a running call was ended. The seat's lead follows the roster. It is consulted again from the decision it was given this turn, or the built-in commander or the standing orders play it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Restart(SeatId seat)
    {
        bool ended = _attempts.Cancel(seat);
        _waiting = [.. _waiting.Where(waiting => waiting.Seat != seat)];
        _cancelledTalking = [.. _cancelledTalking.Where(other => other != seat)];
        _standing.Remove(seat);
        _own.Remove(seat);
        match.SetLead(seat, roster.SeatOf(seat) is not null);
        _restartAfterRound = [.. _restartAfterRound.Where(other => other != seat)];
        Pending.Remove(seat);
        ModelSeat? model = roster.SeatOf(seat);
        if (!MayAskNow())
        {
            // A battle is open and no plan is awaited, so the call for the turn would meet a call for a beat. Planning opens later and asks the seat.
            _marks.Mark(seat, model is null ? CommanderState.BuiltIn : roster.PlanningOn ? CommanderState.Planning : CommanderState.StandingOrders);
            return ended;
        }

        Pending.Add(seat);
        if (model is null || !roster.PlanningOn)
        {
            _marks.Mark(seat, model is null ? CommanderState.BuiltIn : CommanderState.StandingOrders);

            // While the round of talks is open the plan waits for it, as a stopped seat's does, so the turn cannot resolve before
            // the talks that finished are stored.
            if (_rounds.IsOpen)
            {
                _restartAfterRound = _restartAfterRound.Add(seat);
            }
            else
            {
                PostWithoutModel(seat);
            }
        }
        else
        {
            _marks.Mark(seat, CommanderState.Planning);
            if (Reopen(seat, model) is { } waiting)
            {
                if (_rounds.IsOpen)
                {
                    _waiting = _waiting.Add(waiting);
                }
                else
                {
                    OpenAll([waiting]);
                }
            }
        }

        return ended;
    }

    /// <summary>Lets the built-in commander or the standing orders play a seat this turn.</summary>
    /// <remarks>
    /// <para>Purpose: The two plans of a restarted seat that no model consults.</para>
    /// <para>When to use: By <see cref="Restart"/>, or by <see cref="Settle"/> for a seat that waited for the round of talks.</para>
    /// <para>Expected outcome: One settled event for the seat, posted later.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private void PostWithoutModel(SeatId seat) =>
        _running.Add(roster.SeatOf(seat) is null ? _runs.ConsultAsync(seat, match.State.TurnNumber, match.ViewFor(seat), _round, _stop) : PostStandingAsync(seat));

    /// <summary>Prepares a new consultation for a restarted seat that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses the decision the seat was given this turn, or evaluates one, and begins a new attempt so an earlier answer no longer counts.</para>
    /// <para>When to use: By <see cref="Restart"/>, while planning is on.</para>
    /// <para>Expected outcome: The waiting seat to open now or after the round of talks, or null when the evaluation failed, in which case the seat's standing orders are posted instead and the error is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="model">The commander that leads it.</param>
    private WaitingConsultation? Reopen(SeatId seat, ModelSeat model)
    {
        try
        {
            ConsultDecision decision = _decisions.TryGetValue(seat, out ConsultDecision? kept) ? kept : match.EvaluateConsultation(seat, model);
            _decisions[seat] = decision;
            (int number, CancellationToken token) = _attempts.Begin(seat, _stop);
            return new WaitingConsultation(seat, model, decision, number, token);
        }
#pragma warning disable CA1031 // One seat's fault must not stop the match for the others, whatever went wrong.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} on turn {1} could not be started again", seat, match.State.TurnNumber);
            _running.Add(PostStandingAsync(seat));
            return null;
        }
    }

    /// <summary>Posts a seat's standing orders as its plan for the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Plays a led seat whose consultation cannot run, as Stop does, under a new attempt so the answer is accepted.</para>
    /// <para>When to use: When a restarted seat has no planning or its consultation failed to open.</para>
    /// <para>Expected outcome: The seat is recorded as standing, and a settled event with an empty model plan is posted to the queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private Task PostStandingAsync(SeatId seat)
    {
        _standing.Add(seat);
        Pending.Add(seat);
        (int number, _) = _attempts.Begin(seat, _stop);
        return _runs.PostModelAsync(seat, match.State.TurnNumber, new ModelPlan(null, SeatPlanning.Of(match.State, match.State, seat)), number);
    }

    /// <summary>Tells whether an answer is the seat's current one, and takes it.</summary>
    /// <remarks>
    /// <para>Purpose: A cancelled attempt may answer late, and its answer must change nothing: no orders, no memory, no notes.</para>
    /// <para>When to use: By <see cref="Take"/>, for each <see cref="ConsultationSettled"/>.</para>
    /// <para>Expected outcome: True for the built-in commander's answer while no model leads the seat, and for the current attempt of a led seat once. False otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The answer.</param>
    private bool Accept(ConsultationSettled settled)
    {
        ArgumentNullException.ThrowIfNull(settled);

        // The built-in commander's answer has no attempt. It counts only while the seat is still the built-in commander's, so a
        // model that took the seat over in the meantime is not beaten by it.
        bool current = !_released.Contains(settled.Seat)
            && (settled.Round is null || settled.Round == _round)
            && (settled.Attempt == 0 ? roster.SeatOf(settled.Seat) is null : _attempts.Settle(settled.Seat, settled.Attempt));
        if (current)
        {
            if (!_standing.Contains(settled.Seat))
            {
                _own.Add(settled.Seat);
            }

            Pending.Remove(settled.Seat);
            _marks.MarkSettled(settled, _standing);
            return true;
        }

        GameLog.Debug("Dropped a late answer of {0} for turn {1}", settled.Seat, settled.TurnNumber);
        roster.Board?.Line(settled.Seat, "Ignored the result of a consultation that was stopped.", false);
        return false;
    }
}
