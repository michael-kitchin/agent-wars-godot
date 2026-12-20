using AgentWars.Core.Edits;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions;

/// <summary>Answers what a seat does with its own turn: a player's edits, Ready and its withdrawal, and a commander's plan.</summary>
/// <remarks>
/// <para>Purpose: Keeps these checks out of the session's loop, beside <see cref="MessageRequests"/>, <see cref="OptionRequests"/> and <see cref="ObserverRequests"/>.</para>
/// <para>When to use: One for a session. Only the session's loop calls it, with the commitments of the current turn.</para>
/// <para>Expected outcome: Null for a request that was applied, and a rejection otherwise. A plan is never rejected, because its bad rows are dropped one by one. Only <see cref="HostedMatch"/> changes the state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match that checks and applies.</param>
/// <param name="keeper">The keeper that is told of each edit that the match accepted.</param>
internal sealed class SeatRequests(HostedMatch match, SessionKeeper keeper)
{
    /// <summary>Tells whether a seat that is in the match is Ready.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out can commit empty orders, so its Ready does not count where a Ready player must not change anything.</para>
    /// <para>When to use: Before a message request is answered.</para>
    /// <para>Expected outcome: True for an active seat with committed orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="commitments">The orders committed this turn.</param>
    public bool IsReady(SeatId seat, TurnCommitments commitments) => match.IsActive(seat) && commitments.HasCommitted(seat);

    /// <summary>Applies a ready request.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the turn and the orders, then commits them in place of any earlier ones. A bad order or two orders of a kind for one unit refuse the whole Ready, so the player can fix it.</para>
    /// <para>When to use: On a ready request from a client that holds a seat and does not observe.</para>
    /// <para>Expected outcome: Null when the orders are committed, or the rejection to send. A rejection leaves earlier moves in place. A seat that is out commits nothing and is never waited for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the connection.</param>
    /// <param name="ready">The request.</param>
    /// <param name="commitments">The orders committed this turn.</param>
    public RequestRejected? Commit(SeatId seat, ReadyRequest ready, TurnCommitments commitments)
    {
        GameLog.Debug("Answering a Ready of {0}", seat);
        if (ready.TurnNumber != match.State.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, "That is not the current turn.");
        }

        if (ready.Orders is null)
        {
            return new RequestRejected(RejectionReason.InvalidOrders, "The orders are missing.");
        }

        OrderSet orders = ready.Orders.Normalized();
        if (!match.IsActive(seat))
        {
            commitments.Commit(seat, OrderSet.Empty);
            return null;
        }

        if (match.FindOrderProblem(seat, orders) is { } problem)
        {
            return new RequestRejected(RejectionReason.InvalidOrders, problem);
        }

        commitments.Commit(seat, orders);
        return null;
    }

    /// <summary>Applies an edit request.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the turn and that the seat is not Ready, then applies the edit to the state. Only the edit rules decide whether it is legal.</para>
    /// <para>When to use: On an edit request from a client that holds a seat and does not observe.</para>
    /// <para>Expected outcome: Null when the edit was applied in full, or the rejection to send with the reason text. A rejection changes nothing, except that a queue edit keeps the entries that fit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the connection.</param>
    /// <param name="edit">The request.</param>
    /// <param name="commitments">The orders committed this turn.</param>
    public RequestRejected? Edit(SeatId seat, EditRequest edit, TurnCommitments commitments)
    {
        GameLog.Debug("Answering an edit of {0}", seat);
        if (edit.TurnNumber != match.State.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, "That is not the current turn.");
        }

        if (commitments.HasCommitted(seat))
        {
            return new RequestRejected(RejectionReason.SeatReady, "Withdraw your Ready before you edit.");
        }

        if (EditLimits.Refusal(edit.Edit) is { } tooLong)
        {
            return new RequestRejected(RejectionReason.InvalidEdit, tooLong);
        }

        string? refusal = match.ApplyEdit(seat, edit.Edit);

        // A queue edit keeps the entries that fit and refuses the rest, so the planning copy takes the same partial result.
        keeper.Changed("edit", state => SeatEdits.Apply(match.Map, state, seat, edit.Edit!) is { } result && (result.Refusal is null || refusal is not null) ? result.State : null);
        return refusal is null ? null : new RequestRejected(RejectionReason.InvalidEdit, refusal);
    }

    /// <summary>Applies an unready request.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the turn, then withdraws the seat's moves.</para>
    /// <para>When to use: On an unready request from a client that holds a seat and does not observe.</para>
    /// <para>Expected outcome: Null when the seat has no commitment any more, even if it had none before, or the rejection to send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the connection.</param>
    /// <param name="unready">The request.</param>
    /// <param name="commitments">The orders committed this turn.</param>
    public RequestRejected? Withdraw(SeatId seat, UnreadyRequest unready, TurnCommitments commitments)
    {
        GameLog.Debug("Answering a withdrawal of {0}", seat);
        if (unready.TurnNumber != match.State.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, "That is not the current turn.");
        }

        commitments.Withdraw(seat);
        return null;
    }

    /// <summary>Commits an AI seat's plan after checking it row by row.</summary>
    /// <remarks>
    /// <para>Purpose: Bad edits and bad moves are dropped one by one and logged, so a faulty commander cannot stop the match or spoil its good rows. A plan for an old turn, for a seat that is out or for a seat that has committed is ignored.</para>
    /// <para>When to use: When a consultation settles, including one that failed and is already empty.</para>
    /// <para>Expected outcome: The seat is Ready with its legal moves, and its legal edits are in the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The commander's answer.</param>
    /// <param name="commitments">The orders committed this turn.</param>
    public void CommitPlan(ConsultationSettled settled, TurnCommitments commitments)
    {
        ArgumentNullException.ThrowIfNull(settled);
        GameLog.Debug("Committing the plan of {0} for turn {1}", settled.Seat, settled.TurnNumber);
        if (settled.TurnNumber != match.State.TurnNumber || !match.IsActive(settled.Seat) || commitments.HasCommitted(settled.Seat) || !match.State.Seats.Any(row => row.Id == settled.Seat && row.Kind == SeatKind.Ai))
        {
            GameLog.Trace("Ignored a late plan of {0} for turn {1}", settled.Seat, settled.TurnNumber);
            return;
        }

        commitments.Commit(settled.Seat, settled.Model is { } model ? match.ApplyAiPlan(settled.Seat, model) : match.ApplyAiPlan(settled.Seat, settled.Plan.Edits, settled.Plan.Orders));
    }
}
