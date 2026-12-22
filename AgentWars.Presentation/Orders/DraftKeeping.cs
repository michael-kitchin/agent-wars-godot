using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Orders;

/// <summary>Decides whether a player's drafted orders survive a new view.</summary>
/// <remarks>
/// <para>Purpose: Drafts live on the player's computer. A player who comes back to the same seat in the same turn, after a lost connection, keeps them. A player who comes back to another seat, or to another turn, starts with none, because a draft is an order for one seat in one turn.</para>
/// <para>When to use: By the order input each time a view is shown.</para>
/// <para>Expected outcome: True only for the same seat in the same turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DraftKeeping
{
    /// <summary>Tells whether the drafts of the last view still hold in the new one.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for every kind of match, which the order input reads and a test proves.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: False for a first view, a new turn, an observer, or another seat than before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previousTurn">The turn of the last view, or null before the first.</param>
    /// <param name="previousSeat">The seat that the last view was for, or null for an observer.</param>
    /// <param name="turn">The turn of the new view.</param>
    /// <param name="seat">The seat that the new view is for, or null for an observer.</param>
    public static bool Keeps(int? previousTurn, SeatId? previousSeat, int turn, SeatId? seat) =>
        seat is not null && previousTurn == turn && previousSeat == seat;
}
