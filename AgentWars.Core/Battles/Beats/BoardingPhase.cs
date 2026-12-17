using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Applies the boarding orders of one side to a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyTacticalEmbarkPhaseOnBattle</c>. The order checks live in <see cref="EmbarkChecks"/>. This phase only writes the links, as the reference does after it has validated.</para>
/// <para>When to use: For the opposing side before air and ranged fire, and for the leading side after the marches.</para>
/// <para>Expected outcome: A land sub-unit that belongs to the side is aboard its carrier and stands on its cell.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BoardingPhase
{
    /// <summary>Boards the sub-units the orders name.</summary>
    /// <remarks>
    /// <para>Purpose: Sets <c>EmbarkedOn</c> for each order whose sub-unit belongs to the side, with no check of the carrier, as the reference does.</para>
    /// <para>When to use: After the orders were validated.</para>
    /// <para>Expected outcome: The battle with the links and synced cargo cells, or the same battle when there are no orders.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="orders">The boarding orders.</param>
    /// <param name="side">The side whose units board.</param>
    public static Battle Apply(Battle battle, IReadOnlyCollection<BeatEmbark> orders, Owner side)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(orders);
        if (orders.Count == 0)
        {
            return battle;
        }

        GameLog.Debug("Boarding {0} orders of {1} in battle {2}", orders.Count, side, battle.Id);
        ImmutableArray<SubUnit> units = battle.SubUnits;
        foreach (BeatEmbark order in orders)
        {
            int found = EmbarkedCargo.IndexOf(units, order.Unit);
            if (found >= 0 && units[found].Owner == side)
            {
                units = units.SetItem(found, units[found] with { EmbarkedOn = order.Carrier });
            }
        }

        return battle with { SubUnits = EmbarkedCargo.Sync(units) };
    }
}
