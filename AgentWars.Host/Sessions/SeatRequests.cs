using AgentWars.Core.Edits;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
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
        if (Closed(seat, edit.TurnNumber, commitments) is { } closed)
        {
            return closed;
        }

        if (EditLimits.Refusal(edit.Edit) is { } tooLong)
        {
            return new RequestRejected(RejectionReason.InvalidEdit, tooLong);
        }

        return ApplyOne(seat, edit.Edit) is { } refusal ? new RequestRejected(RejectionReason.InvalidEdit, refusal) : null;
    }

    /// <summary>Applies a batch of build edits.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the turn, Ready, the size, the kinds and the lengths once for the whole batch, then applies each edit as a single edit would, best-effort, as the reference writes each hex on its own.</para>
    /// <para>When to use: On a batch from a client that holds a seat and does not observe.</para>
    /// <para>Expected outcome: Null when every edit applied in full. A batch that fails a check changes nothing. Otherwise one rejection with the first refusal's text, and the edits that could apply stay applied. A naval row that only keeps the ships queued at a seaport without sea access is refused by the rules and not reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the connection.</param>
    /// <param name="batch">The request.</param>
    /// <param name="commitments">The orders committed this turn.</param>
    public RequestRejected? EditBatch(SeatId seat, EditBatchRequest batch, TurnCommitments commitments)
    {
        int count = batch.Edits.IsDefault ? 0 : batch.Edits.Length;
        GameLog.Debug("Answering a batch of {0} edits of {1}", count, seat);
        if (Closed(seat, batch.TurnNumber, commitments) is { } closed)
        {
            return closed;
        }

        if (batch.Edits.IsDefaultOrEmpty || batch.Edits.Length > EditBatchRequest.MaxEdits)
        {
            return new RequestRejected(RejectionReason.InvalidEdit, $"A batch holds 1 to {EditBatchRequest.MaxEdits} edits.");
        }

        if (!batch.Edits.All(EditBatchRequest.Holds))
        {
            return new RequestRejected(RejectionReason.InvalidEdit, "A batch holds only build queue and Keep building edits.");
        }

        if (batch.Edits.Select(EditLimits.Refusal).FirstOrDefault(text => text is not null) is { } tooLong)
        {
            return new RequestRejected(RejectionReason.InvalidEdit, tooLong);
        }

        string[] refusals = [.. batch.Edits.Select(edit => ApplyOfBatch(seat, edit)).OfType<string>()];
        if (refusals.Length == 0)
        {
            return null;
        }

        GameLog.Debug("{0} of {1} edits of the batch of {2} were refused", refusals.Length, count, seat);
        return new RequestRejected(RejectionReason.InvalidEdit, refusals[0]);
    }

    // Applies one edit of a batch and gives the refusal to report. At a seaport without sea access, the multi-hex popup
    // sends the naval rows so that the queued ships stay, and the rules keep them by refusing those rows. The popup
    // already implies that not every hex builds every type, so that refusal is not reported.
    private string? ApplyOfBatch(SeatId seat, SeatEdit edit)
    {
        bool keepsShips = OnlyKeepsShips(edit);
        string? refusal = ApplyOne(seat, edit);
        return keepsShips && string.Equals(refusal, BuildQueueMessages.NoSeaAccess, StringComparison.Ordinal) ? null : refusal;
    }

    // Whether every entry that the hex cannot build is a naval row at a seaport without sea access that has ships queued.
    private bool OnlyKeepsShips(SeatEdit edit)
    {
        if (edit is not SetQueueEdit { Entries.IsDefault: false } queue
            || !BuildRules.NavalBlockedBySeaAccess(match.Map, match.State, queue.Cell)
            || match.State.Production.GetValueOrDefault(queue.Cell) is not { } production
            || !production.Queue.Any(entry => entry.Item == QueueItem.Naval))
        {
            return false;
        }

        var available = BuildRules.AvailableItems(match.Map, match.State, queue.Cell);
        return queue.Entries.All(entry => entry.Item == QueueItem.Naval || available.Contains(entry.Item));
    }

    // The checks that an edit and a batch of edits share: the turn must be the current one and the seat must not be Ready.
    private RequestRejected? Closed(SeatId seat, int turnNumber, TurnCommitments commitments)
    {
        if (turnNumber != match.State.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, "That is not the current turn.");
        }

        return commitments.HasCommitted(seat) ? new RequestRejected(RejectionReason.SeatReady, "Withdraw your Ready before you edit.") : null;
    }

    // Applies one edit that passed the checks, tells the keeper, and gives the refusal of the edit rules or null.
    private string? ApplyOne(SeatId seat, SeatEdit edit)
    {
        string? refusal = match.ApplyEdit(seat, edit);

        // A queue edit keeps the entries that fit and refuses the rest, so the planning copy takes the same partial result.
        keeper.Changed("edit", state => SeatEdits.Apply(match.Map, state, seat, edit) is { } result && (result.Refusal is null || refusal is not null) ? result.State : null);
        return refusal;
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
