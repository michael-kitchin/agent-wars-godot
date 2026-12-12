using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>The orders committed for the current turn, one envelope for each seat.</summary>
/// <remarks>
/// <para>Purpose: Remembers who is Ready and what they ordered until the turn resolves. Only the session's loop touches it.</para>
/// <para>When to use: A new one is made for each turn.</para>
/// <para>Expected outcome: At most one envelope for each seat. A later commit replaces an earlier one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TurnCommitments
{
    /// <summary>The committed envelopes by seat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what each seat will do when the turn resolves.</para>
    /// <para>When to use: Read it through <see cref="Envelopes"/> when order matters, because a dictionary's order is not guaranteed.</para>
    /// <para>Expected outcome: At most one entry for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<SeatId, OrderEnvelope> _envelopes = [];

    /// <summary>Every committed envelope in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: Resolves in seat order, because arrival order changes from run to run and the same seed must give the same result.</para>
    /// <para>When to use: Read when the turn resolves.</para>
    /// <para>Expected outcome: An immutable array sorted by seat number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<OrderEnvelope> Envelopes => [.. _envelopes.Values.OrderBy(envelope => envelope.Seat.Number)];

    /// <summary>Records or replaces a seat's commitment.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the seat Ready with its orders.</para>
    /// <para>When to use: After the orders pass the guards, or for a commander's answer.</para>
    /// <para>Expected outcome: The seat has exactly this envelope.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="envelope">The commitment.</param>
    public void Commit(OrderEnvelope envelope)
    {
        GameLog.Debug("Committing {0} orders for {1}", envelope.Orders.Length, envelope.Seat);
        _envelopes[envelope.Seat] = envelope;
    }

    /// <summary>Removes a seat's commitment.</summary>
    /// <remarks>
    /// <para>Purpose: Takes Ready back.</para>
    /// <para>When to use: On an unready request.</para>
    /// <para>Expected outcome: The seat has no commitment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat to withdraw.</param>
    public void Withdraw(SeatId seat)
    {
        GameLog.Debug("Withdrawing the commitment of {0}", seat);
        _envelopes.Remove(seat);
    }

    /// <summary>Tells whether a seat has committed.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the turn can resolve and what each seat's phase is.</para>
    /// <para>When to use: Before the loop reads each event, and when statuses are sent.</para>
    /// <para>Expected outcome: True when the seat has an envelope.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat to check.</param>
    public bool HasCommitted(SeatId seat)
    {
        GameLog.Trace("Checking whether {0} has committed", seat);
        return _envelopes.ContainsKey(seat);
    }
}
