using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Fire;

/// <summary>Who may fire back in a battle, and who is left out of ranged fire.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>canDefenderReturnFireAtAttackerHex</c> in its tactical theater and <c>tacticalCombatInput.ts</c>. An air defender returns fire at any distance while the contested hex still holds an airport, as the reference reads the hex's airport count, not the cell's; any other defender needs a legal direct shot. Land units on an air carrier, or on a ship at sea, take no part in ranged fire.</para>
/// <para>When to use: By the ranged phase of a beat and by the tools that estimate it.</para>
/// <para>Expected outcome: Pure functions of the battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReturnFire
{
    /// <summary>Tells whether a defender may fire back at an attacker's cell.</summary>
    /// <remarks>
    /// <para>Purpose: Return fire follows the same terrain and range rules as a direct shot; air needs only its airport.</para>
    /// <para>When to use: Before a defender's return fire is rolled.</para>
    /// <para>Expected outcome: True when the defender may fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its terrain.</param>
    /// <param name="defender">The defender.</param>
    /// <param name="attackerCell">The attacker's cell.</param>
    public static bool CanFireAt(BattleContext context, SubUnit defender, HexCell attackerCell)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(defender);
        if (defender.Type == UnitType.Air)
        {
            return context.State.Infrastructure.GetValueOrDefault(context.Battle.Hex).Airports > 0;
        }

        return FireTerrain.DirectShotPasses(context.Terrain, context.Area.CellSet, defender.Type, defender.Cell, attackerCell);
    }

    /// <summary>Tells whether a defender may fire back at any of several cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>canDefenderReturnFireAtAnyAttackerHex</c>.</para>
    /// <para>When to use: Before return fire against a group of attackers.</para>
    /// <para>Expected outcome: True when one cell is in reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its terrain.</param>
    /// <param name="defender">The defender.</param>
    /// <param name="attackerCells">The attackers' cells.</param>
    public static bool CanFireAtAny(BattleContext context, SubUnit defender, IEnumerable<HexCell> attackerCells)
    {
        ArgumentNullException.ThrowIfNull(attackerCells);
        return attackerCells.Any(cell => CanFireAt(context, defender, cell));
    }

    /// <summary>Tells whether a land sub-unit is left out of ranged fire because of its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalEmbarkedLandExcludedFromRangedInput</c>, the battle form of the strategic rule for land at sea.</para>
    /// <para>When to use: When the ranged input of a beat is built, and by the estimates of the battle tools.</para>
    /// <para>Expected outcome: True for infantry or armor aboard an air unit, or aboard a ship on a water cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="units">The battle's sub-units.</param>
    /// <param name="unit">The sub-unit to test.</param>
    public static bool IsEmbarkedLandExcluded(TacticalTerrain terrain, IReadOnlyList<SubUnit> units, SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(unit);
        if (!EnterCosts.IsLand(unit.Type) || unit.EmbarkedOn is not { } id || units.FirstOrDefault(other => other.Id == id) is not { } carrier)
        {
            return false;
        }

        return carrier.Type == UnitType.Air || (carrier.Type == UnitType.Naval && FireTerrain.IsWater(terrain, carrier.Cell));
    }
}
