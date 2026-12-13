using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>The moves committed for the current turn, one list for each seat.</summary>
/// <remarks>
/// <para>Purpose: Remembers who is Ready and what moves they chose until the turn resolves. Only the session's loop touches it.</para>
/// <para>When to use: A new one is made for each turn.</para>
/// <para>Expected outcome: At most one list for each seat. A later commit replaces an earlier one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TurnCommitments
{
    /// <summary>The committed moves by seat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what each seat will do when the turn resolves.</para>
    /// <para>When to use: Read it through <see cref="Moves"/>.</para>
    /// <para>Expected outcome: At most one entry for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<SeatId, ImmutableArray<UnitMove>> _moves = [];

    /// <summary>The committed moves of every seat that is Ready.</summary>
    /// <remarks>
    /// <para>Purpose: Is what the turn resolves with. The turn takes seats in the match's own order, so the order of this dictionary never reaches a result.</para>
    /// <para>When to use: Read when the turn resolves.</para>
    /// <para>Expected outcome: One entry for each committed seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<SeatId, ImmutableArray<UnitMove>> Moves => _moves;

    /// <summary>Commits a seat's moves, replacing any earlier ones.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the seat Ready.</para>
    /// <para>When to use: When a Ready is accepted or an AI plan is applied.</para>
    /// <para>Expected outcome: The seat has committed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="moves">Its checked moves, possibly none.</param>
    public void Commit(SeatId seat, ImmutableArray<UnitMove> moves)
    {
        GameLog.Debug("Committing {0} moves for {1}", moves.Length, seat);
        _moves[seat] = moves;
    }

    /// <summary>Withdraws a seat's commitment.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a player plan again.</para>
    /// <para>When to use: On un-Ready.</para>
    /// <para>Expected outcome: The seat has not committed, even if it had not before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Withdraw(SeatId seat)
    {
        GameLog.Debug("Withdrawing the commitment of {0}", seat);
        _moves.Remove(seat);
    }

    /// <summary>Tells whether a seat has committed.</summary>
    /// <remarks>
    /// <para>Purpose: Decides when the turn can resolve and what a seat's status shows.</para>
    /// <para>When to use: For each seat, often.</para>
    /// <para>Expected outcome: True when the seat is Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool HasCommitted(SeatId seat)
    {
        GameLog.Trace("Checking whether {0} has committed", seat);
        return _moves.ContainsKey(seat);
    }
}
