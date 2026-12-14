using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>Who may write to whom.</summary>
/// <remarks>
/// <para>Purpose: Holds the one rule for who may send a message and to whom, which the host's requests and each player's view both read, so a player is never offered a recipient that a request would refuse.</para>
/// <para>When to use: Before a draft is written or sent, and when a view lists the recipients of a seat.</para>
/// <para>Expected outcome: An active human may write to every other active side, to knocked-out humans while the option for them is on, and to Public when another human can read it. A knocked-out human may write, only while the option is on and another human is still in the match, to Public and to other humans, never to an AI commander. Everyone else may write to no one. Nobody writes once the match has ended.</para>
/// <para>Exceptions: An argument null exception when the state is missing.</para>
/// </remarks>
public static class MessageAudience
{
    /// <summary>Tells whether a seat may write messages at all.</summary>
    /// <remarks>
    /// <para>Purpose: Only a human seat that is in the match is a player.</para>
    /// <para>When to use: Before a draft is written, cancelled or sent.</para>
    /// <para>Expected outcome: True for a human seat that is not knocked out. True for a knocked-out human when the option for them is on and another human seat, even a vacant one, is still in the match. False after the end of the match.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    public static bool MayWrite(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Phase == MatchPhase.Ended)
        {
            return false;
        }

        MatchSeat? own = state.Seats.FirstOrDefault(candidate => candidate.Id == seat);
        return own is { Kind: SeatKind.Human }
            && (own.IsActive || (state.Settings.Diplomacy.KnockedOutMayMessage && state.Seats.Any(candidate => candidate.Id != seat && candidate.Kind == SeatKind.Human && candidate.IsActive)));
    }

    /// <summary>Tells whether one seat's message may reach another seat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the table of who may write to whom, for a sender that may write.</para>
    /// <para>When to use: By <see cref="MayWriteTo"/> and <see cref="Recipients"/>.</para>
    /// <para>Expected outcome: False for the sender itself. An active sender reaches every active seat and a knocked-out human while the option is on. A knocked-out sender reaches humans only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="sender">The seat that writes.</param>
    /// <param name="target">The seat that would read.</param>
    private static bool Reaches(MatchState state, MatchSeat sender, MatchSeat target)
    {
        if (target.Id == sender.Id)
        {
            return false;
        }

        return target.IsActive
            ? sender.IsActive || target.Kind == SeatKind.Human
            : target.Kind == SeatKind.Human && state.Settings.Diplomacy.KnockedOutMayMessage;
    }

    /// <summary>Tells whether a seat may write to a recipient.</summary>
    /// <remarks>
    /// <para>Purpose: A message goes to another side that may read it, or to Public when another human can read it.</para>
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

        MatchSeat own = state.Seats.First(candidate => candidate.Id == sender);
        return to is not { } recipient
            ? state.Seats.Any(candidate => candidate.Kind == SeatKind.Human && Reaches(state, own, candidate))
            : state.Seats.Any(candidate => candidate.Id == recipient && Reaches(state, own, candidate));
    }

    /// <summary>Lists the sides a seat may write to.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a view the recipients that a request would accept.</para>
    /// <para>When to use: When a player's view is built.</para>
    /// <para>Expected outcome: Every seat that <see cref="MayWriteTo"/> accepts, in seat order. Empty when the seat may not write. Public is not a seat, so ask <see cref="MayWriteTo"/> with no recipient.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="sender">The seat that writes.</param>
    public static ImmutableArray<SeatId> Recipients(MatchState state, SeatId sender)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Listing the recipients of {0}", sender);
        if (!MayWrite(state, sender))
        {
            return [];
        }

        MatchSeat own = state.Seats.First(candidate => candidate.Id == sender);
        return [.. state.Seats.Where(candidate => Reaches(state, own, candidate)).Select(candidate => candidate.Id)];
    }
}
