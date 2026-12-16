using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;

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
    public required SeatList Seats { get; init; }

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
    public required IMatchStore Store { get; init; }

    /// <summary>The last turn of the match.</summary>
    public required int TurnLimit { get; init; }

    /// <summary>Whether an all-AI match with no observer waits for one.</summary>
    public required bool WaitsForObserver { get; init; }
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

    /// <summary>Tells whether the current turn can resolve.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for every human seat to have joined once, then for each seat to commit, be a vacant human seat or be knocked out.</para>
    /// <para>When to use: Before the loop reads each event.</para>
    /// <para>Expected outcome: True when the turn may resolve.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanResolve() =>
        parts.Claims.EveryHumanSeatWasClaimed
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
    /// <para>Purpose: Resolves the turn with all committed moves, ends the match at the turn limit, then consults AI seats and sends new views.</para>
    /// <para>When to use: When <see cref="CanResolve"/> is true.</para>
    /// <para>Expected outcome: The state moves to the next turn. After the last turn no consultation starts and no view is sent, because the match-end message replaces it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stop">Ends the new consultations when the match ends.</param>
    public void ResolveTurn(CancellationToken stop)
    {
        parts.Match.Resolve(Commitments.Orders);
        Commitments = new TurnCommitments();
        parts.Observers.DropOutSeats(parts.Match.IsActive);
        parts.Broadcast.SendPlaybacks();
        if (!parts.Match.IsEnded && parts.Match.State.TurnNumber > parts.TurnLimit)
        {
            parts.Match.EndByHost();
        }

        parts.Store.Store(parts.Match.State);
        DiplomacyLog.Counts(parts.Match.State);
        GameLog.Debug("Resolved to turn {0}", parts.Match.State.TurnNumber);
        if (parts.Match.IsEnded)
        {
            return;
        }

        parts.Consultations.Start(parts.Seats, stop);
        SendViews();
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
        parts.Broadcast.SendViews(parts.Claims.Statuses(Commitments));
        parts.Feed.Flush();
    }
}
