using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Checks the requests about battle offers, and tells the chooser what is offered.</summary>
/// <remarks>
/// <para>Purpose: Applies a <see cref="BattleChoiceRequest"/> and an <see cref="OfferBattlesRequest"/> through the match's battle runner, and sends each offer once to the human who is asked, or to the local observers for an offer between AI seats. A human who dropped counts as ignoring the offer.</para>
/// <para>When to use: One for each session. <see cref="SessionRequests"/> calls its checks and the turn cycle calls <see cref="Announce"/> after each event.</para>
/// <para>Expected outcome: A request that does not fit is refused with the reference's text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match.</param>
/// <param name="claims">The seat claims.</param>
/// <param name="observers">The observers.</param>
/// <param name="keeper">The keeper that is told of a change of a seat's offer setting.</param>
internal sealed class BattleRequests(HostedMatch match, SeatClaims claims, Observers observers, SessionKeeper keeper)
{
    /// <summary>The offer that was last sent and the client that got it, so that each is sent once to each connection of the seat.</summary>
    private (int Turn, SeatId? Seat, int Hexes, ClientConnection? Client)? _announced;

    /// <summary>Answers an offer for a seated human.</summary>
    /// <remarks>
    /// <para>Purpose: Only the seat that is asked may answer, with a hex of its offer or Ignore, for the turn that is held.</para>
    /// <para>When to use: When a seated client sends a choice.</para>
    /// <para>Expected outcome: Null when accepted, else the rejection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the client.</param>
    /// <param name="choice">The request.</param>
    public RequestRejected? Choose(SeatId seat, BattleChoiceRequest choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        if (!match.Battles.OffersOpen)
        {
            return new RequestRejected(RejectionReason.NoBattleOffer, BattleOffers.NothingPending);
        }

        if (choice.TurnNumber != match.State.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, BattleOffers.TurnChanged);
        }

        return match.Battles.Answer(seat, choice.Fight) is { } refusal ? new RequestRejected(RejectionReason.NoBattleOffer, refusal) : null;
    }

    /// <summary>Answers the offer between AI seats for a local observer.</summary>
    /// <remarks>
    /// <para>Purpose: Only a local observer answers it. Fight must name the offered hex.</para>
    /// <para>When to use: When an observer sends a choice.</para>
    /// <para>Expected outcome: Null when accepted, else the rejection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isLocalObserver">Whether the client is a local observer.</param>
    /// <param name="choice">The request.</param>
    public RequestRejected? ChooseAsObserver(bool isLocalObserver, BattleChoiceRequest choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        if (!isLocalObserver || !match.Battles.AwaitsAiOnlyChoice)
        {
            return new RequestRejected(RejectionReason.NoBattleOffer, BattleOffers.NothingPending);
        }

        if (choice.TurnNumber != match.State.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, BattleOffers.TurnChanged);
        }

        if (choice.Fight is { } hex && match.Battles.CandidatesFor(null).All(candidate => candidate.Cell != hex))
        {
            return new RequestRejected(RejectionReason.NoBattleOffer, BattleOffers.NotACandidate);
        }

        match.Battles.AnswerAiOnly(choice.Fight is not null);
        return null;
    }

    /// <summary>Commits a party's orders for the beat in progress.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the beat and the orders, as the reference's commit does, and refuses the whole request for a bad row.</para>
    /// <para>When to use: When a party sends <see cref="BeatReadyRequest"/>.</para>
    /// <para>Expected outcome: Null when committed, or the rejection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? BeatReady(SeatId seat, BeatReadyRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (PartyRefusal(seat, request.Beat) is { } refusal)
        {
            return refusal;
        }

        if (match.Battles.CheckBeat(seat, request.Orders) is { } problem)
        {
            return new RequestRejected(RejectionReason.InvalidOrders, problem);
        }

        return match.Battles.CommitBeat(seat, request.Orders) is { } failed ? new RequestRejected(RejectionReason.NotInBattle, failed) : null;
    }

    /// <summary>Starts a battle on a contested hex during planning.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the battle options and the one battle a human fights in a turn, then asks the core to place the battle. A Ready seat, a battle that runs or waits, and a placement that fails refuse it too.</para>
    /// <para>When to use: When a seated human sends <see cref="StartBattleRequest"/>.</para>
    /// <para>Expected outcome: Null when the battle runs, or the rejection. A rejection leaves the state as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the client.</param>
    /// <param name="request">The request.</param>
    /// <param name="ready">Whether the seat is Ready.</param>
    public RequestRejected? Start(SeatId seat, StartBattleRequest request, bool ready)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (PlanningEntry.Refusal(match.Map, match.State, seat, request.Cell) is { } entry)
        {
            return new RequestRejected(RejectionReason.NoBattleOffer, entry);
        }

        if (ready)
        {
            return new RequestRejected(RejectionReason.SeatReady, "Withdraw your Ready before you start a battle.");
        }

        if (match.State.Battle is not null || match.Battles.Busy)
        {
            return new RequestRejected(RejectionReason.BattleInProgress, BattleSession.AlreadyRunning);
        }

        return match.Battles.StartNow(request.Cell) is { } refusal ? new RequestRejected(RejectionReason.NoBattleOffer, refusal) : null;
    }

    /// <summary>Takes a party's commit for the beat back.</summary>
    /// <param name="seat">The seat.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? BeatUnready(SeatId seat, BeatUnreadyRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (PartyRefusal(seat, request.Beat) is { } refusal)
        {
            return refusal;
        }

        match.Battles.TakeBackBeat(seat);
        return null;
    }

    /// <summary>Has a party leave the battle.</summary>
    /// <param name="seat">The seat.</param>
    public RequestRejected? Exit(SeatId seat)
    {
        Battle? left = match.State.Battle;
        BeatStep step = match.Battles.Exit(seat);
        if (step.Refusal is { } refusal)
        {
            return new RequestRejected(RejectionReason.NotInBattle, refusal);
        }

        if (left is not null && step.Ended)
        {
            NoteLeft(BattleEndings.ModeOf(left));
        }

        return null;
    }

    /// <summary>Ends the battle in the state that the file holds while the AI sides plan.</summary>
    /// <remarks>
    /// <para>Purpose: A player can leave the battle that opened the turn while the AI sides still plan. The file then holds the state from before their plans, so the battle ends there too, and the battle that waited behind it starts there as it did in the match.</para>
    /// <para>When to use: After a battle ended at once because a player or the observer left it.</para>
    /// <para>Expected outcome: The stored state follows the match. The placement of a battle is seeded by its ID, so the next battle is the same one, and its draws are not recorded again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">How the battle ended in the match.</param>
    private void NoteLeft(BattleEndMode mode) => keeper.Changed("battle exit", state =>
    {
        MatchState ended = BattleSession.End(match.Map, state, mode).State;
        return match.State.Battle is { } next ? BattleSession.Start(match.Map, ended, next.Hex, new SeededRandomSources(), id: next.Id).State : ended;
    });

    /// <summary>Edits a cargo slot for a party.</summary>
    /// <param name="seat">The seat.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? CargoSlot(SeatId seat, BattleCargoSlotRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (PartyRefusal(seat, null) is { } refusal)
        {
            return refusal;
        }

        var edit = new SlotEdit(request.Cell, request.Carrier, request.Slot, request.Unit);
        if (match.Battles.EditSlot(seat, edit) is { } problem)
        {
            return new RequestRejected(RejectionReason.InvalidEdit, problem);
        }

        // While the file holds the state from before the AI sides' plans, the edit goes into that state too.
        keeper.Changed("cargo slot", state => state.Battle is { } battle && SlotEdits.Apply(BattleContext.Of(match.Map, state, battle), Owner.Of(seat), edit) is { Refusal: null, State: { } edited, Battle: { } edit2 } ? edited with { Battle = edit2 } : null);
        return null;
    }

    /// <summary>Answers a request that the local observer sends during a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The local observer of an all-AI battle readies each beat, takes the Ready back and exits. Any other observer, and any other battle, refuses.</para>
    /// <para>When to use: For a beat request, a slot edit or an exit from an observer's client.</para>
    /// <para>Expected outcome: Null when applied, or the rejection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isLocalObserver">Whether the client is the local observer.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? AsObserver(bool isLocalObserver, ClientMessage request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (match.State.Battle is not { } battle || battle.Parties.Shape != BattleShape.TwoParty || battle.Parties.Lead.Seat is null || !AiOrNeutral(battle))
        {
            return new RequestRejected(RejectionReason.NotInBattle, "No battle between AI sides is in progress.");
        }

        if (!isLocalObserver || request is BattleCargoSlotRequest)
        {
            return new RequestRejected(RejectionReason.ObserveRefused, "An observer gives no battle orders.");
        }

        switch (request)
        {
            case BeatReadyRequest ready when ready.Beat == battle.Beat:
                match.Battles.SetObserverReady(true);
                return null;
            case BeatUnreadyRequest unready when unready.Beat == battle.Beat:
                match.Battles.SetObserverReady(false);
                return null;
            case ExitBattleRequest:
                match.Battles.ExitAsObserver();
                NoteLeft(BattleEndMode.TwoParty);
                return null;
            default:
                return new RequestRejected(RejectionReason.StaleTurn, "The beat has changed.");
        }
    }

    /// <summary>Says whether no human is a party to a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle against Neutral goes on without a human after its seat was handed to the AI.</para>
    /// <para>When to use: When an observer asks for a beat.</para>
    /// <para>Expected outcome: True for two AI sides, and for an AI side against Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool AiOrNeutral(Battle battle) =>
        AllAi(battle) || (battle.Parties.Opposing.Seat is null && AllAi(battle with { Parties = battle.Parties with { Opposing = battle.Parties.Lead } }));

    /// <summary>Says whether both parties of a battle are AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: Only such a battle takes its beats from an observer.</para>
    /// <para>When to use: By <see cref="AiOrNeutral"/>.</para>
    /// <para>Expected outcome: False when a party is Neutral or a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool AllAi(Battle battle) =>
        new[] { battle.Parties.Lead, battle.Parties.Opposing }.All(owner => owner.Seat is { } seat && match.State.Seats.Any(row => row.Id == seat && row.Kind == SeatKind.Ai && !row.IsStandIn));

    /// <summary>Checks that a seat is a party to the open battle and that its request names the open beat.</summary>
    /// <remarks>
    /// <para>Purpose: The shared first check of the parties' requests.</para>
    /// <para>When to use: Before a beat request or an exit is applied.</para>
    /// <para>Expected outcome: The refusal, or null when the request may go on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private RequestRejected? PartyRefusal(SeatId seat, int? beat)
    {
        if (match.State.Battle is not { } battle || !match.Battles.Parties.Contains(seat))
        {
            return new RequestRejected(RejectionReason.NotInBattle, "You are not a party to a battle.");
        }

        return beat is { } wanted && wanted != battle.Beat ? new RequestRejected(RejectionReason.StaleTurn, "The beat has changed.") : null;
    }

    /// <summary>Changes whether a seat is offered battles.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the seat's own preference.</para>
    /// <para>When to use: When a seated client sends it.</para>
    /// <para>Expected outcome: The seat's setting is changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the client.</param>
    /// <param name="request">The request.</param>
    public void Offering(SeatId seat, OfferBattlesRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        match.Battles.SetOffering(seat, request.Offer);
        keeper.Changed("offering", state => state with { Seats = [.. state.Seats.Select(row => row.Id == seat ? row with { OffersBattles = request.Offer } : row)] });
    }

    /// <summary>Sends the offer that waits, and lets a dropped human ignore it.</summary>
    /// <remarks>
    /// <para>Purpose: The human who is asked, or the local observers for an offer between AI seats, learn what may be fought. A vacant seat's offer is ignored at once.</para>
    /// <para>When to use: After every event of the session.</para>
    /// <para>Expected outcome: Each offer is sent once, and again to a player who comes back on another connection while it is open. True when it answered an offer for a vacant seat, so the caller checks again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Announce()
    {
        BattleRunner battles = match.Battles;
        if (!battles.OffersOpen)
        {
            _announced = null;
            return false;
        }

        SeatId? asking = battles.Asking;
        ClientConnection? holder = asking is { } asked ? claims.Holders.FirstOrDefault(pair => pair.Key == asked).Value : null;
        if (asking is { } seat && holder is null)
        {
            battles.Answer(seat, null);
            return true;
        }

        ImmutableArray<MeleeCandidate> rows = battles.CandidatesFor(asking);
        var key = (match.State.TurnNumber, asking, rows.Length, holder);
        if (rows.IsEmpty || _announced == key)
        {
            return false;
        }

        _announced = key;
        ImmutableArray<OfferedHex> worldMapOnly = asking is { } own ? [.. battles.RowsFor(own).Where(row => !row.Eligible).Select(row => Offered(row.Candidate, asking))] : [];
        var update = new BattleOfferUpdate(match.State.TurnNumber, [.. rows.Select(row => Offered(row, asking))]) { WorldMapOnly = worldMapOnly };
        if (holder is not null)
        {
            holder.Send(update);
        }
        else
        {
            foreach ((ClientConnection client, _) in observers.Watching.Where(entry => entry.Client.IsLocal))
            {
                client.Send(update);
            }
        }

        return false;
    }

    /// <summary>Describes one offered hex.</summary>
    /// <remarks>
    /// <para>Purpose: Names the other sides on the hex and their units.</para>
    /// <para>When to use: When an offer is sent.</para>
    /// <para>Expected outcome: The hex with every side but the chooser's, and the chooser's own units there when it has some.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="candidate">The contested hex.</param>
    /// <param name="chooser">The chooser's seat, or null for the offer between AI seats.</param>
    private OfferedHex Offered(MeleeCandidate candidate, SeatId? chooser) =>
        new(candidate.Cell, [.. candidate.Parties.Where(party => chooser is null || party.Owner.Seat != chooser).Select(party => new OfferedParty(NameOf(party.Owner), party.Summary))])
        {
            Yours = chooser is null ? null : candidate.Parties.FirstOrDefault(party => party.Owner.Seat == chooser)?.Summary,
        };

    /// <summary>Names a side.</summary>
    /// <remarks>
    /// <para>Purpose: A seat is shown by its home's name, and Neutral as Neutral.</para>
    /// <para>When to use: When an offered hex is described.</para>
    /// <para>Expected outcome: The name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    private string NameOf(Owner owner) =>
        owner.Seat is { } seat ? match.State.Seats.First(row => row.Id == seat).Home.DisplayName : "Neutral";
}
