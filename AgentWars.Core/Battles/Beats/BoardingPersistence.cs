using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Carries the boarding of a battle back to the strategic roster.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyTacticalEmbarkCommittedOrdersToStrategicDb</c> and <c>syncStrategicSealiftFromTacticalHexEmbarkPairs</c>. The strategic transport links are on the parent units, so a sub-unit that boarded makes its parent board the carrier's parent.</para>
/// <para>When to use: After a beat that carried boarding orders of a side, and after a slot edit.</para>
/// <para>Expected outcome: A parent aboard its carrier's parent when the rules allow it, and each other order skipped with no message.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BoardingPersistence
{
    /// <summary>Writes the links of committed boarding orders to the roster.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the transport links of the roster in step with the battle.</para>
    /// <para>When to use: After the beat succeeded, with the sub-units as they stand at its end.</para>
    /// <para>Expected outcome: An order is skipped unless both parents belong to the side, an air carrier takes infantry that still fits, and a ship carries a land unit. A written link replaces the land unit's earlier one.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="battle">The battle, to find the parents of the sub-units.</param>
    /// <param name="side">The side that gave the orders.</param>
    /// <param name="orders">The boarding orders.</param>
    public static MatchState Apply(MatchState state, Battle battle, Owner side, IEnumerable<BeatEmbark> orders)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(orders);
        GameLog.Debug("Writing the boarding of {0} to the roster", side);
        MatchState current = state;
        foreach (BeatEmbark order in orders)
        {
            if (battle.SubUnits.FirstOrDefault(unit => unit.Id == order.Unit) is not { } landSub
                || battle.SubUnits.FirstOrDefault(unit => unit.Id == order.Carrier) is not { } carrierSub
                || current.Units.FirstOrDefault(unit => unit.Id == landSub.Parent) is not { } land
                || current.Units.FirstOrDefault(unit => unit.Id == carrierSub.Parent) is not { } carrier
                || land.Owner != side || carrier.Owner != side)
            {
                continue;
            }

            if (carrier.Type == UnitType.Air)
            {
                IEnumerable<UnitType> aboard = current.Units.Where(unit => unit.Carrier == carrier.Id && unit.Id != land.Id).Select(unit => unit.Type);
                if (land.Type != UnitType.Infantry || !CargoSlots.Fits(UnitType.Air, aboard.Append(land.Type)))
                {
                    continue;
                }
            }
            else if (!(land.Type is UnitType.Infantry or UnitType.Armor && carrier.Type == UnitType.Naval))
            {
                continue;
            }

            current = current with { Units = [.. current.Units.Select(unit => unit.Id == land.Id ? unit with { Carrier = carrier.Id } : unit)] };
        }

        return current;
    }

    /// <summary>Replaces the links of the side's land units on one cell.</summary>
    /// <remarks>
    /// <para>Purpose: A slot edit rewrites the whole stack: it clears the links of every land unit of the side on the cell, then writes the pairs.</para>
    /// <para>When to use: After a slot edit of a battle succeeded.</para>
    /// <para>Expected outcome: Land units of the side on the cell lose their link, and the valid pairs are written.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="battle">The battle after the edit.</param>
    /// <param name="stack">The side and the cell of the stack.</param>
    /// <param name="pairs">The boarding pairs of the stack.</param>
    public static MatchState Sync(MatchState state, Battle battle, (Owner Side, Geometry.HexCell Cell) stack, IEnumerable<BeatEmbark> pairs)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(pairs);
        HashSet<UnitId> parents = [.. battle.SubUnits.Where(unit => unit.Cell == stack.Cell && unit.Owner == stack.Side && unit.Type is UnitType.Infantry or UnitType.Armor).Select(unit => unit.Parent)];
        MatchState cleared = state with { Units = [.. state.Units.Select(unit => parents.Contains(unit.Id) ? unit with { Carrier = null } : unit)] };
        return Apply(cleared, battle, stack.Side, pairs);
    }
}
