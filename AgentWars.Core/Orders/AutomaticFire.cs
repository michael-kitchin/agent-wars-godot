using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Says which kind of automatic fire a standing order gives this turn.</summary>
/// <remarks>
/// <para>Purpose: A defend fires at the nearest enemy in range, a march at the nearest enemy that is not yet in contact, a pursuit at its target.</para>
/// <para>When to use: Returned by the standing order rules to <see cref="AutomaticFire"/>.</para>
/// <para>Expected outcome: One of four kinds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal enum FireKind
{
    /// <summary>The order does not fire.</summary>
    None,

    /// <summary>A defending unit fires at the nearest enemy in range, even on the way to its post.</summary>
    Defend,

    /// <summary>A marching unit that engages on the way fires at the nearest enemy at distance 1 or more.</summary>
    March,

    /// <summary>A pursuing unit fires at its target when in range.</summary>
    Pursue,
}

/// <summary>Turns a standing order's fire kind into ranged attacks and air strikes.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's nearest legal engagement. The enemies are the other owners' units the owner can see, in creation order, and a later enemy must be strictly nearer to win. The AI's hold on automatic fire comes with the AI, so no owner is spared here.</para>
/// <para>When to use: By <see cref="StandingOrderActions"/> for each unit that follows an order.</para>
/// <para>Expected outcome: Appends at most one ranged attack or strike for the unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AutomaticFire
{
    /// <summary>Adds the fire of one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Distance is measured from the unit's hex before any move.</para>
    /// <para>When to use: After a unit's order was followed.</para>
    /// <para>Expected outcome: A ranged attack or an air strike appended, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The map, the state and the owner's routes.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="kind">The fire kind.</param>
    /// <param name="target">The pursued unit's hex, for a pursuit.</param>
    /// <param name="output">The lists to add to.</param>
    public static void Add(FireContext context, MatchUnit unit, FireKind kind, HexCell? target, FireLists output)
    {
        if (kind == FireKind.None)
        {
            return;
        }

        if (unit.Type == UnitType.Air)
        {
            if (kind == FireKind.Defend && NearestStrike(context, unit) is { } strike)
            {
                output.Strikes.Add(new AirStrike(unit.Id, strike, StrikeTarget.Units));
            }

            return;
        }

        int range = CombatValues.WeaponRange(unit.Type);
        if (range < 1)
        {
            return;
        }

        if (kind == FireKind.Pursue)
        {
            if (target is { } cell && HexRange.Distance(unit.Cell, cell) is { } away && away <= range)
            {
                output.Ranged.Add(new RangedAttack(unit.Id, cell));
            }

            return;
        }

        int least = kind == FireKind.March ? 1 : 0;
        HexCell? nearest = null;
        int nearestDistance = int.MaxValue;
        foreach (MatchUnit enemy in context.Targets)
        {
            if (HexRange.Distance(unit.Cell, enemy.Cell) is { } distance && distance >= least && distance <= range && distance < nearestDistance)
            {
                nearest = enemy.Cell;
                nearestDistance = distance;
            }
        }

        if (nearest is { } hex)
        {
            output.Ranged.Add(new RangedAttack(unit.Id, hex));
        }
    }

    /// <summary>Finds the nearest enemy hex that an air unit may legally strike.</summary>
    /// <remarks>
    /// <para>Purpose: Enemies without a distance rank last, and a hex at distance 0 counts.</para>
    /// <para>When to use: By <see cref="Add"/>.</para>
    /// <para>Expected outcome: The hex, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The map, the state and the owner's routes.</param>
    /// <param name="unit">The air unit.</param>
    private static HexCell? NearestStrike(FireContext context, MatchUnit unit)
    {
        HexCell? nearest = null;
        int nearestDistance = int.MaxValue;
        bool found = false;
        foreach (MatchUnit enemy in context.Targets)
        {
            if (!HexRange.IsWithin(unit.Cell, enemy.Cell, CombatValues.AirStrikeRange)
                || AirRules.CheckForOwner(context.Map, context.State, new AirStrike(unit.Id, enemy.Cell, StrikeTarget.Units)) is not null)
            {
                continue;
            }

            int distance = HexRange.Distance(unit.Cell, enemy.Cell) ?? int.MaxValue;
            if (!found || distance < nearestDistance)
            {
                found = true;
                nearest = enemy.Cell;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}

/// <summary>What automatic fire reads.</summary>
/// <remarks>
/// <para>Purpose: Keeps the argument lists of <see cref="AutomaticFire"/> short.</para>
/// <para>When to use: By <see cref="StandingOrderActions"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The map.</param>
/// <param name="State">The state after the orders were refreshed.</param>
/// <param name="Routes">The owner's routes, whose other units are the enemies it can see.</param>
/// <param name="Spared">The sides that the owner will not fire at by itself. A human seat and Neutral spare none.</param>
internal sealed record FireContext(GameMap Map, MatchState State, OrderRoutes Routes, IReadOnlySet<SeatId> Spared)
{
    /// <summary>The units that automatic fire may choose.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves out the units of the sides the owner spares, as the reference does for defend and en route fire and for the sweep.</para>
    /// <para>When to use: By <see cref="AutomaticFire"/>.</para>
    /// <para>Expected outcome: The visible units of other owners, in state order, without the spared sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<MatchUnit> Targets => Routes.Others.Where(unit => unit.Owner.Seat is not { } side || !Spared.Contains(side));
}

/// <summary>The lists that automatic fire fills.</summary>
/// <remarks>
/// <para>Purpose: Collects ranged attacks and strikes in unit order.</para>
/// <para>When to use: By <see cref="StandingOrderActions"/>.</para>
/// <para>Expected outcome: Mutable lists of one call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class FireLists
{
    /// <summary>The ranged attacks so far.</summary>
    /// <remarks>
    /// <para>Purpose: Output.</para>
    /// <para>When to use: By <see cref="AutomaticFire"/>.</para>
    /// <para>Expected outcome: In unit order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<RangedAttack> Ranged { get; } = [];

    /// <summary>The air strikes so far.</summary>
    /// <remarks>
    /// <para>Purpose: Output.</para>
    /// <para>When to use: By <see cref="AutomaticFire"/>.</para>
    /// <para>Expected outcome: In unit order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<AirStrike> Strikes { get; } = [];
}
