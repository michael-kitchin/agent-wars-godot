using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Battles.Fire;

/// <summary>The rule that keeps a shooter in place when its march was cut short.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>holdsShooterOnClampedMove</c>. A move that the beat shortened, onto a cell with no enemy, is not played when the sub-unit already has an enemy to shoot at.</para>
/// <para>When to use: When the beat applies the cells that a march really reached.</para>
/// <para>Expected outcome: True only for a shortened step onto a cell without an enemy, by a sub-unit that can pick a target now.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ClampedMoveGuards
{
    /// <summary>Tells whether the shooter holds its cell.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: See the type.</para>
    /// <para>Expected outcome: False for an unknown sub-unit, for a step that reached the ordered cell, for a step onto an enemy, and when the spared sides leave no target.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="cells">The cell that was ordered and the cell that was applied.</param>
    /// <param name="spared">The sides whose units are not shot at, or none.</param>
    public static bool HoldsShooter(BattleContext context, SubUnitId unit, (HexCell Ordered, HexCell Applied) cells, IReadOnlySet<SeatId>? spared = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Checking whether {0} holds on a clamped move", unit);
        if (context.Find(unit) is not { } shooter || cells.Applied == cells.Ordered)
        {
            return false;
        }

        bool entersEnemy = context.Battle.SubUnits.Any(other => other.Cell == cells.Applied && other.Owner != shooter.Owner);
        return !entersEnemy && RangedTargets.PickClosestEnemy(context, unit, spared) is not null;
    }
}
