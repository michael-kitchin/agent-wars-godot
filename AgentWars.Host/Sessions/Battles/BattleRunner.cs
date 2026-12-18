using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Holds a turn for its battle offers, and queues and starts the battles that were chosen.</summary>
/// <remarks>
/// <para>Purpose: The host's side of the tactical battle: the paused turn, the offers each human answers in seat order, the AI-only offer, the queue of battles to fight and the one that is active. It only calls the rules of the core, and changes the match's state through <see cref="HostedMatch"/>.</para>
/// <para>When to use: One for each match, made by <see cref="HostedMatch"/>. Only the session's loop calls it.</para>
/// <para>Expected outcome: Idle in a match with the battles off: the turn then never pauses.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match, whose state the runner changes.</param>
/// <param name="map">The map.</param>
/// <param name="random">The random sources of the match.</param>
internal sealed class BattleRunner(HostedMatch match, GameMap map, IRandomSources random)
{
    /// <summary>The turn that waits for the answers to its offers.</summary>
    private PausedTurn? _paused;

    /// <summary>The state the paused turn started from.</summary>
    private MatchState? _gathered;

    /// <summary>The offers of the paused turn.</summary>
    private BattleOfferSet _offers = new([], null);

    /// <summary>The humans that have answered or been dropped from the offers.</summary>
    private readonly HashSet<SeatId> _answered = [];

    /// <summary>The humans that fight a battle that is already chosen, who are offered no other.</summary>
    private readonly HashSet<SeatId> _involved = [];

    /// <summary>The hexes chosen so far, in the order they were chosen.</summary>
    private readonly List<HexCell> _chosen = [];

    /// <summary>The orders each party has committed for the beat in progress.</summary>
    private readonly Dictionary<SeatId, BeatOrders> _plans = [];

    /// <summary>The parties that have asked to leave the battle.</summary>
    private readonly HashSet<SeatId> _exiting = [];

    /// <summary>The hexes of the battles that are still to be fought, in order.</summary>
    private readonly Queue<HexCell> _queue = new();

    /// <summary>Tells whether the turn waits for answers to its offers.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session leave the turn unresolved while a seat or the observer has an offer to answer.</para>
    /// <para>When to use: By the readiness rules and by the request checks.</para>
    /// <para>Expected outcome: True from the pause until the last offer is answered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OffersOpen => _paused is not null;

    /// <summary>Tells whether a battle stands in the way of the strategic turn.</summary>
    /// <remarks>
    /// <para>Purpose: While offers are open, battles are queued or one is active, no seat may edit, be Ready or take Ready back, and the turn cannot resolve.</para>
    /// <para>When to use: By the readiness rules and by the request checks.</para>
    /// <para>Expected outcome: False in a match with the battles off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Busy => OffersOpen || _queue.Count > 0 || match.State.Battle is not null;

    /// <summary>The human whose answer the offers wait for.</summary>
    /// <remarks>
    /// <para>Purpose: Humans answer one at a time, in seat order.</para>
    /// <para>When to use: While <see cref="OffersOpen"/>.</para>
    /// <para>Expected outcome: The first human with an offered hex who has not answered and is not already in a chosen battle, or null when none is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Asking => Next()?.Seat;

    /// <summary>Tells whether the offer of an all-AI turn waits for its choice.</summary>
    /// <remarks>
    /// <para>Purpose: With no human seat playing, the observer or the host's own rule makes the choice.</para>
    /// <para>When to use: While <see cref="OffersOpen"/>.</para>
    /// <para>Expected outcome: True when the offer set holds an AI-only offer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AwaitsAiOnlyChoice => OffersOpen && _offers.AiOnly is not null;

    /// <summary>The hexes a human may still choose from.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that another human chose earlier drops out of later offers.</para>
    /// <para>When to use: To show or check an offer.</para>
    /// <para>Expected outcome: The seat's offered hexes in the order they were offered, less the chosen ones. Empty when there is no offer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The human seat.</param>
    public ImmutableArray<HexCell> OfferedTo(SeatId seat) =>
        _offers.Seats.FirstOrDefault(offer => offer.Seat == seat) is { } own ? [.. own.Offered.Where(hex => !_chosen.Contains(hex))] : [];

    /// <summary>The contested hexes that are open to a choice, with who holds them.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host tell the chooser what each hex would be fought against.</para>
    /// <para>When to use: To announce an offer.</para>
    /// <para>Expected outcome: For a seat, its offered hexes less the chosen ones. For no seat, the hex of the AI-only offer. Empty when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The human seat, or null for the offer between AI seats.</param>
    public ImmutableArray<MeleeCandidate> CandidatesFor(SeatId? seat)
    {
        if (!OffersOpen)
        {
            return [];
        }

        IEnumerable<HexCell> hexes = seat is { } human ? OfferedTo(human) : _offers.AiOnly?.Chosen is { } chosen ? [chosen] : [];
        return [.. hexes.Select(hex => _paused!.Candidates.FirstOrDefault(row => row.Cell == hex)).OfType<MeleeCandidate>()];
    }

    /// <summary>Sets whether a seat is offered tactical battles.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's "Offer tactical battles" preference as a setting of the seat.</para>
    /// <para>When to use: When the seat's client changes it.</para>
    /// <para>Expected outcome: The state holds the new setting. It takes effect from the next turn's offers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="offer">Whether the seat is offered battles.</param>
    public void SetOffering(SeatId seat, bool offer) =>
        match.Adopt(match.State with { Seats = [.. match.State.Seats.Select(row => row.Id == seat ? row with { OffersBattles = offer } : row)] });

    /// <summary>Holds a turn that has battle offers.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the core which battles the turn offers, and keeps the turn paused when there are some.</para>
    /// <para>When to use: By <see cref="HostedMatch.Resolve"/>, right after the turn has run up to its melee.</para>
    /// <para>Expected outcome: True when the turn is held. False when nothing is offered, and the caller finishes the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gathered">The state the turn started from.</param>
    /// <param name="paused">The turn, run up to its melee.</param>
    public bool Hold(MatchState gathered, PausedTurn paused)
    {
        BattleOfferSet offers = BattleOffers.For(map, paused, gathered.Settings.Battles, random);
        if (!offers.Pauses)
        {
            return false;
        }

        _gathered = gathered;
        _paused = paused;
        _offers = offers;
        _answered.Clear();
        _involved.Clear();
        _chosen.Clear();
        GameLog.Info("Turn {0} waits for the answers to its battle offers", paused.TurnNumber);
        return true;
    }

    /// <summary>Answers a human's offer.</summary>
    /// <remarks>
    /// <para>Purpose: A chosen hex goes to the queue, and a null hex is Ignore, which leaves the hex to the strategic dice. When the last offer is answered the turn finishes and the first battle starts.</para>
    /// <para>When to use: When a human chooses, or drops out, while <see cref="OffersOpen"/>.</para>
    /// <para>Expected outcome: Null when accepted. Otherwise the refusal of the core, or a text when it is not this seat's turn to answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The human seat.</param>
    /// <param name="hex">The chosen hex, or null to ignore the offer.</param>
    public string? Answer(SeatId seat, HexCell? hex)
    {
        if (Next() is not { } offer || offer.Seat != seat)
        {
            return OffersOpen ? $"{seat} has no offer to answer now." : BattleOffers.NothingPending;
        }

        string? refusal = BattleOffers.Refusal(_paused, match.State.TurnNumber, _paused!.StateAtMelee.Phase, OfferedTo(seat), hex);
        if (refusal is not null)
        {
            return refusal;
        }

        _answered.Add(seat);
        if (hex is { } chosen)
        {
            Choose(chosen);
        }

        if (Next() is null)
        {
            FinishOffers();
        }

        return null;
    }

    /// <summary>Answers the offer of an all-AI turn.</summary>
    /// <remarks>
    /// <para>Purpose: The chosen hex of the offer is fought, or the offer is ignored and the hex is left to the strategic dice.</para>
    /// <para>When to use: When the observer or the host's own rule makes the choice, while <see cref="AwaitsAiOnlyChoice"/>.</para>
    /// <para>Expected outcome: Null when accepted. A refusal text when no such offer is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fight">True to fight the offered hex.</param>
    public string? AnswerAiOnly(bool fight)
    {
        if (!AwaitsAiOnlyChoice)
        {
            return BattleOffers.NothingPending;
        }

        if (fight && _offers.AiOnly?.Chosen is { } hex)
        {
            Choose(hex);
        }

        FinishOffers();
        return null;
    }

    /// <summary>Ends the active battle and starts the next one that was chosen.</summary>
    /// <remarks>
    /// <para>Purpose: Restores the state of the sides that fought, as the mode says, and goes on with the queue.</para>
    /// <para>When to use: When the battle ends.</para>
    /// <para>Expected outcome: The state has no battle, or the next chosen battle's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">How a battle that ends with both sides still in is settled.</param>
    public BattleEnd End(BattleEndMode mode)
    {
        if (match.State.Battle is { } finishing)
        {
            BattleLog.Ended(finishing);
        }

        BattleEnd ended = BattleSession.End(map, match.State, mode);
        _plans.Clear();
        _exiting.Clear();
        ObserverReady = false;
        match.Adopt(ended.State);
        StartNext();
        return ended;
    }

    /// <summary>The beat that resolved last, with its battle, playback, end reason and winner.</summary>
    /// <remarks>
    /// <para>Purpose: The broadcast sends its playback to every client that sees the battle with the next beat, or with the end when this beat ended the battle, together with the reason and the winner.</para>
    /// <para>When to use: After <see cref="ResolveBeat"/>.</para>
    /// <para>Expected outcome: Null until a beat has resolved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ResolvedBeat? LastBeat { get; private set; }

    /// <summary>The seats whose parties fight the active battle.</summary>
    /// <remarks>
    /// <para>Purpose: Each of them plans every beat. Neutral has no seat and never plans.</para>
    /// <para>When to use: While a battle is active.</para>
    /// <para>Expected outcome: The seats of the lead and the opposing party, or none when no battle is active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SeatId> Parties =>
        match.State.Battle is { } battle ? [.. new[] { battle.Parties.Lead, battle.Parties.Opposing }.Select(owner => owner.Seat).OfType<SeatId>()] : [];

    /// <summary>Tells whether every party has committed its orders for the beat.</summary>
    /// <remarks>
    /// <para>Purpose: The session resolves a beat when every party is ready: a human with its commit, a model-led seat when its consultation settled, a scripted seat at once. The caller commits for the AI seats, and Neutral never waits.</para>
    /// <para>When to use: After every commit.</para>
    /// <para>Expected outcome: True when a battle is active and each party seat has orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool BeatIsReady => match.State.Battle is not null && Parties.All(_plans.ContainsKey);

    /// <summary>Tells whether a party has committed its orders for the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session commit for a scripted seat once.</para>
    /// <para>When to use: While a battle is active.</para>
    /// <para>Expected outcome: True when the seat has orders for the beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The party's seat.</param>
    public bool HasPlan(SeatId seat) => _plans.ContainsKey(seat);

    /// <summary>Commits a party's orders for the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Records the orders of a party. A second commit replaces the first until the beat resolves.</para>
    /// <para>When to use: When a human is Ready for the beat, or an AI seat's plan is in.</para>
    /// <para>Expected outcome: Null when accepted. A refusal text when no battle is active or the seat is no party to it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The party's seat.</param>
    /// <param name="orders">The orders for the beat.</param>
    public string? CommitBeat(SeatId seat, BeatOrders orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        if (match.State.Battle is null)
        {
            return "No battle is active.";
        }

        if (!Parties.Contains(seat))
        {
            return $"{seat} is not a party to the battle.";
        }

        _plans[seat] = orders;
        return null;
    }

    /// <summary>Takes a party's commit back before the beat resolves.</summary>
    /// <remarks>
    /// <para>Purpose: A human may change its orders until every party is ready.</para>
    /// <para>When to use: When a human takes Ready back for the beat.</para>
    /// <para>Expected outcome: The seat has no orders for the beat. Nothing changes when it had none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The party's seat.</param>
    public void TakeBackBeat(SeatId seat) => _plans.Remove(seat);

    /// <summary>Has a party leave the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The battle ends at once when no beat is committed, and otherwise after the beat that is in progress resolves.</para>
    /// <para>When to use: When a human party, or the local observer of an all-AI battle, exits.</para>
    /// <para>Expected outcome: The end of the battle, or null when it waits for the beat. A refusal text is returned in <see cref="BeatStep.Refusal"/> when the seat is no party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The party's seat.</param>
    public BeatStep Exit(SeatId seat)
    {
        if (match.State.Battle is null || !Parties.Contains(seat))
        {
            return new BeatStep($"{seat} is not a party to a battle.", null, null);
        }

        if (!_plans.Keys.Any(IsHuman))
        {
            return new BeatStep(null, null, End(ModeOf(match.State.Battle)));
        }

        _plans[seat] = _plans.GetValueOrDefault(seat, BeatOrders.None) with { ExitBattle = true };
        _exiting.Add(seat);
        return new BeatStep(null, null, null);
    }

    /// <summary>Tells whether the local observer has said that an all-AI battle may play its next beat.</summary>
    public bool ObserverReady { get; private set; }

    /// <summary>Records the local observer's Ready for the beat of an all-AI battle.</summary>
    /// <remarks>
    /// <para>Purpose: An observed all-AI battle waits for its observer, beat by beat.</para>
    /// <para>When to use: When the local observer readies the beat or takes it back.</para>
    /// <para>Expected outcome: The beat plays when the AI parties have their plans.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ready">Whether the observer is ready.</param>
    public void SetObserverReady(bool ready) => ObserverReady = ready;

    /// <summary>Has the local observer leave an all-AI battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the battle at once with the two-party mapping.</para>
    /// <para>When to use: When the local observer exits.</para>
    /// <para>Expected outcome: The end, or null when no battle is active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleEnd? ExitAsObserver() => match.State.Battle is null ? null : End(BattleEndMode.TwoParty);

    /// <summary>Checks a party's orders for the beat without playing it.</summary>
    /// <remarks>
    /// <para>Purpose: A bad row refuses the whole commit, as the reference's commit does, so the human can fix it before the beat is due. The check plays the orders against a copy of the state with a throwaway random source, so the match's own draws do not change. A boarding refused after the beat's fire keeps what that fire did to the match, as the reference's refused commit does (a kept reference bug, by the user's decision), and the battle stays as it was.</para>
    /// <para>When to use: Before <see cref="CommitBeat"/> for a human party's orders.</para>
    /// <para>Expected outcome: Null when the orders hold and the state unchanged, or the refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The party's seat.</param>
    /// <param name="orders">The orders.</param>
    public string? CheckBeat(SeatId seat, BeatOrders orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        return BeatChecks.Commit(match, map, seat, orders);
    }

    /// <summary>Edits a cargo slot of a party's stack in the active battle.</summary>
    /// <remarks>
    /// <para>Purpose: Boarding and debarking change the battle at once, as in the reference.</para>
    /// <para>When to use: When a human party sends a slot edit.</para>
    /// <para>Expected outcome: Null when the edit was applied, or the reference's refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The party's seat.</param>
    /// <param name="edit">The edit.</param>
    public string? EditSlot(SeatId seat, SlotEdit edit)
    {
        if (match.State.Battle is not { } battle)
        {
            return "No battle is active.";
        }

        SlotEditResult result = SlotEdits.Apply(BattleContext.Of(map, match.State, battle), Owner.Of(seat), edit);
        if (result.Refusal is not null || result.State is not { } state || result.Battle is not { } edited)
        {
            return result.Refusal ?? "The edit changed nothing.";
        }

        match.Adopt(state with { Battle = edited });
        return null;
    }

    private bool IsHuman(SeatId seat) => match.State.Seats.Any(row => row.Id == seat && row.Kind == SeatKind.Human);

    /// <summary>Resolves the beat of the active battle.</summary>
    /// <remarks>
    /// <para>Purpose: Plays the committed orders of the parties, keeps the new state and ends the battle when it is over. A party with no orders gives none, so a vacant seat misses its beat.</para>
    /// <para>When to use: When <see cref="BeatIsReady"/> is true, or the session decides the beat is due.</para>
    /// <para>Expected outcome: The beat, with the battle ended when a party was wiped out, a human party exited, or the two-party rules ended it. A refused beat keeps the battle and what the beat's fire did to the match, as the reference does, and takes the lead party's orders back, so it can plan again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BeatStep ResolveBeat()
    {
        Battle battle = match.State.Battle ?? throw new InvalidOperationException("No battle is active.");
        BeatAttempt attempt = BattleBeat.Resolve(map, match.State, [.. _plans.Select(pair => (pair.Key, pair.Value))], random);
        if (attempt.Result is not { } result)
        {
            SeatId? refused = BeatChecks.RefusedParty(map, match.State, _plans);
            if (attempt.StateWhenRefused is { } left)
            {
                // The reference keeps what the beat's fire did to the match when it refuses the beat, and the battle stays as it was. A kept reference bug.
                match.Adopt(left with { Battle = battle });
            }

            if (refused is { } party)
            {
                _plans.Remove(party);
                _exiting.Remove(party);
            }

            return new BeatStep(attempt.Failure, null, null);
        }

        BeatPlayback playback = BeatPlayback.Build(BattleContext.Of(map, match.State, battle), attempt);
        LastBeat = ResolvedBeat.Of(battle, result.Battle, playback);
        match.Adopt(result.State with { Battle = result.Battle });
        bool ended = result.Battle.EndReason is not null || _exiting.Count > 0 || WipedOut(result.Battle);
        _plans.Clear();
        _exiting.Clear();
        ObserverReady = false;
        return new BeatStep(null, result, ended ? End(ModeOf(result.Battle)) : null, playback);
    }

    /// <summary>Tells whether a human party has been wiped out or has won.</summary>
    /// <remarks>
    /// <para>Purpose: A battle with a human ends when one side has no unit left, as the reference ends it.</para>
    /// <para>When to use: After each beat.</para>
    /// <para>Expected outcome: True for a battle with a human whose outcome is no longer ongoing. Two-party battles end by their own reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle after the beat.</param>
    private static bool WipedOut(Battle battle) =>
        battle.Parties.Shape == BattleShape.WithHuman && TacticalAnnihilation.ShouldEnd(battle.SubUnits.Select(unit => unit.Owner), battle.Parties.Lead);

    /// <summary>The way a battle ends, by who fights it.</summary>
    /// <remarks>
    /// <para>Purpose: Two parties that are both seats end by the two-party rule, and a human against the rest by the human rule.</para>
    /// <para>When to use: When the battle ends.</para>
    /// <para>Expected outcome: The mode to give <see cref="End"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    private static BattleEndMode ModeOf(Battle battle) => battle.Parties.Shape == BattleShape.TwoParty ? BattleEndMode.TwoParty : BattleEndMode.Human;

    /// <summary>Drops the queued battles and the active one.</summary>
    /// <remarks>
    /// <para>Purpose: A match that ends at the host's turn limit leaves no battle running.</para>
    /// <para>When to use: When the match is ended while battles are queued or active.</para>
    /// <para>Expected outcome: No battle is queued or active, and the sides are restored as a plain end does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Abandon()
    {
        _queue.Clear();
        if (match.State.Battle is not null)
        {
            End(BattleEndMode.Plain);
        }
    }

    /// <summary>Starts a battle on a hex now, during planning.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's planning entry. The core places the battle and refuses a hex that cannot be fought, and the sides that fight are marked as having fought this turn.</para>
    /// <para>When to use: When a human starts a battle from a contested hex, after the request checks passed.</para>
    /// <para>Expected outcome: Null when the battle runs. Otherwise the reference's refusal text, and the state is as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The contested hex.</param>
    public string? StartNow(HexCell hex)
    {
        GameLog.Debug("Starting a battle on {0} during planning", hex);
        BattleStartResult started = BattleSession.Start(map, match.State, hex, random);
        if (started.State is not { } state)
        {
            return started.Refusal ?? BattleSession.CouldNotStart;
        }

        _plans.Clear();
        _exiting.Clear();
        ObserverReady = false;
        match.Adopt(state);
        GameLog.Info("Battle {0} started", state.Battle?.Id);
        return null;
    }

    /// <summary>Starts the next queued battle, if none is active.</summary>
    /// <remarks>
    /// <para>Purpose: Battles are fought one after another, in the next turn's planning.</para>
    /// <para>When to use: After the turn finishes and after a battle ends.</para>
    /// <para>Expected outcome: A battle that the core refuses is skipped. The state holds the battle that started, or none when the queue is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void StartNext()
    {
        while (match.State.Battle is null && _queue.Count > 0 && !match.IsEnded)
        {
            HexCell hex = _queue.Dequeue();
            BattleStartResult started = BattleSession.Start(map, match.State, hex, random);
            if (started.State is { } state)
            {
                match.Adopt(state);
                GameLog.Info("Battle {0} started", state.Battle?.Id);
                return;
            }

            GameLog.Info("The battle on {0} was not started: {1}", hex, started.Refusal);
        }

        if (match.IsEnded)
        {
            _queue.Clear();
        }
    }

    /// <summary>The first human offer that still waits for an answer.</summary>
    /// <remarks>
    /// <para>Purpose: Humans answer in seat order, and a human who fights an already chosen battle is not asked.</para>
    /// <para>When to use: By the accessors and the answers.</para>
    /// <para>Expected outcome: The offer, or null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatOffer? Next() =>
        !OffersOpen ? null : _offers.Seats.FirstOrDefault(offer => !_answered.Contains(offer.Seat) && !_involved.Contains(offer.Seat) && !OfferedTo(offer.Seat).IsEmpty);

    /// <summary>Queues a chosen hex.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the battle, and the humans in it, who then get no other offer.</para>
    /// <para>When to use: When an answer chooses a hex.</para>
    /// <para>Expected outcome: The hex is last in the queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The chosen hex.</param>
    private void Choose(HexCell hex)
    {
        _chosen.Add(hex);
        _queue.Enqueue(hex);
        MeleeCandidate? candidate = _paused?.Candidates.FirstOrDefault(row => row.Cell == hex);
        foreach (MeleeParty party in candidate?.Parties ?? [])
        {
            if (party.Owner.Seat is { } seat && _paused!.StateAtMelee.IsHuman(party.Owner))
            {
                _involved.Add(seat);
            }
        }
    }

    /// <summary>Finishes the held turn with the chosen hexes and starts the first battle.</summary>
    /// <remarks>
    /// <para>Purpose: The strategic melee of every other hex is rolled as before, and the chosen hexes are left to the battles.</para>
    /// <para>When to use: When the last offer is answered.</para>
    /// <para>Expected outcome: The match is on its next turn, with the first battle active when one was chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FinishOffers()
    {
        PausedTurn paused = _paused ?? throw new InvalidOperationException("No turn is waiting for its offers.");
        MatchState gathered = _gathered ?? throw new InvalidOperationException("No turn is waiting for its offers.");
        _paused = null;
        _gathered = null;
        _offers = new BattleOfferSet([], null);
        match.Conclude(gathered, StrategicTurn.Finish(paused, _chosen.ToHashSet(), random));
        StartNext();
    }

    /// <summary>Gives the battles that wait, in the order they will be fought.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper copy the waiting battles into the match file.</para>
    /// <para>When to use: Just before the match is written.</para>
    /// <para>Expected outcome: The hexes behind the open battle, and none when nothing waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Chosen => [.. _queue];

    /// <summary>Puts the waiting battles of a loaded match back.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a loaded match fight the battles that were chosen before it was saved.</para>
    /// <para>When to use: Before the first consultation of the session.</para>
    /// <para>Expected outcome: The queue holds the hexes in order, and the first one starts when no battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">The hexes, in order.</param>
    public void Restore(ImmutableArray<HexCell> hexes)
    {
        _queue.Clear();
        foreach (HexCell hex in hexes.IsDefault ? [] : hexes)
        {
            _queue.Enqueue(hex);
        }

        StartNext();
    }

    /// <summary>Forgets what the parties of the open battle planned, after a seat changed hands.</summary>
    /// <remarks>
    /// <para>Purpose: A seat handed to an AI commander may change who the parties are, so the plans of the beat and the observer's Ready no longer stand.</para>
    /// <para>When to use: After the state took the handover.</para>
    /// <para>Expected outcome: The beat is planned again from the same beat number. No battle end is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reshaped()
    {
        _plans.Clear();
        ObserverReady = false;
    }

    /// <summary>Gives the beat orders that the parties committed, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: The recorder keeps what each party ordered, and <see cref="ResolveBeat"/> clears the plans.</para>
    /// <para>When to use: Just before <see cref="ResolveBeat"/>.</para>
    /// <para>Expected outcome: A copy of the plans, so a later change does not alter it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<(SeatId Seat, BeatOrders Orders)> Plans => [.. _plans.OrderBy(pair => pair.Key.Number).Select(pair => (pair.Key, pair.Value))];
}
