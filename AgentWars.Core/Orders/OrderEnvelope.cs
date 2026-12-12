using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Orders;

/// <summary>One seat's orders for one turn.</summary>
/// <remarks>
/// <para>Purpose: Carries committed orders from a client or a commander to the resolution, tagged with the seat and turn.</para>
/// <para>When to use: Built by the host from a ready request or a consultation.</para>
/// <para>Expected outcome: An immutable value. It is checked by <see cref="OrderGuards"/> before use.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that gives the orders.</param>
/// <param name="TurnNumber">The turn they are for.</param>
/// <param name="Orders">The orders, at most one for each unit.</param>
public sealed record OrderEnvelope(SeatId Seat, int TurnNumber, ImmutableArray<MoveOrder> Orders)
{
    /// <summary>Makes an envelope with no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Stands for a seat that gives no orders, such as a commander that timed out.</para>
    /// <para>When to use: Whenever a seat commits nothing.</para>
    /// <para>Expected outcome: An envelope with an empty order list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="turnNumber">The turn.</param>
    public static OrderEnvelope Empty(SeatId seat, int turnNumber)
    {
        GameLog.Debug("Making an empty envelope for {0} on turn {1}", seat, turnNumber);
        return new OrderEnvelope(seat, turnNumber, []);
    }
}
