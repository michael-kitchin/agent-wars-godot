using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Diplomacy;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions;

/// <summary>Answers the requests that write or cancel a message.</summary>
/// <remarks>
/// <para>Purpose: Keeps the checks of the message requests out of the session's loop. The sender is always the seat that the client holds.</para>
/// <para>When to use: One for a session. Only the session's loop calls it.</para>
/// <para>Expected outcome: Null for a request that was applied, and a rejection otherwise. Only <see cref="HostedMatch"/> changes the state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match that keeps the drafts.</param>
/// <param name="keeper">The keeper that is told of each draft that was staged or taken back.</param>
internal sealed class MessageRequests(HostedMatch match, SessionKeeper keeper)
{
    /// <summary>Tells whether a request writes or cancels a message.</summary>
    /// <remarks>
    /// <para>Purpose: Such a request is answered to its own client alone, as an edit is, because a draft is private.</para>
    /// <para>When to use: When the session decides whom to send a new view.</para>
    /// <para>Expected outcome: True for a stage or a cancel request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    public static bool IsMessageRequest(ClientMessage request) => request is StageMessageRequest or CancelMessageRequest;

    /// <summary>Writes a draft for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a stale turn and a seat that is Ready, then runs the message rules.</para>
    /// <para>When to use: On a stage request from a client that holds a seat.</para>
    /// <para>Expected outcome: Null when the draft was kept. A rejection with the rule's text otherwise.</para>
    /// <para>Exceptions: An argument null exception when the request is missing.</para>
    /// </remarks>
    /// <param name="seat">The seat that the client holds.</param>
    /// <param name="request">The request.</param>
    /// <param name="isReady">True when the seat is in the match and Ready.</param>
    public RequestRejected? Stage(SeatId seat, StageMessageRequest request, bool isReady)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (Check(request.TurnNumber, isReady) is { } rejection)
        {
            return rejection;
        }

        GameLog.Debug("{0} writes a message", seat);
        DraftResult staged = HumanDrafts.Stage(match.State, true, seat, request.To, request.Text);
        if (staged.Refusal is not { } refusal)
        {
            match.Adopt(staged.State);
            keeper.Changed("message", state => HumanDrafts.Stage(state, true, seat, request.To, request.Text) is { Refusal: null } again ? again.State : null);
            return null;
        }

        return new RequestRejected(RejectionReason.MessageRefused, refusal);
    }

    /// <summary>Takes back a draft for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a stale turn and a seat that is Ready, then deletes the draft if there is one.</para>
    /// <para>When to use: On a cancel request from a client that holds a seat.</para>
    /// <para>Expected outcome: Null, also when there was no draft.</para>
    /// <para>Exceptions: An argument null exception when the request is missing.</para>
    /// </remarks>
    /// <param name="seat">The seat that the client holds.</param>
    /// <param name="request">The request.</param>
    /// <param name="isReady">True when the seat is in the match and Ready.</param>
    public RequestRejected? Cancel(SeatId seat, CancelMessageRequest request, bool isReady)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (Check(request.TurnNumber, isReady) is { } rejection)
        {
            return rejection;
        }

        GameLog.Debug("{0} takes back a message", seat);
        match.Adopt(HumanDrafts.Cancel(match.State, seat, request.To));
        keeper.Changed("message", state => HumanDrafts.Cancel(state, seat, request.To));
        return null;
    }

    /// <summary>Deletes the unsent messages of a seat that is opened to anyone.</summary>
    /// <remarks>
    /// <para>Purpose: They were written by the player who is gone, and nobody else may read or send them.</para>
    /// <para>When to use: By <see cref="PlayerRequests"/>, when a seat is released or its player is removed.</para>
    /// <para>Expected outcome: The seat has no draft, in the live match and in what is written to its file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Discard(SeatId seat)
    {
        match.Adopt(HumanDrafts.Discard(match.State, seat));
        keeper.Changed("message", state => HumanDrafts.Discard(state, seat));
    }

    /// <summary>Checks what both requests share.</summary>
    /// <remarks>
    /// <para>Purpose: A request names the turn it was written for, and a Ready player takes Ready back before they change anything.</para>
    /// <para>When to use: By <see cref="Stage"/> and <see cref="Cancel"/>.</para>
    /// <para>Expected outcome: A rejection, or null when the request may go on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn the request names.</param>
    /// <param name="isReady">True when the seat is in the match and Ready.</param>
    private RequestRejected? Check(int turnNumber, bool isReady)
    {
        if (turnNumber != match.State.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, "That is not the current turn.");
        }

        return isReady ? new RequestRejected(RejectionReason.SeatReady, "Withdraw your Ready before you write.") : null;
    }
}
