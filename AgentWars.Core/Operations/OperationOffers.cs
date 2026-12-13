using AgentWars.Core.Logging;

namespace AgentWars.Core.Operations;

/// <summary>Decides what to do with a standing operation offer.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>operationOffer.ts</c>. A candidate that is not clear is announced once and the commander is asked once. A clear candidate is offered for a turn, so the commander can answer, and the engine launches it the turn after.</para>
/// <para>When to use: After each turn, for each seat that a commander leads.</para>
/// <para>Expected outcome: The decision and the offer to store.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationOffers
{
    /// <summary>Decides the offer of this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>decideOperationOffer</c>.</para>
    /// <para>When to use: After each turn.</para>
    /// <para>Expected outcome: No candidate clears the offer. A candidate that is not clear keeps its announcement and asks for a consultation the first time. A clear one asks for a consultation and records the turn, launches on a later turn, and does nothing on the turn it was recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn now.</param>
    /// <param name="hasCandidate">Whether a candidate exists.</param>
    /// <param name="hasClear">Whether a clear candidate exists.</param>
    /// <param name="offer">The stored offer.</param>
    public static OperationOfferDecision Decide(int turnNumber, bool hasCandidate, bool hasClear, OperationOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        GameLog.Trace("Deciding the operation offer of turn {0}", turnNumber);
        if (!hasCandidate)
        {
            return new OperationOfferDecision(false, false, OperationOffer.Empty);
        }

        if (!hasClear)
        {
            return new OperationOfferDecision(false, offer.AnnouncedTurn is null, new OperationOffer(offer.AnnouncedTurn ?? turnNumber, null));
        }

        if (offer.ClearOfferTurn is null)
        {
            return new OperationOfferDecision(false, true, new OperationOffer(offer.AnnouncedTurn ?? turnNumber, turnNumber));
        }

        return offer.ClearOfferTurn < turnNumber
            ? new OperationOfferDecision(true, false, new OperationOffer(offer.AnnouncedTurn, null))
            : new OperationOfferDecision(false, false, offer);
    }
}
