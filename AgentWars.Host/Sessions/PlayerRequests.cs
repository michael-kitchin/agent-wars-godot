using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Opens the seats of players who are away, and removes players.</summary>
/// <remarks>
/// <para>Purpose: Lets the person in control of the host decide that a seat is no longer kept for its player. The seat then follows its standing orders until somebody claims it, nobody waits for it, and the player's token ends, so the old token fails at once.</para>
/// <para>When to use: On a release or a removal request, from the session's loop.</para>
/// <para>Expected outcome: Null when the request was applied, or the reason it was refused. A request names a seat and never a player's ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="claims">Which client holds which seat, and the register of players.</param>
/// <param name="observers">The observing clients.</param>
/// <param name="feed">What each client has been sent of the messages.</param>
/// <param name="control">Says who has control of the host.</param>
internal sealed class PlayerRequests(SeatClaims claims, Observers observers, MessageFeed feed, HostControl control, Pausing.MatchPause pause)
{
    /// <summary>The message requests, which delete the unsent messages of a seat that is opened.</summary>
    public required MessageRequests Messages { get; init; }

    /// <summary>Opens the seat of a player who is away.</summary>
    /// <remarks>
    /// <para>Purpose: A player who dropped and is not coming back no longer holds the seat.</para>
    /// <para>When to use: On a <see cref="ReleaseSeatRequest"/>.</para>
    /// <para>Expected outcome: The seat is vacant and its player's token has ended, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that asked.</param>
    /// <param name="held">The seat that client holds, or null.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? Release(ClientConnection client, SeatId? held, ReleaseSeatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (Check(client, held, request.Seat, "release a seat") is { } refusal)
        {
            return refusal;
        }

        string player = claims.Players!.HolderOf(request.Seat)!;
        // A player is away when no connection holds the seat, which the loop sees before the register is told that the connection closed.
        if (claims.Holders.Any(held => held.Key == request.Seat))
        {
            return new RequestRejected(RejectionReason.PlayerConnected, "That player is connected. Remove the player instead.");
        }

        GameLog.Info("{0} was released", request.Seat);
        Open(request.Seat, player);
        return null;
    }

    /// <summary>Removes the player who holds a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the seat away from a player who is connected or away, and closes a connected player's connection.</para>
    /// <para>When to use: On a <see cref="RemovePlayerRequest"/>.</para>
    /// <para>Expected outcome: The seat is vacant, the player's token has ended and their connection is closed, or a refusal. The host's own seat cannot be removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that asked.</param>
    /// <param name="held">The seat that client holds, or null.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? Remove(ClientConnection client, SeatId? held, RemovePlayerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Seat == control.HostSeat)
        {
            return new RequestRejected(RejectionReason.HostSeatKept, "The host's own seat cannot be removed.");
        }

        if (Check(client, held, request.Seat, "remove a player") is { } refusal)
        {
            return refusal;
        }

        GameLog.Info("The player of {0} was removed", request.Seat);
        Open(request.Seat, claims.Players!.HolderOf(request.Seat)!);
        return null;
    }

    /// <summary>Checks that the sender may act and that a player holds the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The two checks that a release and a removal share.</para>
    /// <para>When to use: First, by both requests.</para>
    /// <para>Expected outcome: Null when both hold, or the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that asked.</param>
    /// <param name="held">The seat that client holds, or null.</param>
    /// <param name="seat">The seat named.</param>
    /// <param name="what">What the sender may not do, for the text.</param>
    private RequestRejected? Check(ClientConnection client, SeatId? held, SeatId seat, string what)
    {
        if (!control.Controls(client, held, client.IsLocal && observers.Contains(client)))
        {
            return new RequestRejected(RejectionReason.NotHostSeat, $"Only the host can {what}.");
        }

        return claims.Players?.HolderOf(seat) is null ? new RequestRejected(RejectionReason.NoSuchPlayer, $"No player holds {seat}.") : null;
    }

    /// <summary>Opens a seat and ends its player's token.</summary>
    /// <remarks>
    /// <para>Purpose: The step that a release and a removal share. A connection that still holds the seat is cut off, and its drop later finds no seat to free.</para>
    /// <para>When to use: After the checks.</para>
    /// <para>Expected outcome: The seat has no holder and no unsent message, and the register keeps nothing for the player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="player">The ID of the player who held it.</param>
    private void Open(SeatId seat, string player)
    {
        ClientConnection? holder = claims.Vacate(seat);
        pause.Opened(seat);
        claims.Players!.EndToken(player);
        Messages.Discard(seat);
        if (holder is not null)
        {
            observers.Remove(holder);
            feed.Forget(holder);
            holder.Retire(new Goodbye(GoodbyeReason.Removed));
        }
    }
}
