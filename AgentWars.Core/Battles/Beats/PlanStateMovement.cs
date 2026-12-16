using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>The sub-units as an AI's plan sees them after its own marches are assumed.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>applyMovementOrdersToPlanState</c>. A plan that follows an earlier march in the same consultation sees the units where the march puts them, without a check, and an AI's land unit aboard a carrier that is ordered to another cell has left the carrier.</para>
/// <para>When to use: When a consultation shows the board after the marches already ordered.</para>
/// <para>Expected outcome: A pure function of the battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlanStateMovement
{
    /// <summary>Moves each ordered unit to its goal.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's behavior: no order is checked, the last order for a unit wins, a human's cargo stays on its carrier, and the cargo of every carrier follows it at the end.</para>
    /// <para>When to use: When a consultation needs the board after marches.</para>
    /// <para>Expected outcome: The same battle when there are no orders, or else the battle with the units moved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match, which tells the human sides.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="orders">The marches.</param>
    public static Battle Apply(MatchState state, Battle battle, IEnumerable<BeatMove> orders)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(orders);
        Dictionary<SubUnitId, HexCell> goal = [];
        foreach (BeatMove order in orders)
        {
            goal[order.Unit] = order.To;
        }

        if (goal.Count == 0)
        {
            return battle;
        }

        ImmutableArray<SubUnit> moved = [.. battle.SubUnits.Select(unit =>
        {
            if (!goal.TryGetValue(unit.Id, out HexCell to))
            {
                return unit;
            }

            bool debark = !state.IsHuman(unit.Owner) && unit.EmbarkedOn is not null && EnterCosts.IsLand(unit.Type) && to != unit.Cell;
            return debark ? unit with { Cell = to, EmbarkedOn = null } : unit with { Cell = to };
        })];
        return battle with { SubUnits = EmbarkedCargo.Sync(moved) };
    }
}
