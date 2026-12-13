using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Removes air units that are left without a base.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>destroyAirUnitsWithInvalidBase</c>. After control is settled, an air unit in a hex where no airport is left or its owner does not control the hex is lost with its cargo, unless units of two or more owners share the hex.</para>
/// <para>When to use: By the turn, right after control changes.</para>
/// <para>Expected outcome: The air units and their cargo gone, in creation order, with a row for each in the ledger.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class InvalidAirBase
{
    /// <summary>Removes the stranded air units.</summary>
    /// <remarks>
    /// <para>Purpose: A hex counts as contested when units of two owners stand in it, cargo included.</para>
    /// <para>When to use: Once a turn.</para>
    /// <para>Expected outcome: The state without the stranded air units and their cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger holding the state after control.</param>
    public static void Remove(CombatLedger ledger)
    {
        GameLog.Debug("Removing air units without a base");
        foreach (MatchUnit air in ledger.State.Units.Where(unit => unit.Type == UnitType.Air).ToList())
        {
            MatchState state = ledger.State;
            if (state.Units.Where(unit => unit.Cell == air.Cell).Select(unit => unit.Owner).Distinct().Count() >= 2)
            {
                continue;
            }

            if (state.Infrastructure.GetValueOrDefault(air.Cell).Airports > 0 && state.Control.TryGetValue(air.Cell, out Owner controller) && controller == air.Owner)
            {
                continue;
            }

            CombatLosses.Remove(ledger, [air], air.Cell, LossCause.AirBaseLost, null);
        }
    }
}
