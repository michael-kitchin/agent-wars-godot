using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Host.Sessions;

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
        BattleEnd ended = BattleSession.End(map, match.State, mode);
        match.Adopt(ended.State);
        StartNext();
        return ended;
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
}
