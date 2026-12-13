using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Resolves the units of one owner that stand alone in a hex fortified by an enemy.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>runSiegeRolls</c>. After all melee, each such unit rolls an attack number against the fortification, and a hit strips one fortified cell.</para>
/// <para>When to use: By <see cref="TurnCombat"/>, right after <see cref="Melee"/>.</para>
/// <para>Expected outcome: Fortified cells lost, counted in the ledger, and no unit lost.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class Sieges
{
    /// <summary>Rolls the sieges of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Goes through the hexes in cell order. A hex with melee or left to a battle is skipped, and so is a hex with units of more than one owner. The units roll in text order of their IDs until no fortification is left.</para>
    /// <para>When to use: Once a turn, after the melee.</para>
    /// <para>Expected outcome: The hexes that were besieged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="fought">The hexes where melee took place.</param>
    /// <param name="hexesLeftToBattle">The hexes left to a battle.</param>
    /// <param name="fighters">The units that take part in fights.</param>
    public static List<HexCell> Resolve(CombatLedger ledger, IReadOnlySet<HexCell> fought, IReadOnlySet<HexCell> hexesLeftToBattle, IReadOnlySet<UnitId> fighters)
    {
        GameLog.Debug("Resolving sieges");
        List<HexCell> besieged = [];
        foreach (HexCell cell in ledger.Map.Hexes.Keys.Order().Where(cell => !fought.Contains(cell) && !hexesLeftToBattle.Contains(cell)))
        {
            List<MatchUnit> here = [.. ledger.State.Units.Where(unit => unit.Cell == cell && fighters.Contains(unit.Id))];
            if (here.Count == 0 || here.Select(unit => unit.Owner).Distinct().Count() != 1)
            {
                continue;
            }

            Owner owner = here[0].Owner;
            if (!FortificationCombat.IsEnemyFortified(ledger.State, cell, owner))
            {
                continue;
            }

            bool rolled = false;
            foreach (MatchUnit unit in here.Where(unit => CombatValues.RollsInCombat(unit.Type)).OrderBy(unit => unit.Id.ToString(), StringComparer.Ordinal))
            {
                if (!FortificationCombat.IsEnemyFortified(ledger.State, cell, owner))
                {
                    break;
                }

                rolled = true;
                if (DieRolling.Roll(ledger, ledger.MeleeDice, new RollSource(DieRollKind.Melee, owner, unit.Type, cell), RollNumbers.MeleeAttack(ledger, unit)))
                {
                    FortificationCombat.Strip(ledger, cell);
                }
            }

            if (rolled)
            {
                besieged.Add(cell);
            }
        }

        return besieged;
    }
}
