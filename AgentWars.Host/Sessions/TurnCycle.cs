using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Orders;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Turns;
using AgentWars.Host.Commanders;
using AgentWars.Host.Recording;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Sessions;

/// <summary>What <see cref="TurnCycle"/> works with.</summary>
/// <remarks>
/// <para>Purpose: Groups the parts of a session that the turn cycle reads, so that its constructor takes one argument.</para>
/// <para>When to use: By <see cref="HostSession"/> when it makes its turn cycle.</para>
/// <para>Expected outcome: Every member is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TurnCycleParts
{
    /// <summary>The seats of the match.</summary>
    public required SessionSeats Seating { get; init; }

    /// <summary>The list of seats as it is now, after any handover.</summary>
    public SeatList Seats => Seating.Current;

    /// <summary>The match.</summary>
    public required HostedMatch Match { get; init; }

    /// <summary>The seat claims.</summary>
    public required SeatClaims Claims { get; init; }

    /// <summary>The observers.</summary>
    public required Observers Observers { get; init; }

    /// <summary>Sends views and playbacks.</summary>
    public required SessionBroadcast Broadcast { get; init; }

    /// <summary>The message feed that is flushed with each view.</summary>
    public required MessageFeed Feed { get; init; }

    /// <summary>The AI consultations.</summary>
    public required AiConsultations Consultations { get; init; }

    /// <summary>Keeps the state after each resolved turn.</summary>
    public required SessionKeeper Keeper { get; init; }

    /// <summary>The last turn of the match.</summary>
    public required int TurnLimit { get; init; }

    /// <summary>Consults the model-led parties of a battle.</summary>
    public required BattleConsultations Battling { get; init; }

    /// <summary>Checks battle requests and sends battle offers.</summary>
    public required BattleRequests Offers { get; init; }

    /// <summary>Whether an all-AI match with no observer waits for one.</summary>
    public required bool WaitsForObserver { get; init; }

    /// <summary>The commanders, whose planning switch a battle started in planning keeps.</summary>
    public required CommanderRoster Roster { get; init; }

    /// <summary>How the consultations of a turn relate to the battles that open it.</summary>
    /// <remarks>
    /// <para>Purpose: The turn cycle asks it when to begin the consultations, whether a battle waits for a plan, and when planning opens.</para>
    /// <para>When to use: Set when the session is built.</para>
    /// <para>Expected outcome: The session's opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TurnOpening Opening { get; init; }
}

/// <summary>The turn's readiness rules and its resolution.</summary>
/// <remarks>
/// <para>Purpose: Decides when the turn can resolve, resolves it, and sends the views of the next one. It holds the turn's commitments.</para>
/// <para>When to use: By <see cref="HostSession"/>, on its one thread.</para>
/// <para>Expected outcome: One resolution at a time, each followed by empty commitments.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">What the cycle works with.</param>
internal sealed class TurnCycle(TurnCycleParts parts)
{
    /// <summary>Who is done planning.</summary>
    /// <remarks>
    /// <para>Purpose: Records who is done planning, which decides when the turn can resolve.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Replaced by an empty one after each resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnCommitments Commitments { get; private set; } = new();

    /// <summary>Checks battle requests and sends battle offers.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the request checks reach the one place that knows the offers.</para>
    /// <para>When to use: By the request switch.</para>
    /// <para>Expected outcome: The session's battle requests.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleRequests Offers => parts.Offers;

    /// <summary>Gets the keeper that writes the match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the request classes tell it about the changes that the live match accepted.</para>
    /// <para>When to use: When the requests are made.</para>
    /// <para>Expected outcome: The session's keeper.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SessionKeeper Keeper => parts.Keeper;

    /// <summary>Tells whether the current turn can resolve.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for any battle to end, for every human seat to have joined once, then for each seat to commit, be a vacant human seat or be knocked out.</para>
    /// <para>When to use: Before the loop reads each event.</para>
    /// <para>Expected outcome: True when the turn may resolve.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanResolve() =>
        !parts.Match.Battles.Busy
        && parts.Claims.EveryHumanSeatWasClaimed
        && parts.Seats.Seats.All(seat => Commitments.HasCommitted(seat.Id) || parts.Claims.IsVacant(seat) || !parts.Match.IsActive(seat.Id))
        && ObserversAllow();

    /// <summary>Tells whether the observers let the turn resolve.</summary>
    /// <remarks>
    /// <para>Purpose: While a human seat is playing, observers do not matter. With none playing and an observer watching, the turn waits until every observer has asked for it. With none playing and no observer, a match that waits for an observer waits, and any other runs on.</para>
    /// <para>When to use: By <see cref="CanResolve"/>.</para>
    /// <para>Expected outcome: True when the turn may resolve.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool ObserversAllow() =>
        AnyHumanPlays() || (parts.Observers.Count == 0 ? !parts.WaitsForObserver : parts.Observers.AllAskedFor(parts.Match.State.TurnNumber));

    /// <summary>Tells whether any human seat is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Observing is allowed only when none is, and a vacant human seat counts as playing.</para>
    /// <para>When to use: By <see cref="ObserversAllow"/> and the observe request.</para>
    /// <para>Expected outcome: True when some human seat has not been knocked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AnyHumanPlays() => parts.Seats.Seats.Any(seat => seat.Kind == SeatKind.Human && parts.Match.IsActive(seat.Id));

    /// <summary>Resolves the turn and starts the next one.</summary>
    /// <remarks>
    /// <para>Purpose: Resolves the turn with all committed moves, ends the match at the turn limit, then consults AI seats and sends new views. A turn with battle offers waits for their answers, and <see cref="Resume"/> finishes it.</para>
    /// <para>When to use: When <see cref="CanResolve"/> is true.</para>
    /// <para>Expected outcome: The state moves to the next turn. After the last turn no consultation starts and no view is sent, because the match-end message replaces it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stop">Ends the new consultations when the match ends.</param>
    public void ResolveTurn(CancellationToken stop)
    {
        _resolvedTurn = parts.Match.State.TurnNumber;
        parts.Keeper.DropBase();
        if (!parts.Match.Resolve(Commitments.Orders))
        {
            // The turn finishes when its battle offers are answered, and its commitments stay until then.
            Held = true;
            SendViews();
            return;
        }

        Complete(stop);
    }

    /// <summary>Finishes what a battle held back.</summary>
    /// <remarks>
    /// <para>Purpose: Completes a held turn once its offers are answered, begins the due consultations of the new turn beside its first battle, plays the battle, and opens planning once the last battle has ended.</para>
    /// <para>When to use: By the loop after every event.</para>
    /// <para>Expected outcome: True when it did something, so that the loop checks again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stop">Ends the new consultations when the match ends.</param>
    public bool Resume(CancellationToken stop)
    {
        if (parts.Offers.Announce())
        {
            return true;
        }

        if (Held && !parts.Match.Battles.OffersOpen)
        {
            Held = false;
            Complete(stop);
            return true;
        }

        // Nothing else stands in this one if. A pause, or a change of a seat's commander, goes just before the consultations begin.
        if (parts.Opening.ShouldBegin())
        {
            parts.Opening.Began();
            BeginConsultations(stop);
            SendViews();
            return true;
        }

        if (PlayBattle(stop))
        {
            return true;
        }

        if (parts.Opening.TryOpenPlanning())
        {
            PlanningOpened();
            return true;
        }

        return false;
    }

    /// <summary>Opens planning for the human seats, and asks every AI seat that nobody has asked.</summary>
    /// <remarks>
    /// <para>Purpose: The moment when the last battle has ended, or at once when the turn has none. It is the place for a human turn clock. It is also the one place that asks the AI seats that have no commitment and are not pending: a seat handed over after the gate opened, one that the player started again or gave a new model after the first beat, and one that a load found without a plan.</para>
    /// <para>When to use: Once for each opening of planning, from <see cref="Resume"/>.</para>
    /// <para>Expected outcome: Every active AI seat is committed, pending or asked, so that nothing waits for a seat that nobody asks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void PlanningOpened()
    {
        foreach (SeatId seat in parts.Seats.Seats.Where(candidate => candidate.Kind == SeatKind.Ai && parts.Match.IsActive(candidate.Id)).Select(candidate => candidate.Id).ToList())
        {
            if (!Commitments.HasCommitted(seat) && !parts.Consultations.Pending.Seats.Contains(seat))
            {
                GameLog.Debug("Planning opened, so {0} is asked for its turn", seat);
                parts.Consultations.Restart(seat);
            }
        }

        SendViews();
    }

    /// <summary>Starts a battle that a human chose during planning.</summary>
    /// <remarks>
    /// <para>Purpose: The planning entry. Every AI seat's commitment is withdrawn and its consultations are cancelled, because the battle changes the state its plan was made on. The seats plan again when the last battle has ended.</para>
    /// <para>When to use: When a seated human sends <see cref="StartBattleRequest"/>.</para>
    /// <para>Expected outcome: Null when the battle runs, with the match file written. Otherwise the rejection, and nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the human.</param>
    /// <param name="request">The request.</param>
    /// <param name="ready">Whether the seat is Ready.</param>
    public RequestRejected? StartBattle(SeatId seat, StartBattleRequest request, bool ready)
    {
        if (parts.Offers.Start(seat, request, ready) is { } rejection)
        {
            return rejection;
        }

        foreach (SeatId ai in parts.Seats.Seats.Where(candidate => candidate.Kind == SeatKind.Ai).Select(candidate => candidate.Id))
        {
            Commitments.Withdraw(ai);
        }

        // Stop turns the planning switch off, which is the player's setting and not the battle's, so it is put back.
        bool planning = parts.Roster.PlanningOn;
        parts.Consultations.Stop(out _);
        parts.Roster.SetPlanning(planning);
        parts.Consultations.Pending.Clear();
        parts.Opening.NoteDue(true);
        GameLog.Info("{0} started a battle during planning", seat);
        parts.Keeper.DropBase();
        parts.Keeper.Keep();
        return null;
    }

    /// <summary>Plays the parts of a battle that need no player.</summary>
    /// <remarks>
    /// <para>Purpose: With no observer attached and none awaited, as in the console, the offer of an all-AI turn is fought and each beat between scripted seats is played at once. A model-led seat, a human and an observer decide for themselves, through their own calls. A vacant human party misses its beats while another human party holds its seat, and the battle pauses while none does.</para>
    /// <para>When to use: By <see cref="Resume"/>, after every event.</para>
    /// <para>Expected outcome: True when it answered an offer or played a beat, so that the loop checks again. The match file holds the state after each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool PlayBattle(CancellationToken stop)
    {
        BattleRunner battles = parts.Match.Battles;
        bool console = parts.Observers.Count == 0 && !parts.WaitsForObserver;
        if (console && battles.AwaitsAiOnlyChoice)
        {
            battles.AnswerAiOnly(true);
            return true;
        }

        if (parts.Match.State.Battle is null)
        {
            return false;
        }

        // The turn's plans of the AI sides come first. The battle starts no talk and no consultation, and resolves no beat, until every seat that was asked has answered.
        if (parts.Opening.WaitsForTurnPlans)
        {
            return false;
        }

        bool moved = false;
        foreach (SeatId seat in battles.Parties.Where(IsAi))
        {
            if (parts.Battling.Wants(seat))
            {
                moved |= parts.Battling.Start(seat, stop);
            }
            else if (!battles.HasPlan(seat))
            {
                battles.CommitBeat(seat, BeatOrders.None);
                moved = true;
            }
        }

        if (Paused())
        {
            // No beat is played until a human party reclaims its seat, and the loop reads its queue meanwhile.
            return moved;
        }

        foreach (SeatId seat in battles.Parties.Where(seat => parts.Claims.EveryHumanSeatWasClaimed && !IsAi(seat) && !battles.HasPlan(seat) && parts.Claims.IsVacant(parts.Seats.Seats.First(row => row.Id == seat))))
        {
            // A vacant human beside a seated human party misses its beats with empty orders, and the battle does not wait for it.
            battles.CommitBeat(seat, BeatOrders.None);
            moved = true;
        }

        bool allAi = battles.Parties.All(IsAi);

        // A battle of AI parties only waits for its observer, except while a human seat still plays elsewhere: nobody may observe then, and every human seat was claimed.
        bool humansPlayOn = AnyHumanPlays() && parts.Claims.EveryHumanSeatWasClaimed;
        if (!battles.BeatIsReady || (allAi && !console && !battles.ObserverReady && !humansPlayOn))
        {
            return moved;
        }

        SeatId[] humansWithPlan = [.. battles.Parties.Where(seat => !IsAi(seat) && battles.HasPlan(seat))];
        int beat = parts.Match.State.Battle?.Beat ?? 0;
        StepKey beatKey = StepKey.Of(parts.Match.State);
        var plans = battles.Plans;
        BeatStep step = battles.ResolveBeat();
        parts.Battling.Resolved(beat, step);
        GameLog.Debug("Played a beat of a battle, ended {0}", step.Ended);
        RecordBeat(beatKey, plans, step);
        if (step.Result is null)
        {
            parts.Keeper.Keep();
        }
        else
        {
            parts.Keeper.KeepStep();
        }
        SendViews();
        BeatRefusals.Send(parts.Claims, battles, humansWithPlan, step);
        return true;
    }

    /// <summary>Tells whether the battle waits for a human party to come back, and logs each change.</summary>
    /// <remarks>
    /// <para>Purpose: A battle whose human parties have all dropped pauses until one of them reclaims its seat, so the player can carry on, and the session reads its queue meanwhile instead of playing empty beats.</para>
    /// <para>When to use: By <see cref="PlayBattle"/>, before the vacant parties' beats are committed.</para>
    /// <para>Expected outcome: True while it waits. The pause and the return are each logged once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool Paused()
    {
        bool paused = parts.Claims.BattleWaitsForReturn(parts.Match.State.Battle);
        if (paused != _paused)
        {
            _paused = paused;
            GameLog.Info(paused ? "The battle on turn {0} waits for a human party to return" : "The battle on turn {0} no longer waits for a human party", parts.Match.State.TurnNumber);
        }

        return paused;
    }

    /// <summary>Tells whether the battle was waiting for a human party when last checked.</summary>
    private bool _paused;

    /// <summary>Takes the orders of a model-led party into the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Commits what a consultation gave, unless it is for a beat that has passed, and sends the views.</para>
    /// <para>When to use: By the loop, when a battle consultation settles.</para>
    /// <para>Expected outcome: The seat has orders for the beat, which are empty after a failed consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The event.</param>
    public void BattleConsulted(BattleConsultationSettled settled)
    {
        if (parts.Battling.Take(settled) is { } orders)
        {
            parts.Match.Battles.CommitBeat(settled.Seat, orders);
            SendViews();
        }
    }

    /// <summary>Tells whether a seat is an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: A battle waits for a human to commit, and an AI seat commits by itself.</para>
    /// <para>When to use: When a beat is planned.</para>
    /// <para>Expected outcome: True for a seat of the AI kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private bool IsAi(SeatId seat) => parts.Seats.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Ai);

    /// <summary>Tells whether the turn is held for its battle offers.</summary>
    private bool _held;

    /// <summary>Gets whether the turn is held for its battle offers.</summary>
    /// <remarks>
    /// <para>Purpose: From a paused resolution until <see cref="Complete"/> nothing may be written, and the keeper reads the same flag.</para>
    /// <para>When to use: By the cycle and its tests.</para>
    /// <para>Expected outcome: True between the first offer and the end of the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Held
    {
        get => _held;
        private set
        {
            _held = value;
            parts.Keeper.Held = value;
        }
    }

    /// <summary>The token of the running consultations, for a seat that joins them after a handover.</summary>
    private CancellationToken _stop;

    /// <summary>Makes the consultation of a seat that was just handed to an AI commander.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that was waiting for a person must plan its turn now, or the turn would wait for it for ever.</para>
    /// <para>When to use: After the state and the seat list took the handover.</para>
    /// <para>Expected outcome: The seat consults at once, unless the consultations wait for a battle, in which case they all start when it ends. The ready marks of a person are gone, because a handover starts the seat's plan again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void SeatHandedToAi(SeatId seat)
    {
        Commitments.Withdraw(seat);

        // While the gate is closed, or when no battle is open, the seat plans at once. Otherwise planning asks it when the last battle has ended.
        if (!Held && !parts.Opening.Due && parts.Opening.MayAskNow())
        {
            parts.Consultations.StartSeat(seat);
        }
    }

    /// <summary>The number of the turn that resolved last, which keys its events. The state already counts the next turn.</summary>
    private int _resolvedTurn;

    /// <summary>Records a beat that was resolved: what each party ordered, the resolution with its dice and, when the beat ended the battle, the end.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the events of a beat under the beat's own step key. A refused beat records nothing.</para>
    /// <para>When to use: Right after <see cref="BattleRunner.ResolveBeat"/>.</para>
    /// <para>Expected outcome: One <c>tactical_orders_committed</c> for each party, one <c>tactical_resolution</c>, and one <c>battle_ended</c> when the beat ended the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The beat's step key, read before the beat was resolved.</param>
    /// <param name="plans">What each party committed, read before the beat was resolved.</param>
    /// <param name="step">The beat's result.</param>
    private void RecordBeat(StepKey key, ImmutableArray<(SeatId Seat, BeatOrders Orders)> plans, BeatStep step)
    {
        if (step.Result is not { } result)
        {
            return;
        }

        MatchRecorder recorder = parts.Keeper.Recorder;
        foreach ((SeatId seat, BeatOrders orders) in plans)
        {
            recorder.Add(key, RecordTypes.TacticalOrdersCommitted, seat, orders);
        }

        recorder.Add(key, RecordTypes.TacticalResolution, null, step.Playback ?? throw new InvalidOperationException("A resolved beat has a playback."));
        if (step.End is { } end && key.Battle is { } battle)
        {
            recorder.Add(key, RecordTypes.BattleEnded, null, new BattleEndedFacts(battle, result.Battle.EndReason, end.Destroyed, ResolvedBeat.WinnerOf(result.Battle)));
            recorder.MarkEnded(battle);
        }
    }

    /// <summary>Records the resolved turn: what each seat ordered, the resolution with its dice and what each seat was shown.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the events of the turn at the head of the step that is about to be written, before any battle that the turn started.</para>
    /// <para>When to use: In <see cref="Complete"/>, before the commitments are replaced.</para>
    /// <para>Expected outcome: Events keyed to the turn that resolved. A match that its victory rule ended also gets <c>match_ended</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void RecordTurn()
    {
        var step = new StepKey(_resolvedTurn, null, 0);
        List<MatchRecord> events = [];
        foreach ((SeatId seat, OrderSet orders) in Commitments.Orders.OrderBy(pair => pair.Key.Number))
        {
            events.Add(new MatchRecord(step, RecordTypes.OrdersCommitted, seat, orders));
        }

        if (parts.Match.LastResult is { } result)
        {
            events.Add(new MatchRecord(step, RecordTypes.StrategicResolution, null, new StrategicResolutionFacts(result.FullPlayback, result.Reports, result.SpentMissiles)));
            foreach (SeatPlayback own in result.Playbacks)
            {
                events.Add(new MatchRecord(step, RecordTypes.SeatPlayback, own.Seat, new SeatPlaybackFacts(own.Playback, result.Reports.FirstOrDefault(report => report.Seat == own.Seat))));
            }
        }

        foreach (IGrouping<SeatId, AgentWars.Core.Recordings.SightBeam> lines in parts.Match.LastSights.GroupBy(beam => beam.Seat).OrderBy(group => group.Key.Number))
        {
            events.Add(new MatchRecord(step, RecordTypes.SightCues, lines.Key, new SightCuesFacts([.. lines])));
        }

        for (int index = events.Count - 1; index >= 0; index--)
        {
            parts.Keeper.Recorder.Add(events[index].Step, events[index].Type, events[index].Seat, events[index].Payload, first: true);
        }

        if (parts.Match.IsEnded && parts.Match.State.Result is { } ended)
        {
            parts.Keeper.Recorder.Add(StepKey.Of(parts.Match.State), RecordTypes.MatchEnded, null, new MatchEndedFacts(ended, [.. parts.Match.State.Seats.Select(seat => new EndedSeat(seat.Id, seat.Place, seat.Tally))]));
        }
    }

    /// <summary>Takes the resolved turn into the session.</summary>
    /// <remarks>
    /// <para>Purpose: The end of a resolution, whether the turn ran at once or waited for its offers.</para>
    /// <para>When to use: By <see cref="ResolveTurn"/> and <see cref="Resume"/>.</para>
    /// <para>Expected outcome: Stored, with the playbacks sent, and the consultations started unless a battle is queued, in which case they start when it has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stop">Ends the new consultations when the match ends.</param>
    private void Complete(CancellationToken stop)
    {
        RecordTurn();
        Commitments = new TurnCommitments();
        parts.Observers.DropOutSeats(parts.Match.IsActive);
        parts.Broadcast.SendPlaybacks();

        // The resolved turn is written first and the run is ended after it, so that the file keeps the open state of the next turn and can be played on.
        parts.Keeper.KeepStep();
        if (!parts.Match.IsEnded && parts.Match.State.TurnNumber > parts.TurnLimit)
        {
            parts.Match.EndByHost();
            parts.Match.Battles.Abandon();
        }

        DiplomacyLog.Counts(parts.Match.State);
        GameLog.Debug("Resolved to turn {0}", parts.Match.State.TurnNumber);
        if (parts.Match.IsEnded)
        {
            return;
        }

        StartConsultations(stop);
        SendViews();
    }

    /// <summary>Notes that the consultations of the turn are due.</summary>
    /// <remarks>
    /// <para>Purpose: The consultations begin in <see cref="Resume"/>, beside the turn's first battle when it opens with one. The battle then waits for the AI sides' plans, so a talk or a consultation of the battle never races the turn's.</para>
    /// <para>When to use: When the session starts and after each resolved turn.</para>
    /// <para>Expected outcome: The turn is due, and the next resume begins its consultations, or waits for the battles in a loaded match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stop">Ends the consultations when the match ends.</param>
    public void StartConsultations(CancellationToken stop)
    {
        _stop = stop;
        parts.Opening.NoteDue(false);
    }

    /// <summary>Starts a whole turn's consultations from a fresh planning base.</summary>
    /// <remarks>
    /// <para>Purpose: Every start of a turn's consultations takes the base first, so that no path misses it.</para>
    /// <para>When to use: By <see cref="StartConsultations"/> and after a battle.</para>
    /// <para>Expected outcome: The keeper holds the state from just before the consultations, and they run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stop">Stops the consultations.</param>
    private void BeginConsultations(CancellationToken stop)
    {
        _stop = stop;
        parts.Keeper.BeginPlanning();
        parts.Consultations.Start(parts.Seats, stop);
    }

    /// <summary>Sends each client its own view.</summary>
    /// <remarks>
    /// <para>Purpose: Seated clients get a seat view and observers an observer view, each built for one seat or for every side only, which is how fog is enforced.</para>
    /// <para>When to use: After every change that other players can see: a claim, a drop, a commitment, a withdrawal, a dismissal or a resolution.</para>
    /// <para>Expected outcome: Every client with a role gets its own view and the public status of all seats. A client that reads slowly may get only the newest of several seat views. Clients with no role get nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void SendViews()
    {
        parts.Broadcast.SendViews(parts.Claims.Statuses(Commitments, parts.Match.State.Battle));
        parts.Broadcast.SendBattle();
        parts.Feed.Flush();
    }
}
