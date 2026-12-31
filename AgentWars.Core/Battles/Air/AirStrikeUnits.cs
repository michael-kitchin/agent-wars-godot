using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles.Air;

/// <summary>An air strike on the units of a cell.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>resolveTacticalAirStrikeAgainstUnitsOnSubUnits</c>. The attack roll adds the striker's origin and tech bonus and loses the cover of the struck cell. Then each enemy that can fire at air rolls counter-fire until one shoots the striker down.</para>
/// <para>When to use: For each strike order that names a cell with enemy units.</para>
/// <para>Expected outcome: The victim and the striker, if lost, are marked in the casualties. A fortified cell can take the hit instead of the victim.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AirStrikeUnits
{
    /// <summary>Plays one strike.</summary>
    /// <remarks>
    /// <para>Purpose: Draws one die for the attack, then one for each eligible defender until the striker is lost.</para>
    /// <para>When to use: Inside the air phase of a beat, with the units as they stand now.</para>
    /// <para>Expected outcome: Marks the casualties and records the dice. Never clears the fortification of anyone but the victim's side, and anti-air never does.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle as the strike step began, for its terrain and weather.</param>
    /// <param name="live">The sub-units that are alive now.</param>
    /// <param name="attacker">The striking air sub-unit.</param>
    /// <param name="target">The cell that is struck.</param>
    /// <param name="roll">The dice, the casualties and the ledger of the steps lost.</param>
    /// <param name="absorbHit">Spends the hit on a fortified cell, or none.</param>
    public static void Resolve(BattleContext context, IReadOnlyList<SubUnit> live, SubUnit attacker, HexCell target, (BattleDice Dice, AirCasualties Casualties, SubUnitHits Hits) roll, Func<SubUnit, bool>? absorbHit)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(live);
        ArgumentNullException.ThrowIfNull(attacker);
        GameLog.Debug("Resolving an air strike of {0} on {1}", attacker.Id, target);
        (BattleDice dice, AirCasualties casualties, SubUnitHits ledger) = roll;
        List<SubUnit> defenders = [.. live.Where(unit => unit.Cell == target && unit.Owner != attacker.Owner)];
        List<SubUnit> eligible = [.. defenders.Where(unit => !EnterCosts.IsLand(unit.Type) || !ReturnFire.IsEmbarkedLandExcluded(context.Terrain, live, unit))];
        int cover = BattleCover.Of(context.Terrain, target, TerrainCoverShooter.Air);
        bool hit = dice.Roll(DieRollKind.AirStrike, attacker.Owner, attacker.Type, target, BattleHitNumbers.AirStrike(context, attacker, cover));
        if (hit && ledger.NextVictim(defenders) is { } victim)
        {
            if (absorbHit?.Invoke(victim) != true && ledger.Hit(victim, victim.Cell))
            {
                casualties.MarkByAirStrike(live, victim.Id, [attacker.Id]);
            }
        }

        foreach (SubUnit defender in eligible)
        {
            if (casualties.Marked(attacker.Id))
            {
                break;
            }

            if (casualties.Marked(defender.Id) || !BattleRanges.HasRangedBaseline(defender.Type))
            {
                continue;
            }

            if (!dice.Roll(DieRollKind.AntiAir, defender.Owner, defender.Type, target, BattleHitNumbers.Ranged(context, defender)))
            {
                continue;
            }

            if (ledger.Hit(attacker, attacker.Cell))
            {
                casualties.MarkByReturnFire(live, attacker.Id, [defender.Id]);
                break;
            }
        }
    }
}
