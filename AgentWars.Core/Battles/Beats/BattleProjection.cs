using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>The battle as it will stand once a side's marches are carried out.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalMovementApply.ts</c>. A projection checks each march in order on the battle as the earlier marches left it, so a later unit sees the cells of an earlier one, and refused orders change nothing.</para>
/// <para>When to use: When a seat's AI consultation needs to see the board after its marches, and when the beat is played.</para>
/// <para>Expected outcome: Pure functions of the battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleProjection
{
    /// <summary>Moves a sub-unit to the cell where its march stops.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>withTacticalMarchStop</c>: a land unit aboard a carrier that moves to another cell by its own march leaves the carrier.</para>
    /// <para>When to use: After an order is checked.</para>
    /// <para>Expected outcome: The sub-unit on the new cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="applied">The cell where its march stops.</param>
    public static SubUnit WithMarchStop(SubUnit unit, HexCell applied)
    {
        ArgumentNullException.ThrowIfNull(unit);
        bool debarked = EnterCosts.IsLand(unit.Type) && unit.EmbarkedOn is not null && applied != unit.Cell;
        return debarked ? unit with { Cell = applied, EmbarkedOn = null } : unit with { Cell = applied };
    }

    /// <summary>Carries out a side's marches, in order, on a copy of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>projectTacticalSnapshotAfterPlayerMovementOrders</c>: each order is checked against the battle as the earlier orders left it, a refused order is skipped, and cargo follows its carrier at the end. The human and the AI paths of the reference are one function here, since the check inside already tells them apart by the side's kind.</para>
    /// <para>When to use: For any side's marches.</para>
    /// <para>Expected outcome: The battle with the sub-units moved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="cache">The battle's memory of march plans.</param>
    /// <param name="side">The side that gave the orders.</param>
    /// <param name="orders">The marches, in order.</param>
    public static Battle AfterMarches(BattleContext context, MarchPlanCache cache, Owner side, IEnumerable<BeatMove> orders)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(orders);
        return Project(context, orders, (current, order) => MovementOutcomes.ForSide(current, cache, side, order));
    }

    /// <summary>Carries out the marches of the side that opposes the battle's lead.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>projectTacticalSnapshotAfterOpponentMovementOrders</c>.</para>
    /// <para>When to use: For the opposing party's marches in a battle with a human.</para>
    /// <para>Expected outcome: The battle with the opposing party's sub-units moved. Orders for any other side's unit are skipped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="cache">The battle's memory of march plans.</param>
    /// <param name="orders">The marches, in order.</param>
    public static Battle AfterOpposingMarches(BattleContext context, MarchPlanCache cache, IEnumerable<BeatMove> orders)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(orders);
        return Project(context, orders, (current, order) => MovementOutcomes.ForOpposing(current, cache, order));
    }

    /// <summary>Checks and applies each order on the battle as the earlier orders left it.</summary>
    /// <remarks>
    /// <para>Purpose: The loop shared by the projections.</para>
    /// <para>When to use: By the projections only.</para>
    /// <para>Expected outcome: The battle with the accepted marches applied and the cargo synced to its carriers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="orders">The marches, in order.</param>
    /// <param name="check">Checks one order on a context.</param>
    private static Battle Project(BattleContext context, IEnumerable<BeatMove> orders, Func<BattleContext, BeatMove, MovementOutcome> check)
    {
        BattleContext current = context;
        foreach (BeatMove order in orders)
        {
            MovementOutcome outcome = check(current, order);
            if (!outcome.Ok || current.Find(order.Unit) is not { } unit)
            {
                GameLog.Trace("A march of {0} is skipped: {1}", order.Unit, outcome.Block);
                continue;
            }

            SubUnit moved = WithMarchStop(unit, outcome.Applied);
            current = current with { Battle = current.Battle with { SubUnits = [.. current.Battle.SubUnits.Select(candidate => candidate.Id == order.Unit ? moved : candidate)] } };
        }

        return current.Battle with { SubUnits = EmbarkedCargo.Sync(current.Battle.SubUnits) };
    }
}
