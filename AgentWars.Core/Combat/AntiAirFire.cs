using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>The fire of defenders at an air unit over their hex.</summary>
/// <remarks>
/// <para>Purpose: Each defender with a weapon range of 1 or more rolls one die until one hits. The defenders were listed before any casualty of the strike, so a unit that was just killed still rolls.</para>
/// <para>When to use: By air strikes on units.</para>
/// <para>Expected outcome: The defender that shot the air unit down, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AntiAirFire
{
    /// <summary>Rolls the defenders' dice at an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: A defender hits at its own attack number with origin, tech and ranged weather, and no cover.</para>
    /// <para>When to use: After a strike on units.</para>
    /// <para>Expected outcome: One die for each defender until the first hit. The ledger holds the dice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="target">The hex of the strike.</param>
    /// <param name="defenders">The defenders that may fire, in creation order.</param>
    /// <param name="killed">The defender the strike just killed, or null. It still fires, but the reference looks its acclimation up in the unit table after the unit is gone, so it has no tags.</param>
    /// <param name="raw">Whether the dice are the raw numbers of the reference's air drops, which always hit.</param>
    public static MatchUnit? Roll(CombatLedger ledger, HexCell target, IEnumerable<MatchUnit> defenders, UnitId? killed, bool raw = false)
    {
        foreach (MatchUnit defender in defenders.Where(unit => CombatValues.WeaponRange(unit.Type) >= 1))
        {
            int threshold = RollNumbers.Ranged(ledger, defender, 0, defender.Id == killed);
            var source = new RollSource(DieRollKind.AntiAir, defender.Owner, defender.Type, target);
            if (raw ? DieRolling.RollRaw(ledger, ledger.AirDice, source, threshold) : DieRolling.Roll(ledger, ledger.AirDice, source, threshold))
            {
                return defender;
            }
        }

        return null;
    }
}
