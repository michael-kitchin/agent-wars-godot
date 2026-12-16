using System.Collections.Immutable;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;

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
internal sealed class BattleRequests(HostedMatch match, SeatClaims claims, Observers observers)
{
    /// <summary>The offer that was last sent, so that each is sent once.</summary>
    private (int Turn, SeatId? Seat, int Hexes)? _announced;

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
    }

    /// <summary>Sends the offer that waits, and lets a dropped human ignore it.</summary>
    /// <remarks>
    /// <para>Purpose: The human who is asked, or the local observers for an offer between AI seats, learn what may be fought. A vacant seat's offer is ignored at once.</para>
    /// <para>When to use: After every event of the session.</para>
    /// <para>Expected outcome: Each offer is sent once. True when it answered an offer for a vacant seat, so the caller checks again.</para>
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
        if (asking is { } seat && claims.Holders.FirstOrDefault(pair => pair.Key == seat).Value is not { } holder)
        {
            battles.Answer(seat, null);
            return true;
        }

        ImmutableArray<MeleeCandidate> rows = battles.CandidatesFor(asking);
        var key = (match.State.TurnNumber, asking, rows.Length);
        if (rows.IsEmpty || _announced == key)
        {
            return false;
        }

        _announced = key;
        var update = new BattleOfferUpdate(match.State.TurnNumber, [.. rows.Select(row => Offered(row, asking))]);
        if (asking is { } chooser)
        {
            claims.Holders.FirstOrDefault(pair => pair.Key == chooser).Value?.Send(update);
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
    /// <para>Expected outcome: The hex with every side but the chooser's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="candidate">The contested hex.</param>
    /// <param name="chooser">The chooser's seat, or null for the offer between AI seats.</param>
    private OfferedHex Offered(MeleeCandidate candidate, SeatId? chooser) =>
        new(candidate.Cell, [.. candidate.Parties.Where(party => chooser is null || party.Owner.Seat != chooser).Select(party => new OfferedParty(NameOf(party.Owner), party.Summary))]);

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
