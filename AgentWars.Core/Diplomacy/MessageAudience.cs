using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>Who may write to whom.</summary>
/// <remarks>
/// <para>Purpose: Holds the one rule for who may send a message and to whom, which the host's requests and each player's view both read, so a player is never offered a recipient that a request would refuse.</para>
/// <para>When to use: Before a draft is written or sent, and when a view lists the recipients of a seat.</para>
/// <para>Expected outcome: An active human may write to every other active side, and to Public when another human is in the match. Everyone else may write to no one.</para>
/// <para>Exceptions: An argument null exception when the state is missing.</para>
/// </remarks>
public static class MessageAudience
{
    /// <summary>Tells whether a seat may write messages at all.</summary>
    /// <remarks>
    /// <para>Purpose: Only a human seat that is in the match is a player.</para>
    /// <para>When to use: Before a draft is written, cancelled or sent.</para>
    /// <para>Expected outcome: True for a human seat that is not knocked out.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    public static bool MayWrite(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Human && candidate.IsActive);
    }

    /// <summary>Tells whether a seat may write to a recipient.</summary>
    /// <remarks>
    /// <para>Purpose: A message goes to another side that is in the match, or to Public when another human is in the match to read it.</para>
    /// <para>When to use: Before a draft is written, and again before it is sent, because a side can fall in between.</para>
    /// <para>Expected outcome: False when the sender may not write, when the recipient is the sender, unknown or out, and for Public with no other human in the match.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="sender">The seat that writes.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    public static bool MayWriteTo(MatchState state, SeatId sender, SeatId? to)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!MayWrite(state, sender))
        {
            return false;
        }

        return to is not { } recipient
            ? state.Seats.Any(candidate => candidate.Id != sender && candidate.Kind == SeatKind.Human && candidate.IsActive)
            : recipient != sender && state.Seats.Any(candidate => candidate.Id == recipient && candidate.IsActive);
    }

    /// <summary>Lists the sides a seat may write to.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a view the recipients that a request would accept.</para>
    /// <para>When to use: When a player's view is built.</para>
    /// <para>Expected outcome: Every other active seat in seat order. Empty when the seat may not write. Public is not a seat, so ask <see cref="MayWriteTo"/> with no recipient.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="sender">The seat that writes.</param>
    public static ImmutableArray<SeatId> Recipients(MatchState state, SeatId sender)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Listing the recipients of {0}", sender);
        return MayWrite(state, sender) ? [.. state.Seats.Where(candidate => candidate.Id != sender && candidate.IsActive).Select(candidate => candidate.Id)] : [];
    }
}
