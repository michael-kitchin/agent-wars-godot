using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>The orders that a new or transferred unit starts with.</summary>
/// <remarks>
/// <para>Purpose: A new missile holds fire, and a unit that Neutral takes over defends its own hex, as the reference creates them.</para>
/// <para>When to use: By production and by the ownership transfer.</para>
/// <para>Expected outcome: A standing order that holds its hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NewUnitOrders
{
    /// <summary>Makes an order that holds fire on the unit's hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a missile its first order.</para>
    /// <para>When to use: When a missile is formed or changes owner.</para>
    /// <para>Expected outcome: A hold fire order with the status holding.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit ID.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="cell">The unit's hex.</param>
    /// <param name="createdTurn">The turn on which the order is made.</param>
    public static StandingOrder HoldFire(UnitId unit, Owner owner, HexCell cell, int createdTurn) => Holding(unit, owner, cell, createdTurn, StandingOrderType.HoldFire, null);

    /// <summary>Makes an order that defends the unit's own hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a unit that Neutral takes over its first order.</para>
    /// <para>When to use: When a unit passes to Neutral.</para>
    /// <para>Expected outcome: A defend order with the status holding and the unit's hex as target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit ID.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="cell">The unit's hex.</param>
    /// <param name="createdTurn">The turn on which the order is made.</param>
    public static StandingOrder Defend(UnitId unit, Owner owner, HexCell cell, int createdTurn) => Holding(unit, owner, cell, createdTurn, StandingOrderType.Defend, cell);

    /// <summary>Makes a standing order that holds.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the fields of the two orders above.</para>
    /// <para>When to use: By the two methods above.</para>
    /// <para>Expected outcome: The order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit ID.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="cell">The unit's hex.</param>
    /// <param name="createdTurn">The turn on which the order is made.</param>
    /// <param name="type">The order type.</param>
    /// <param name="target">The target hex, or null.</param>
    private static StandingOrder Holding(UnitId unit, Owner owner, HexCell cell, int createdTurn, StandingOrderType type, HexCell? target) => new()
    {
        Unit = unit,
        Owner = owner,
        Type = type,
        Status = StandingOrderStatus.Holding,
        Origin = cell,
        CreatedTurn = createdTurn,
        Target = target,
        TargetUnit = null,
        MaxDistance = null,
        AvoidsEnemies = false,
        Waypoints = [],
        WaypointIndex = 0,
        TurnEnds = ImmutableArray<HexCell>.Empty,
        TurnsRemaining = 0,
        NextMove = null,
    };
}
