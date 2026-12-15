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
internal sealed class AiConsultations(CommanderPool commanders, HostedMatch match, Func<SessionEvent, Task> post, CommanderRoster roster, TimeProvider time)
{
    /// <summary>A led seat whose evaluation is stored and whose consultation is not yet opened.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the seat needs between the talks and the opening of its consultation.</para>
    /// <para>When to use: Made by <see cref="Start"/>, used by the opening.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Seat">The seat.</param>
    /// <param name="Led">The commander that leads it.</param>
    /// <param name="Decision">What the policy decided.</param>
    /// <param name="Attempt">The number of the seat's attempt, which its answer must carry to be accepted.</param>
    /// <param name="Token">Cancels the attempt when the seat is stopped or restarted.</param>
    private sealed record Waiting(SeatId Seat, ModelSeat Led, ConsultDecision Decision, int Attempt, CancellationToken Token);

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
    private ImmutableArray<Waiting> _waiting = [];

    /// <summary>Cancels what the session started.</summary>
    /// <remarks>
    /// <para>Purpose: The consultations that open after a round need the token of the turn.</para>
    /// <para>When to use: Set by <see cref="Start"/>.</para>
    /// <para>Expected outcome: The session's stop token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CancellationToken _stop;

    /// <summary>The running consultations.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the end of the match wait for consultations that are still running.</para>
    /// <para>When to use: From the loop only. Finished ones are removed when a turn starts new ones.</para>
    /// <para>Expected outcome: This turn's consultations, and any of an earlier turn that had not quite finished.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<Task> _running = [];

    /// <summary>Starts one consultation for each AI seat that is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out is never consulted.</para>
    /// <para>When to use: At the start of each turn, including the first.</para>
    /// <para>Expected outcome: Each consultation posts its answer later. The tasks are kept so the end of the match can wait for them.</para>
    /// </remarks>
    /// <param name="seats">The seats of the match, whose kinds decide who is consulted.</param>
    /// <param name="stop">Cancels the consultations.</param>
    public void Start(SeatList seats, CancellationToken stop)
    {
        GameLog.Debug("Starting the consultations of turn {0}", match.State.TurnNumber);
        _running.RemoveAll(task => task.IsCompleted);
        _stop = stop;
        _waiting = [];
        _cancelledTalking = [];
        _restartAfterRound = [];
        _decisions.Clear();
        _own.Clear();
        _standing.Clear();
        roster.ApplyPending();
        match.SetLedSeats(roster.LedSeats);
        roster.FollowActive(match.IsActive);
        if (!roster.AnyCanPlan(match.IsActive))
        {
            roster.SetPlanning(false);
        }

        List<Waiting> led = [];
        if (roster.PlanningOn && roster.LedSeats.Any(match.IsActive))
        {
            roster.Board?.BeginRound();
        }

        foreach (Seat seat in seats.Seats.Where(seat => seat.Kind == SeatKind.Ai))
        {
            if (!match.IsActive(seat.Id))
            {
                Mark(seat.Id, CommanderState.Out);
            }
            else if (roster.SeatOf(seat.Id) is not { } model)
            {
                Mark(seat.Id, CommanderState.BuiltIn);
                _running.Add(ConsultAsync(seat.Id, match.State.TurnNumber, match.ViewFor(seat.Id), stop));
            }
            else if (!roster.PlanningOn)
            {
                Mark(seat.Id, CommanderState.StandingOrders);
                _running.Add(PostStandingAsync(seat.Id));
            }
            else
            {
                Mark(seat.Id, CommanderState.Planning);
                if (Evaluate(seat.Id, model, _attempts.Begin(seat.Id, stop)) is { } waiting)
                {
                    led.Add(waiting);
                    _decisions[seat.Id] = waiting.Decision;
                }
            }
        }

        MatchState snapshot = match.State;
        ImmutableArray<TalkJob> talks = DiplomacyGates.Mode(snapshot, true) == SideMessageMode.Off
            ? []
            : [.. led.Where(waiting => waiting.Decision.Consult && waiting.Led.Commander.Settings.Messages)
                .Select(waiting => new TalkJob(waiting.Seat, token => TalkUntilCancelledAsync(waiting, snapshot, token)))];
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

        ImmutableArray<Waiting> waiting = _waiting;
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
    private Waiting? Evaluate(SeatId seat, ModelSeat led, (int Number, CancellationToken Token) attempt)
    {
        try
        {
            return new Waiting(seat, led, match.EvaluateConsultation(seat, led), attempt.Number, attempt.Token);
        }
#pragma warning disable CA1031 // One seat's fault must not stop the match for the others, whatever went wrong.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} on turn {1} could not be evaluated", seat, match.State.TurnNumber);
            _running.Add(PostModelAsync(seat, match.State.TurnNumber, new ModelPlan(null, SeatPlanning.Of(match.State, match.State, seat)), attempt.Number));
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
    private void OpenAll(ImmutableArray<Waiting> waiting)
    {
        TimeSpan deadline = TimeSpan.FromMilliseconds(Math.Max(1, (CommanderPool.ModelDeadline - _rounds.Elapsed).TotalMilliseconds));
        _running.AddRange(waiting.Select(seat => ConsultModelAsync(seat, deadline)));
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

    /// <summary>Consults one commander and posts its answer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the loop from waiting on a commander.</para>
    /// <para>When to use: Started by <see cref="Start"/>.</para>
    /// <para>Expected outcome: One settled event for the turn.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="turnNumber">The turn it is consulted for.</param>
    /// <param name="view">The AI seat's view.</param>
    /// <param name="stop">Cancels the consultation.</param>
    /// <exception cref="OperationCanceledException">The match ended first, which the session ignores.</exception>
    private async Task ConsultAsync(SeatId seat, int turnNumber, MatchView view, CancellationToken stop)
    {
        CommanderPlan plan = await commanders.ConsultAsync(view, match.Map, stop).ConfigureAwait(false);
        await post(new ConsultationSettled(seat, turnNumber, plan)).ConfigureAwait(false);
    }

    /// <summary>Opens one model's consultation and lets it run.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the workspace from the live state now, on the loop's thread. Only the model's thinking runs apart from it.</para>
    /// <para>When to use: Started by <see cref="OpenAll"/> for each seat that a model leads.</para>
    /// <para>Expected outcome: One settled event for the turn. A seat that is not consulted, or whose consultation cannot be opened, settles at once with no orders, so it plays its standing orders and the match goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="waiting">The seat, its commander, its decision and its attempt, whose token cancels the consultation.</param>
    /// <param name="deadline">How long the model has.</param>
    private Task ConsultModelAsync(Waiting waiting, TimeSpan deadline)
    {
        int turnNumber = match.State.TurnNumber;
        try
        {
            ConsultOpened opened = match.BeginConsultation(waiting.Seat, waiting.Led, waiting.Decision);
            return opened.Workspace is { } workspace
                ? SettleModelAsync(waiting, turnNumber, new ConsultRequest(workspace, opened.Decision), deadline)
                : PostModelAsync(waiting.Seat, turnNumber, new ModelPlan(null, opened.Planning), waiting.Attempt);
        }
#pragma warning disable CA1031 // One seat's fault must not stop the match for the others, whatever went wrong.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} on turn {1} could not be opened", waiting.Seat, turnNumber);
            return PostModelAsync(waiting.Seat, turnNumber, new ModelPlan(null, SeatPlanning.Of(match.State, match.State, waiting.Seat)), waiting.Attempt);
        }
    }

    /// <summary>Waits for one model's plan and posts it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the loop from waiting on a model.</para>
    /// <para>When to use: By <see cref="ConsultModelAsync"/>, for a seat that is consulted.</para>
    /// <para>Expected outcome: One settled event for the turn. A consultation that failed or ran out of time settles with no orders.</para>
    /// <para>Exceptions: Only the one below.</para>
    /// </remarks>
    /// <param name="waiting">The seat, its commander, its decision and its attempt, whose token cancels the consultation.</param>
    /// <param name="turnNumber">The turn it is consulted for.</param>
    /// <param name="request">The seat's workspace and the reasons it is consulted.</param>
    /// <param name="deadline">How long the model has.</param>
    /// <exception cref="OperationCanceledException">The match ended first, which the session ignores.</exception>
    private async Task SettleModelAsync(Waiting waiting, int turnNumber, ConsultRequest request, TimeSpan deadline)
    {
        ModelPlan plan;
        try
        {
            plan = await CommanderPool.ConsultModelAsync(waiting.Led.Commander, request, deadline, waiting.Token, time).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!_stop.IsCancellationRequested)
        {
            // The seat's own attempt was cancelled. Its stand-in plan was committed when it was cancelled.
            GameLog.Debug("The consultation of {0} on turn {1} was cancelled", waiting.Seat, turnNumber);
            request.Workspace.Close();
            return;
        }

        await PostModelAsync(waiting.Seat, turnNumber, plan, waiting.Attempt).ConfigureAwait(false);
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

    /// <summary>Asks the session to stop one seat's consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Cancelling changes what the match waits for, so it is posted to the session loop.</para>
    /// <para>When to use: By <see cref="HostSession.CancelCommanderAsync"/>.</para>
    /// <para>Expected outcome: The request is queued, or dropped when the session has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat whose commander stops.</param>
    public Task CancelAsync(SeatId seat) => post(new CommanderCancelRequested(seat));

    /// <summary>Stops one seat's consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The Stop of one commander. The seat's attempt ends and its standing orders run, and no other seat is touched.</para>
    /// <para>When to use: By <see cref="Take"/>, for a <see cref="CommanderCancelRequested"/>.</para>
    /// <para>Expected outcome: While the seat's orders run, the stand-in plan to commit at once. While the round of talks is open, null: the seat leaves the wait, its talk ends, and its plan is committed when the round has settled, so the turn cannot resolve before the talks that finished are stored. Null too when the seat has nothing running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat whose commander stops.</param>
    private ConsultationSettled? CancelOne(SeatId seat)
    {
        _endedCalls = 0;
        ConsultationSettled? standing = Cancel(seat);
        if (_endedCalls > 0)
        {
            roster.Board?.Stopped(StopSentences.Cancelled);
        }

        return standing;
    }

    /// <summary>Ends one seat's running attempt and gives it its standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: The shared step of Stop and of cancelling one seat. A seat still waiting for the round of talks is taken off the waiting list and settles with the round; any other seat gets an empty plan with its standing orders at once.</para>
    /// <para>When to use: On the session loop, by <see cref="CancelOne"/> and <see cref="Stop"/>, with <see cref="_endedCalls"/> reset by the caller.</para>
    /// <para>Expected outcome: The settled standing orders to commit, or null when the seat had nothing running or waits for the talks. Counts each ended call in <see cref="_endedCalls"/> and marks the seat on the status board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat to stop.</param>
    private ConsultationSettled? Cancel(SeatId seat)
    {
        if (!_attempts.Cancel(seat))
        {
            GameLog.Debug("Nothing to cancel for {0}", seat);
            return null;
        }

        GameLog.Info("The commander of {0} was stopped", seat);
        if (_waiting.Any(waiting => waiting.Seat == seat))
        {
            _waiting = [.. _waiting.Where(waiting => waiting.Seat != seat)];
            _cancelledTalking = _cancelledTalking.Add(seat);
            Mark(seat, CommanderState.StandingOrders);
            _endedCalls++;
            return null;
        }

        _standing.Add(seat);
        Mark(seat, CommanderState.StandingOrders);
        _endedCalls++;
        return new ConsultationSettled(seat, match.State.TurnNumber, CommanderPlan.Empty)
        {
            Model = new ModelPlan(null, SeatPlanning.Of(match.State, match.State, seat)),
        };
    }

    /// <summary>Tells whether a seat's own commander has settled its plan this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Once it has, a change of the seat counts only from the next turn.</para>
    /// <para>When to use: On the session loop, before a change is applied.</para>
    /// <para>Expected outcome: False for a seat that still plans, or holds only the standing orders that Stop gave it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool HasOwnPlan(SeatId seat) => _own.Contains(seat);

    /// <summary>Stops planning and gives every seat that was still planning its standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: Stop. It ends every running consultation, and the seats that a model leads play their standing orders.</para>
    /// <para>When to use: On the session loop.</para>
    /// <para>Expected outcome: The plans to commit at once, and whether a call was ended. A seat in the open round of talks commits when the round has settled. A seat whose own plan is committed keeps it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="endedACall">Whether Stop ended a consultation or a talk, which is when the reference writes its sentence.</param>
    public ImmutableArray<ConsultationSettled> Stop(out bool endedACall)
    {
        roster.SetPlanning(false);
        _endedCalls = 0;
        ImmutableArray<ConsultationSettled> standing = [.. roster.LedSeats.Where(match.IsActive).Select(Cancel).OfType<ConsultationSettled>()];
        endedACall = _endedCalls > 0;
        return standing;
    }

    /// <summary>Lets the seats plan again in the turn in progress.</summary>
    /// <remarks>
    /// <para>Purpose: Start. A seat that got standing orders from Stop in this turn takes that plan back and consults.</para>
    /// <para>When to use: On the session loop, when some active AI side has a model and a key.</para>
    /// <para>Expected outcome: Planning is on, and each such seat has no commitment and a new attempt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="commitments">The commitments of the turn.</param>
    public void Resume(TurnCommitments commitments)
    {
        ArgumentNullException.ThrowIfNull(commitments);
        roster.SetPlanning(true);
        foreach (SeatId seat in roster.LedSeats.Where(seat => match.IsActive(seat) && !_own.Contains(seat) && (_standing.Contains(seat) || _cancelledTalking.Contains(seat) || _restartAfterRound.Contains(seat))).ToList())
        {
            commitments.Withdraw(seat);
            Restart(seat);
        }
    }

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
        ModelSeat? model = roster.SeatOf(seat);
        if (model is null || !roster.PlanningOn)
        {
            Mark(seat, model is null ? CommanderState.BuiltIn : CommanderState.StandingOrders);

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
            Mark(seat, CommanderState.Planning);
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
        _running.Add(roster.SeatOf(seat) is null ? ConsultAsync(seat, match.State.TurnNumber, match.ViewFor(seat), _stop) : PostStandingAsync(seat));

    /// <summary>Shows a seat's commander state on the status board, with the model that leads it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the board's state, lead and model in one call wherever a seat's planning changes.</para>
    /// <para>When to use: On the session loop, whenever a seat starts planning, stops or settles.</para>
    /// <para>Expected outcome: The board shows the state, or nothing happens when the roster has no board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="state">The state to show.</param>
    private void Mark(SeatId seat, CommanderState state) => roster.Board?.Set(seat, state, roster.SeatOf(seat) is not null, model: roster.SeatOf(seat)?.Commander.ModelId);

    /// <summary>Shows on the status board how an accepted plan ended.</summary>
    /// <remarks>
    /// <para>Purpose: Tells standing orders, a plan cut short by the wall clock and a ready plan apart.</para>
    /// <para>When to use: By <see cref="Accept"/>, once the answer is the seat's current one.</para>
    /// <para>Expected outcome: The seat shows Standing orders, Timed out with the turn and the wait, or Ready. A plan from the built-in commander changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The accepted answer.</param>
    private void MarkSettled(ConsultationSettled settled)
    {
        if (settled.Model is not { } plan)
        {
            return;
        }

        if (_standing.Contains(settled.Seat))
        {
            Mark(settled.Seat, CommanderState.StandingOrders);
        }
        else if (plan.Outcome == ConsultOutcomeKind.WallClock && roster.Board is { } board)
        {
            board.Set(settled.Seat, CommanderState.TimedOut, true, (settled.TurnNumber, board.WaitedBy(settled.Seat)), roster.SeatOf(settled.Seat)?.Commander.ModelId);
        }
        else
        {
            Mark(settled.Seat, CommanderState.Ready);
        }
    }

    /// <summary>Prepares a new consultation for a restarted seat that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses the decision the seat was given this turn, or evaluates one, and begins a new attempt so an earlier answer no longer counts.</para>
    /// <para>When to use: By <see cref="Restart"/>, while planning is on.</para>
    /// <para>Expected outcome: The waiting seat to open now or after the round of talks, or null when the evaluation failed, in which case the seat's standing orders are posted instead and the error is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="model">The commander that leads it.</param>
    private Waiting? Reopen(SeatId seat, ModelSeat model)
    {
        try
        {
            ConsultDecision decision = _decisions.TryGetValue(seat, out ConsultDecision? kept) ? kept : match.EvaluateConsultation(seat, model);
            _decisions[seat] = decision;
            (int number, CancellationToken token) = _attempts.Begin(seat, _stop);
            return new Waiting(seat, model, decision, number, token);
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
        (int number, _) = _attempts.Begin(seat, _stop);
        return PostModelAsync(seat, match.State.TurnNumber, new ModelPlan(null, SeatPlanning.Of(match.State, match.State, seat)), number);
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
        bool current = settled.Attempt == 0 ? roster.SeatOf(settled.Seat) is null : _attempts.Settle(settled.Seat, settled.Attempt);
        if (current)
        {
            if (!_standing.Contains(settled.Seat))
            {
                _own.Add(settled.Seat);
            }

            MarkSettled(settled);
            return true;
        }

        GameLog.Debug("Dropped a late answer of {0} for turn {1}", settled.Seat, settled.TurnNumber);
        roster.Board?.Line(settled.Seat, "Ignored the result of a consultation that was stopped.", false);
        return false;
    }

    /// <summary>Runs a seat's talk and ends it when the seat is cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: The round must not stay open for up to 75 seconds because one seat was stopped, also when the call ignores its token.</para>
    /// <para>When to use: As the function of the seat's talk job.</para>
    /// <para>Expected outcome: The talk's result, or a silent result when the seat's attempt was cancelled first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="waiting">The seat's consultation.</param>
    /// <param name="snapshot">The state the talk reads.</param>
    /// <param name="round">The round's token.</param>
    private async Task<TalkResult> TalkUntilCancelledAsync(Waiting waiting, MatchState snapshot, CancellationToken round)
    {
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(round, waiting.Token);
        CancellationToken token = linked.Token;
        Task<TalkResult> talk = Task.Run(() => waiting.Led.Commander.TalkAsync(match.Map, snapshot, waiting.Seat, token), CancellationToken.None);
        Task cancelled = Task.Delay(Timeout.Infinite, waiting.Token);
        if (await Task.WhenAny(talk, cancelled).ConfigureAwait(false) == talk)
        {
            return await talk.ConfigureAwait(false);
        }

        await linked.CancelAsync().ConfigureAwait(false);
        return TalkResult.Silent(TalkSilence.Cancelled);
    }

    /// <summary>Posts the plan of a seat that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: One shape for the event, whether the model was consulted or not.</para>
    /// <para>When to use: Once for each led seat and turn.</para>
    /// <para>Expected outcome: The event is in the session's queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="turnNumber">The turn the plan is for.</param>
    /// <param name="plan">The orders, or none, and the seat's own part of the state.</param>
    private Task PostModelAsync(SeatId seat, int turnNumber, ModelPlan plan, int attempt) =>
        post(new ConsultationSettled(seat, turnNumber, CommanderPlan.Empty) { Model = plan, Attempt = attempt });
}
