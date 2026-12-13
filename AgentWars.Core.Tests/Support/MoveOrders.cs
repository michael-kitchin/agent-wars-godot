using System.Collections.Immutable;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Support;

/// <summary>Wraps moves in order sets.</summary>
/// <remarks>
/// <para>Purpose: Turn tests that only give moves pass them as order sets.</para>
/// <para>When to use: By the turn tests.</para>
/// <para>Expected outcome: One order set with the moves for each seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MoveOrders
{
    /// <summary>Wraps the moves of each seat in an order set.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the callers short.</para>
    /// <para>When to use: When calling the strategic turn.</para>
    /// <para>Expected outcome: A dictionary with the same seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="moves">The moves of each seat.</param>
    public static Dictionary<SeatId, OrderSet> Wrap(IReadOnlyDictionary<SeatId, ImmutableArray<UnitMove>> moves) =>
        moves.ToDictionary(pair => pair.Key, pair => new OrderSet { Moves = pair.Value.IsDefault ? [] : pair.Value });
}
