using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Recording;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions;

/// <summary>Answers the host seat's request to hand a seat to an AI commander.</summary>
/// <remarks>
/// <para>Purpose: Keeps the checks of a handover and the changes that follow it in one place.</para>
/// <para>When to use: By the request handler, for every <see cref="HandSeatToAiRequest"/>.</para>
/// <para>Expected outcome: Either a refusal with the sentence of the first check that fails, or the state, the seat list, the planning copy and the file all follow the handover and <paramref name="started"/> is called.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The hosted match.</param>
/// <param name="claims">Which seats were claimed.</param>
/// <param name="seating">The seats of the session.</param>
/// <param name="keeper">Writes the file and keeps the planning copy.</param>
/// <param name="isLoaded">Whether the match was loaded from a file.</param>
internal sealed class SeatHandovers(HostedMatch match, SeatClaims claims, SessionSeats seating, SessionKeeper keeper, bool isLoaded)
{
    /// <summary>Checks the request and, when it fits, hands the seat over.</summary>
    /// <remarks>
    /// <para>Purpose: One answer for every client request that asks for a handover.</para>
    /// <para>When to use: Once per request.</para>
    /// <para>Expected outcome: Null when the seat was handed over, otherwise the refusal. <paramref name="started"/> gets the seat after a success.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mayControl">Whether the client that asks has the control of the host.</param>
    /// <param name="request">The request.</param>
    /// <param name="started">Called with the seat once the match follows the handover.</param>
    public RequestRejected? Handle(bool mayControl, HandSeatToAiRequest request, Action<SeatId> started)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(started);
        if (!mayControl)
        {
            return Refuse(RejectionReason.NotHostSeat, "Only the host seat can hand a seat to an AI commander.");
        }

        if (Refusal(request.Seat) is { } sentence)
        {
            return Refuse(RejectionReason.SeatCannotBeHandedOver, sentence);
        }

        GameLog.Info("{0} is handed to an AI commander", request.Seat);
        match.Adopt(SeatHandover.ToAi(match.State, request.Seat));
        keeper.Changed("handover", state => SeatHandover.ToAi(state, request.Seat));
        seating.HandOver(request.Seat);
        keeper.Recorder.Add(StepKey.Of(match.State), RecordTypes.SeatHandedOver, null, new SeatHandedOverFacts(request.Seat.Number, match.State.Battle?.Id, match.State.Battle?.Parties));
        keeper.Recorder.WantFrame();
        if (match.Battles.Parties.Contains(request.Seat))
        {
            // Other battles keep their plans: nothing would tell a party that its Ready was taken back.
            match.Battles.Reshaped(request.Seat);
        }

        started(request.Seat);
        keeper.Keep();
        return null;
    }

    /// <summary>Says why a seat cannot be handed to an AI commander now.</summary>
    /// <remarks>
    /// <para>Purpose: Holds every check of <see cref="Handle"/> after the one about who asks, so the request and the players feed apply one rule.</para>
    /// <para>When to use: Before telling a player that a seat can be handed over, and by <see cref="Handle"/> itself.</para>
    /// <para>Expected outcome: Null when the seat is an active human seat of a loaded match that is not over and still waits for a seat nobody has claimed since the load. Otherwise the sentence of the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <returns>The sentence, or null when the seat can be handed over.</returns>
    public string? Refusal(SeatId seat)
    {
        if (!isLoaded)
        {
            return "Only a match that was loaded can hand a seat to an AI commander.";
        }

        if (match.IsEnded)
        {
            return "The match is over.";
        }

        if (claims.EveryHumanSeatWasClaimed)
        {
            return "Every human seat has been claimed, so none can be handed over.";
        }

        if (seating.Current.Find(seat) is not { Kind: SeatKind.Human } || !match.IsActive(seat))
        {
            return "Only an active human seat can be handed to an AI commander.";
        }

        return claims.WasClaimed(seat) ? "That seat has been claimed since the match was loaded." : null;
    }

    /// <summary>Makes a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the checks short.</para>
    /// <para>When to use: By each check.</para>
    /// <para>Expected outcome: The refusal with its reason and sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static RequestRejected Refuse(RejectionReason reason, string text) => new(reason, text);
}
