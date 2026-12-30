using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>The fire of defenders at an air unit over their hex.</summary>
/// <remarks>
/// <para>Purpose: Each defender with a weapon range of 1 or more rolls one die until the air unit is destroyed, which without step losses is at the first hit. Each hit before that costs the air unit one step. The defenders were listed before any casualty of the strike, so a unit that was just killed still rolls, with its own acclimation tags like every other shot. The reference looked those tags up after it had deleted the unit, so a destroyed armored defender took the weather penalty even when it was acclimated.</para>
/// <para>When to use: By air strikes on units and air drops.</para>
/// <para>Expected outcome: The defender that shot the air unit down, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AntiAirFire
{
    /// <summary>Rolls the defenders' dice at an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: A defender hits at its own attack number with origin, tech and ranged weather, and no cover.</para>
    /// <para>When to use: After a strike on units, and before a drop lands.</para>
    /// <para>Expected outcome: One die for each defender until a hit destroys the air unit. The ledger holds the dice, and each hit short of that is applied here. The air unit is never removed here, because each caller removes a shot-down unit in its own way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="target">The hex of the strike.</param>
    /// <param name="defenders">The defenders that may fire, in creation order.</param>
    /// <param name="aircraft">The air unit fired on.</param>
    public static MatchUnit? Roll(CombatLedger ledger, HexCell target, IEnumerable<MatchUnit> defenders, MatchUnit aircraft)
    {
        foreach (MatchUnit defender in defenders.Where(unit => CombatValues.WeaponRange(unit.Type) >= 1))
        {
            int threshold = RollNumbers.Ranged(ledger, defender, 0);
            var source = new RollSource(DieRollKind.AntiAir, defender.Owner, defender.Type, target);
            if (DieRolling.Roll(ledger, ledger.AirDice, source, threshold))
            {
                MatchUnit current = ledger.State.Units.FirstOrDefault(unit => unit.Id == aircraft.Id) ?? aircraft;
                if (UnitStrength.HitsLeft(ledger.State.Settings, current) <= 1)
                {
                    return defender;
                }

                CombatHits.Apply(ledger, current, new HitSource(target, LossCause.AntiAir, defender.Owner));
            }
        }

        return null;
    }
}
