using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Units;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Consults the model-led parties of a battle, one beat at a time.</summary>
/// <remarks>
/// <para>Purpose: Starts the consultation of each party that a model leads, with the pool's deadline, and posts <see cref="BattleConsultationSettled"/> with the battle and beat. A plan for an old beat is dropped. A failed or timed-out consultation gives an empty plan, so the beat still resolves.</para>
/// <para>When to use: One for each session. <see cref="Start"/> when a beat opens and <see cref="Take"/> when its event comes back.</para>
/// <para>Expected outcome: Exactly one event for each started consultation, unless the host stops first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match, which holds the battle.</param>
/// <param name="roster">The seats' commanders.</param>
/// <param name="post">Posts an event to the session's queue.</param>
/// <param name="deadline">How long a consultation may take.</param>
/// <param name="time">The clock of the deadline.</param>
internal sealed class BattleConsultations(HostedMatch match, CommanderRoster roster, Func<SessionEvent, Task> post, TimeSpan deadline, TimeProvider time)
{
    /// <summary>The seat and beat of the consultations already started, so that each is started once.</summary>
    private readonly HashSet<(BattleId Battle, int Beat, SeatId Seat)> _started = [];

    /// <summary>Each seat's notes of the beats already fought.</summary>
    private readonly Dictionary<SeatId, ImmutableArray<BattleBeatNote>> _notes = [];

    /// <summary>The strategy text each seat wrote for the beat in progress.</summary>
    private readonly Dictionary<SeatId, string?> _strategies = [];

    /// <summary>The beat that the consult policy has decided for, and the led seats it leaves alone.</summary>
    private (BattleId Battle, int Beat, HashSet<SeatId> Skipped)? _decided;

    /// <summary>The battle whose notes are kept, so that a battle that ended without a beat leaves none to the next.</summary>
    private BattleId? _notesBattle;

    /// <summary>The consultations that run.</summary>
    private readonly List<Task> _running = [];

    /// <summary>Puts the battle consultations on the commanders' status board, which counts each consultation and its thinking time as the reference counts its tactical ones.</summary>
    private readonly CommanderMarks _marks = new(roster);

    /// <summary>The seats whose battle consultation the board shows as planning, with the battle and beat of that consultation, so that only its own answer settles it.</summary>
    private readonly Dictionary<SeatId, (BattleId Battle, int Beat)> _onBoard = [];

    private readonly NoUnitsMarks _noUnits = new(roster);

    /// <summary>Cancels the calls of the battle in <see cref="_callsBattle"/>, so that an early end of the battle ends them too.</summary>
    private CancellationTokenSource? _calls;

    /// <summary>The battle whose calls <see cref="_calls"/> cancels.</summary>
    private BattleId? _callsBattle;

    /// <summary>The cancellation sources of ended battles, disposed once their calls have ended.</summary>
    private readonly List<CancellationTokenSource> _endedCalls = [];

    /// <summary>The seats of the beat in progress that wait for the others to be started, so that one round of talks serves them all.</summary>
    private readonly List<SeatId> _gathering = [];

    /// <summary>Cancels what the session started, kept for the consultations that follow a round of talks.</summary>
    private CancellationToken _stop;

    /// <summary>Tells whether a model leads the seat.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted seat commits at once, and a model-led one waits for its consultation.</para>
    /// <para>When to use: When a beat opens.</para>
    /// <para>Expected outcome: True for a seat with a model and a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Leads(SeatId seat) => roster.SeatOf(seat) is not null;

    /// <summary>Tells whether a model-led seat is asked for the beat in progress.</summary>
    /// <remarks>
    /// <para>Purpose: The first beat asks every led party. A later beat asks the seats that the reference's policy asked after the beat before, and the others keep no plan, as a plan that was applied is not used again.</para>
    /// <para>When to use: When a beat opens, before <see cref="Start"/>.</para>
    /// <para>Expected outcome: True for a led seat that is asked, false for a seat that is not led or that the policy left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Wants(SeatId seat) =>
        Leads(seat) && roster.PlanningOn && (match.State.Battle is not { } battle || (battle.Parties.Opposing.Seat is not null && battle.Parties.Lead.Seat is not null && (_decided is not { } decided || decided.Battle != battle.Id || decided.Beat != battle.Beat || !decided.Skipped.Contains(seat))));

    /// <summary>Takes back the plans of the led parties that were not asked, when planning is started during a battle.</summary>
    /// <remarks>
    /// <para>Purpose: While planning was off a led party committed empty orders. When planning starts, it must be asked for the beat in progress. A party that was asked keeps its plan, because it is not asked twice and the beat would wait for ever.</para>
    /// <para>When to use: After planning was started and the match is in a battle.</para>
    /// <para>Expected outcome: Each led party that has a plan and was not asked for this beat has no plan, so the next pass of the battle asks it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ResumePlanning()
    {
        if (match.State.Battle is not { } battle)
        {
            return;
        }

        foreach (SeatId seat in match.Battles.Parties.Where(seat => Leads(seat) && match.Battles.HasPlan(seat) && !_started.Contains((battle.Id, battle.Beat, seat))))
        {
            match.Battles.TakeBackBeat(seat);
        }
    }

    /// <summary>Forgets that a seat was asked for the beat in progress.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that changes hands may be led again within the same beat, and the beat would wait for ever for a commander that is never asked.</para>
    /// <para>When to use: When a stand-in takes a seat and when its player gets it back.</para>
    /// <para>Expected outcome: The next pass of the battle asks the seat if a model leads it then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Forget(SeatId seat) => _started.RemoveWhere(entry => entry.Seat == seat);

    /// <summary>Takes a seat out of the open beat's verdict.</summary>
    /// <remarks>
    /// <para>Purpose: The verdict left the seat alone for its earlier leader. Its new leader must be asked.</para>
    /// <para>When to use: When the seat changes hands during a running match.</para>
    /// <para>Expected outcome: The seat is in no skipped list, so <see cref="Wants"/> asks it if a model leads it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Unskip(SeatId seat) => _decided?.Skipped.Remove(seat);

    /// <summary>Starts the consultation of a seat for the beat in progress, once.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the state now, on the loop's thread, and lets the model think apart from it.</para>
    /// <para>When to use: When a beat opens, for each party seat that a model leads.</para>
    /// <para>Expected outcome: True when a consultation was started, false when the seat is not model-led or was already asked for this beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="stop">Cancels the consultation when the host stops.</param>
    public bool Start(SeatId seat, CancellationToken stop)
    {
        if (match.State.Battle is not { } battle || !Wants(seat) || roster.SeatOf(seat) is null || !_started.Add((battle.Id, battle.Beat, seat)))
        {
            return false;
        }

        _stop = stop;
        GameLog.Debug("Gathering {0} for beat {1} of battle {2}", seat, battle.Beat, battle.Id);
        _gathering.Add(seat);
        if (Gathered(battle).Any(other => !_started.Contains((battle.Id, battle.Beat, other))))
        {
            return true;
        }

        ImmutableArray<SeatId> seats = [.. _gathering];
        _gathering.Clear();
        _running.RemoveAll(task => task.IsCompleted);
        if (seats.Any(candidate => roster.SeatOf(candidate)?.Commander.Settings.Messages == true))
        {
            _running.Add(TalkAsync(battle, seats, CallsOf(battle, stop)));
            return true;
        }

        ConsultAll(battle, seats, stop);
        return true;
    }

    /// <summary>Names the seats of the beat that a model leads and the policy asks.</summary>
    /// <remarks>
    /// <para>Purpose: Their talks go in one round, and their consultations start once it has settled.</para>
    /// <para>When to use: When a beat opens.</para>
    /// <para>Expected outcome: The led seats among the battle's two parties that <see cref="Wants"/> names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    private IEnumerable<SeatId> Gathered(Battle battle) =>
        new[] { battle.Parties.Lead, battle.Parties.Opposing }.Select(owner => owner.Seat).OfType<SeatId>().Where(seat => Wants(seat));

    /// <summary>Starts the consultation of each seat from the live state.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation reads the messages that the beat's talks stored, so it starts after the round.</para>
    /// <para>When to use: When the talks have settled, or at once when no seat talks.</para>
    /// <para>Expected outcome: One running consultation for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="seats">The seats.</param>
    /// <param name="stop">Cancels the consultations.</param>
    private void ConsultAll(Battle battle, ImmutableArray<SeatId> seats, CancellationToken stop)
    {
        if (_notesBattle != battle.Id)
        {
            _notes.Clear();
            _strategies.Clear();
            _notesBattle = battle.Id;
        }

        MatchState snapshot = match.State;
        CancellationToken calls = CallsOf(battle, stop);
        foreach (SeatId seat in seats)
        {
            if (roster.SeatOf(seat) is not { } led)
            {
                // A player came back to the seat while the beat's talks settled, so a person plays it and no model is asked.
                GameLog.Debug("Left {0} out of beat {1} of battle {2}, because a person plays it again", seat, battle.Beat, battle.Id);
                continue;
            }

            var input = new BattleConsultInput(_notes.GetValueOrDefault(seat, []));
            _noUnits.Note(battle, seat);
            GameLog.Debug("Consulting {0} for beat {1} of battle {2}", seat, battle.Beat, battle.Id);
            if (battle.SubUnits.Any(unit => unit.Owner == Owner.Of(seat) && unit.Type != UnitType.Missile))
            {
                // A seat with no sub-unit that can act is answered without a model call, which the reference does not count.
                if (!_onBoard.ContainsKey(seat))
                {
                    _marks.Mark(seat, CommanderState.Planning);
                }

                _onBoard[seat] = (battle.Id, battle.Beat);
            }

            _running.Add(RunAsync(seat, battle, led.Commander, snapshot, input, calls));
        }
    }

    /// <summary>Runs the beat's round of talks and posts its results.</summary>
    /// <remarks>
    /// <para>Purpose: Every talk settles before any consultation of the beat starts, as in the reference. A round that fails or is cut off gives the seats no words, and the beat goes on.</para>
    /// <para>When to use: By <see cref="Start"/>, when the last led seat of the beat has been gathered.</para>
    /// <para>Expected outcome: One <see cref="BattleTalkSettled"/>, or none after a stop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="seats">The seats that talk.</param>
    /// <param name="stop">Cancels the round.</param>
    private async Task TalkAsync(Battle battle, ImmutableArray<SeatId> seats, CancellationToken stop)
    {
        if (_notesBattle != battle.Id)
        {
            _notes.Clear();
            _strategies.Clear();
            _notesBattle = battle.Id;
        }

        MatchState snapshot = match.State;
        // A seat whose player came back since the beat opened has no commander any more, and has no words.
        ImmutableArray<TalkJob> jobs = [.. seats.Select(seat => (Seat: seat, Led: roster.SeatOf(seat))).Where(led => led.Led is not null).Select(led => new TalkJob(led.Seat, token => led.Led!.Commander.TalkInBattleAsync(match.Map, snapshot, led.Seat, new BattleConsultInput(_notes.GetValueOrDefault(led.Seat, [])), token)))];
        ImmutableSortedDictionary<int, TalkResult> results = ImmutableSortedDictionary<int, TalkResult>.Empty;
        try
        {
            results = await TalkRound.RunAsync(jobs, TalkRound.Limit, time, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            GameLog.Debug("The talks of beat {0} of battle {1} were stopped", battle.Beat, battle.Id);
            return;
        }
#pragma warning disable CA1031 // A round that fails gives no words, and the beat's consultations still start.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The talks of beat {0} of battle {1} failed", battle.Beat, battle.Id);
        }

        await post(new BattleTalkSettled(battle.Id, battle.Beat, seats, results)).ConfigureAwait(false);
    }

    /// <summary>Stores the words of a beat's talks and starts its consultations.</summary>
    /// <remarks>
    /// <para>Purpose: The consultations are made from the live state, which now holds the talks. Talks of a beat that has passed are dropped.</para>
    /// <para>When to use: On the loop, when <see cref="BattleTalkSettled"/> arrives.</para>
    /// <para>Expected outcome: True when the talks were stored, so that the views are sent again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The event.</param>
    public bool Talked(BattleTalkSettled settled)
    {
        ArgumentNullException.ThrowIfNull(settled);
        if (match.State.Battle is not { } battle || battle.Id != settled.Battle || battle.Beat != settled.Beat)
        {
            GameLog.Debug("Dropped the talks of beat {0} of an earlier battle or beat", settled.Beat);
            return false;
        }

        try
        {
            match.StoreTalkRound(match.State.TurnNumber, settled.Results, (battle.Id, battle.Beat));
        }
#pragma warning disable CA1031 // A fault while the words are stored costs the round its words, and the beat goes on.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The talks of beat {0} of battle {1} could not be stored", battle.Beat, battle.Id);
        }

        ConsultAll(battle, settled.Seats, _stop);
        return true;
    }

    /// <summary>Takes a settled consultation, if it is still wanted.</summary>
    /// <remarks>
    /// <para>Purpose: A plan for a beat or a battle that has passed is dropped. Otherwise the loop commits its orders.</para>
    /// <para>When to use: On the loop, when the event arrives.</para>
    /// <para>Expected outcome: The orders to commit, which are empty for a consultation that gave none, or null when the plan is old. The seat's part of the consultation is in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The event.</param>
    public BeatOrders? Take(BattleConsultationSettled settled)
    {
        ArgumentNullException.ThrowIfNull(settled);
        MarkSettled(settled);
        if (match.State.Battle is not { } battle || battle.Id != settled.Battle || battle.Beat != settled.Beat)
        {
            GameLog.Debug("Dropped the plan of {0} for beat {1} of an earlier battle or beat", settled.Seat, settled.Beat);
            return null;
        }

        _strategies[settled.Seat] = settled.Plan.Strategy;

        // The consultation worked on a copy, so its marks (the last consultation turn, the cleared losses and combat, the beat's entry) are put into the live state here.
        if (settled.Plan.Planning is { } planning)
        {
            match.Adopt(planning.PutInto(match.Map, match.State));

            // The reference clears a seat's combat marks only when the consultation that the policy asked for after a beat succeeds, and not for the consultation of a planning beat.
            if (settled.Plan.Outcome == ConsultOutcomeKind.Finished && _decided is { } decided && decided.Battle == settled.Battle && decided.Beat == settled.Beat && !decided.Skipped.Contains(settled.Seat))
            {
                match.Adopt(match.State.WithSeat(settled.Seat, own => own with { Memory = own.Memory with { CombatSinceConsultation = [] } }));
            }
        }

        return settled.Plan.Orders ?? BeatOrders.None;
    }

    /// <summary>Shows on the status board that a seat's battle consultation ended.</summary>
    /// <remarks>
    /// <para>Purpose: The board counts a consultation and its thinking time when a planning seat turns Ready, or turns Timed out after its cost rose, as for a strategic consultation.</para>
    /// <para>When to use: By <see cref="Take"/>, for every settled consultation, also one for a beat that has passed.</para>
    /// <para>Expected outcome: A seat that the board showed as planning is Ready, or Timed out after the pool's deadline. Any other seat is left as it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The event.</param>
    private void MarkSettled(BattleConsultationSettled settled)
    {
        // A late answer of an earlier beat or battle leaves the board alone, because a newer call, or the seat's turn, may show there now.
        if (!_onBoard.TryGetValue(settled.Seat, out (BattleId Battle, int Beat) shown) || shown != (settled.Battle, settled.Beat))
        {
            return;
        }

        _onBoard.Remove(settled.Seat);

        if (settled.Plan.Outcome == ConsultOutcomeKind.WallClock && roster.Board is { } board)
        {
            board.Set(settled.Seat, CommanderState.TimedOut, true, (match.State.TurnNumber, board.WaitedBy(settled.Seat)), roster.SeatOf(settled.Seat)?.Commander.ModelId);
            return;
        }

        _marks.Mark(settled.Seat, CommanderState.Ready);
    }

    /// <summary>Keeps each consulted seat's note of the beat that resolved, and decides who is asked next.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's next consultation reads what it planned and what it lost. The notes stay in memory only, and a battle that ended takes them with it. The reference's policy then names the seats that are consulted for the next beat.</para>
    /// <para>When to use: After each beat resolves.</para>
    /// <para>Expected outcome: Each seat that was consulted for the beat has a note, and a finished battle leaves none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat that resolved.</param>
    /// <param name="step">The resolved beat.</param>
    public void Resolved(int beat, BeatStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        BeatLossNote? losses = step.Result is { } result && step.Playback is { } playback ? BeatLossNote.Capture(result, playback) : null;
        foreach ((SeatId seat, string? strategy) in _strategies)
        {
            Owner own = Owner.Of(seat);
            _notes[seat] = _notes.GetValueOrDefault(seat, []).Add(new BattleBeatNote(beat, strategy, losses?.Own(own) ?? PlayerLossSummary.Empty, losses?.Others(own) ?? PlayerLossSummary.Empty));
        }

        _strategies.Clear();
        _gathering.Clear();
        if (step.Ended)
        {
            _notes.Clear();
            _started.Clear();
            _decided = null;
            return;
        }

        Decide(step);
    }

    /// <summary>Gives a seat's notes of the beats of the open battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper copy the notes into the match file.</para>
    /// <para>When to use: Just before the match is written.</para>
    /// <para>Expected outcome: The notes in beat order, and none when no battle is open or the notes belong to an earlier battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public ImmutableArray<BattleBeatNote> NotesOf(SeatId seat) =>
        match.State.Battle is { } battle && _notesBattle == battle.Id ? _notes.GetValueOrDefault(seat, []) : [];

    /// <summary>Puts the notes of a loaded battle back.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a model-led party of a loaded battle the notes of its earlier beats.</para>
    /// <para>When to use: Before the first consultation of the session.</para>
    /// <para>Expected outcome: The notes belong to the battle, and the next consultation passes them on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The open battle.</param>
    /// <param name="notes">The notes of each seat.</param>
    public void Restore(BattleId battle, IReadOnlyDictionary<SeatId, ImmutableArray<BattleBeatNote>> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        _notes.Clear();
        foreach ((SeatId seat, ImmutableArray<BattleBeatNote> own) in notes.Where(pair => !pair.Value.IsDefaultOrEmpty))
        {
            _notes[seat] = own;
        }

        _notesBattle = battle;
    }

    /// <summary>Asks the reference's consult policy which seats are consulted for the next beat.</summary>
    /// <param name="step">The beat that resolved.</param>
    private void Decide(BeatStep step)
    {
        if (match.State.Battle is not { } battle || step.Playback is not { } playback)
        {
            _decided = null;
            return;
        }

        HashSet<SeatId> asked = [];
        List<SeatId> ledSeats = [];
        foreach (SeatId seat in BattleConsults.Seats(match.State, battle))
        {
            bool led = roster.SeatOf(seat) is not null;
            BattleConsultDecision decision = BattleConsults.Evaluate(match.State, battle, playback, seat, led);
            decision = BattleConsults.WithUnreadMessages(match.State, decision, led && roster.SeatOf(seat)!.Commander.Settings.Messages);
            if (led)
            {
                ledSeats.Add(seat);
            }

            if (decision.Status == BattleConsultStatus.Consult)
            {
                asked.Add(decision.Seat ?? seat);
            }
        }

        // Only a seat that a model led and the policy left alone is kept, so a seat that a load hands to a model is asked.
        _decided = (battle.Id, battle.Beat, [.. ledSeats.Where(seat => !asked.Contains(seat))]);
    }

    /// <summary>Gives the led seats that the next beat leaves alone, for the match file.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper write the verdict, so that a load asks the same parties.</para>
    /// <para>When to use: Just before the match is written.</para>
    /// <para>Expected outcome: The verdict for the open battle's beat, or null when none was made for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleSkips? Skips() =>
        match.State.Battle is { } battle && _decided is { } decided && decided.Battle == battle.Id && decided.Beat == battle.Beat
            ? new BattleSkips(battle.Id.Value, battle.Beat, [.. decided.Skipped.OrderBy(seat => seat.Number)])
            : null;

    /// <summary>Puts the verdict of a loaded battle back.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded battle leaves alone the parties that the stopped match would have left alone at the open beat.</para>
    /// <para>When to use: Before the first consultation of the session.</para>
    /// <para>Expected outcome: The verdict holds for the beat that it names. A verdict for another battle or beat is ignored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="skips">The stored verdict.</param>
    public void RestoreSkips(BattleSkips skips)
    {
        ArgumentNullException.ThrowIfNull(skips);
        if (match.State.Battle is { } battle && battle.Id.Value == skips.Battle && battle.Beat == skips.Beat)
        {
            _decided = (battle.Id, battle.Beat, [.. skips.Skipped]);
        }
    }

    /// <summary>Waits for the consultations that still run.</summary>
    /// <remarks>
    /// <para>Purpose: The end of the match waits for what it started.</para>
    /// <para>When to use: When the session closes, after the stop token is cancelled.</para>
    /// <para>Expected outcome: Every started consultation has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async Task WhenAllAsync()
    {
        await Task.WhenAll(_running.ToArray()).ConfigureAwait(false);
        _calls?.Dispose();
        _endedCalls.ForEach(source => source.Dispose());
        _endedCalls.Clear();
    }

    /// <summary>Ends the calls of a battle that is no longer open.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that a player leaves ends before its beat resolves, while a party's call may still be out. That call must not run on beside the seat's next call, for the turn or for the next battle, and its late answer must not settle the board of the newer call.</para>
    /// <para>When to use: On the loop, after every event and before anything asks a seat again.</para>
    /// <para>Expected outcome: When the battle of the running calls has ended, their talks and consultations are cancelled and post nothing, and each seat that the board showed planning for them is Ready, as its answer would have made it. Nothing changes while that battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void EndCalls()
    {
        if (_callsBattle is not { } running || match.State.Battle?.Id == running)
        {
            return;
        }

        GameLog.Debug("Ended the calls of battle {0}, which is over", running);
        _calls!.Cancel();
        _endedCalls.Add(_calls);
        _calls = null;
        _callsBattle = null;
        _gathering.Clear();
        _noUnits.ClearAll();
        foreach (SeatId seat in _onBoard.Where(pair => pair.Value.Battle == running).Select(pair => pair.Key).ToList())
        {
            _onBoard.Remove(seat);
            _marks.Mark(seat, CommanderState.Ready);
        }
    }

    /// <summary>Gives the token of a battle's calls, which the session's stop and the battle's end both cancel.</summary>
    /// <param name="battle">The battle.</param>
    /// <param name="stop">The session's stop.</param>
    private CancellationToken CallsOf(Battle battle, CancellationToken stop)
    {
        EndCalls();
        if (_callsBattle != battle.Id)
        {
            _calls = CancellationTokenSource.CreateLinkedTokenSource(stop);
            _callsBattle = battle.Id;
        }

        return _calls!.Token;
    }

    /// <summary>Runs one consultation and posts its event.</summary>
    /// <remarks>
    /// <para>Purpose: A failed or timed-out consultation gives an empty plan, and a stop posts nothing.</para>
    /// <para>When to use: By <see cref="Start"/>.</para>
    /// <para>Expected outcome: One event, or none after a stop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="battle">The battle, for the event.</param>
    /// <param name="commander">The seat's commander.</param>
    /// <param name="snapshot">The state the consultation reads.</param>
    /// <param name="input">The seat's notes.</param>
    /// <param name="stop">Cancels the consultation.</param>
    private async Task RunAsync(SeatId seat, Battle battle, ModelCommander commander, MatchState snapshot, BattleConsultInput input, CancellationToken stop)
    {
        BattleModelPlan plan;
        try
        {
            Task<BattleModelPlan> planning = Task.Run(() => commander.PlanBeatAsync(match.Map, snapshot, seat, input, stop), CancellationToken.None);
            plan = await planning.WaitAsync(deadline, time, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            GameLog.Debug("The consultation of {0} for beat {1} was stopped", seat, battle.Beat);
            return;
        }
#pragma warning disable CA1031 // One seat's fault, or its timeout, gives an empty plan and the beat still resolves.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} for beat {1} gave no plan", seat, battle.Beat);
            plan = new BattleModelPlan(null, null) { Outcome = exception is TimeoutException ? ConsultOutcomeKind.WallClock : ConsultOutcomeKind.Failed };
        }

        await post(new BattleConsultationSettled(seat, battle.Id, battle.Beat, plan)).ConfigureAwait(false);
    }
}
