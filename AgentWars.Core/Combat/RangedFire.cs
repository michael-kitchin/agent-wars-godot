using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Resolves the ranged attacks and the return fire of a turn.</summary>
/// <remarks>
/// <para>Purpose: Attackers that share a target hex and an owner fight the defenders there as one group. All dice of a group are rolled before its casualties fall, so a defender that dies has still fired back.</para>
/// <para>When to use: After air drops, at the positions before movement.</para>
/// <para>Expected outcome: The units lost, the fortifications stripped and the dice in the ledger.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RangedFire
{
    /// <summary>Resolves the ranged attacks.</summary>
    /// <remarks>
    /// <para>Purpose: The list of units that may fight is made once, before the first group, so a passenger at sea never joins in, even after its ship is lost in an earlier group. The attacks are not checked again. Groups run by target hex, then by owner text.</para>
    /// <para>When to use: Once per turn.</para>
    /// <para>Expected outcome: The ledger is updated, and the cargo of lost ships and air units goes at the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="attacks">The attacks of all owners in the order they were given.</param>
    public static void Resolve(CombatLedger ledger, IEnumerable<RangedAttack> attacks)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(attacks);
        GameLog.Debug("Resolving the ranged attacks of turn {0}", ledger.State.TurnNumber);
        MatchState state = ledger.State;
        List<MatchUnit> listed = [.. state.Units.Where(unit => unit.Type is not (UnitType.Infantry or UnitType.Armor) || !Cargo.SitsOut(ledger.Map, state, unit))];
        Dictionary<UnitId, MatchUnit> byId = listed.ToDictionary(unit => unit.Id);
        List<(HexCell Target, Owner Owner, List<UnitId> Attackers)> groups = [];
        foreach (RangedAttack attack in attacks)
        {
            if (!byId.TryGetValue(attack.Unit, out MatchUnit? unit))
            {
                continue;
            }

            int found = groups.FindIndex(group => group.Target == attack.Target && group.Owner == unit.Owner);
            if (found < 0)
            {
                groups.Add((attack.Target, unit.Owner, [unit.Id]));
            }
            else if (!groups[found].Attackers.Contains(unit.Id))
            {
                groups[found].Attackers.Add(unit.Id);
            }
        }

        HashSet<UnitId> removed = [];
        foreach ((HexCell target, Owner owner, List<UnitId> attackers) in groups
            .OrderBy(group => group.Target)
            .ThenBy(group => OwnerTexts.Of(state, group.Owner), StringComparer.Ordinal))
        {
            Fight(ledger, listed, removed, target, owner, [.. attackers.Select(id => byId[id]).Where(unit => !removed.Contains(unit.Id))]);
        }

        CombatLosses.RemoveStrandedCargo(ledger);
    }

    /// <summary>Resolves one group.</summary>
    /// <remarks>
    /// <para>Purpose: With defenders, attackers roll and the defenders that can reach any attacker's hex fire back. Without defenders, against a fortified hex, the attackers roll until none is left. Otherwise nothing happens.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The ledger and the removed set are updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="listed">The units that may fight.</param>
    /// <param name="removed">The units lost so far.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="owner">The attacking owner.</param>
    /// <param name="attackers">The living attackers in list order.</param>
    private static void Fight(CombatLedger ledger, List<MatchUnit> listed, HashSet<UnitId> removed, HexCell target, Owner owner, List<MatchUnit> attackers)
    {
        if (attackers.Count == 0)
        {
            return;
        }

        foreach (IGrouping<HexCell, MatchUnit> firing in attackers.GroupBy(unit => unit.Cell))
        {
            ledger.Shots.Add(new ShotRecord(owner, firing.Key, target, firing.All(unit => unit.Type == UnitType.Air), false));
        }

        List<MatchUnit> defenders = [.. listed.Where(unit => unit.Cell == target && unit.Owner != owner && !removed.Contains(unit.Id))];
        if (defenders.Count == 0)
        {
            SiegeFortifications(ledger, target, owner, attackers);
            return;
        }

        int attackerHits = 0;
        foreach (MatchUnit attacker in attackers.Where(unit => CombatValues.RollsInCombat(unit.Type)))
        {
            int cover = HitNumbers.Cover(ledger.Map, target, attacker.Type == UnitType.Air ? TerrainCoverShooter.Air : TerrainCoverShooter.Surface);
            int threshold = RollNumbers.Ranged(ledger, attacker, cover);
            if (DieRolling.Roll(ledger, ledger.RangedDice, new RollSource(DieRollKind.Ranged, attacker.Owner, attacker.Type, attacker.Cell), threshold))
            {
                attackerHits++;
            }
        }

        List<Owner> returnHits = [];
        HashSet<HexCell> underFire = [];
        foreach (MatchUnit defender in defenders.Where(unit => CombatValues.RollsInCombat(unit.Type)))
        {
            bool canFire = CanReturnFire(ledger, defender, attackers.Select(unit => unit.Cell));
            if (canFire)
            {
                RecordReturnFire(ledger, defender, attackers);
                int reach = defender.Type == UnitType.Air ? CombatValues.AirStrikeRange : CombatValues.WeaponRange(defender.Type);
                underFire.UnionWith(attackers.Select(unit => unit.Cell).Where(cell => HexRange.IsWithin(defender.Cell, cell, reach)));
            }

            if (canFire
                && DieRolling.Roll(ledger, ledger.RangedDice, new RollSource(DieRollKind.ReturnFire, defender.Owner, defender.Type, defender.Cell), RollNumbers.Ranged(ledger, defender, 0)))
            {
                returnHits.Add(defender.Owner);
            }
        }

        List<MatchUnit> ordered = [.. defenders.OrderBy(unit => unit, CasualtyComparer)];
        foreach (MatchUnit lost in FortificationCombat.TakeHits(ledger, ordered, attackerHits, new HitSource(target, LossCause.RangedAttack, owner, [.. attackers.Select(unit => unit.Id)])))
        {
            removed.Add(lost.Id);
        }

        foreach (Owner shooter in returnHits)
        {
            MatchUnit? best = NextReturnVictim(ledger, attackers, removed);
            if (best is null)
            {
                break;
            }

            underFire.Add(best.Cell);

            if (FortificationCombat.AbsorbHit(ledger, best.Cell, best.Owner))
            {
                continue;
            }

            if (CombatHits.Apply(ledger, best, new HitSource(best.Cell, LossCause.ReturnFire, shooter, [.. defenders.Select(unit => unit.Id)])))
            {
                removed.Add(best.Id);
            }
        }

        // For the service record. A siege, which returned above, is no fight.
        foreach (MatchUnit defender in defenders)
        {
            ledger.NoteFight(defender.Id, true);
        }

        foreach (MatchUnit attacker in attackers)
        {
            ledger.NoteFight(attacker.Id, underFire.Contains(attacker.Cell));
        }
    }

    /// <summary>Rolls the attackers against a fortified hex without defenders.</summary>
    /// <remarks>
    /// <para>Purpose: Each attacker rolls, with the cover of the hex, until no fortification is left. Each hit strips one.</para>
    /// <para>When to use: By <see cref="Fight"/> when nobody defends the hex.</para>
    /// <para>Expected outcome: Nothing is rolled when the hex is not fortified against the owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="owner">The attacking owner.</param>
    /// <param name="attackers">The attackers.</param>
    private static void SiegeFortifications(CombatLedger ledger, HexCell target, Owner owner, List<MatchUnit> attackers)
    {
        foreach (MatchUnit attacker in attackers.Where(unit => CombatValues.RollsInCombat(unit.Type)))
        {
            if (!FortificationCombat.IsEnemyFortified(ledger.State, target, attacker.Owner))
            {
                break;
            }

            int cover = HitNumbers.Cover(ledger.Map, target, attacker.Type == UnitType.Air ? TerrainCoverShooter.Air : TerrainCoverShooter.Surface);
            if (DieRolling.Roll(ledger, ledger.RangedDice, new RollSource(DieRollKind.Ranged, owner, attacker.Type, attacker.Cell), RollNumbers.Ranged(ledger, attacker, cover)))
            {
                FortificationCombat.Strip(ledger, target);
            }
        }
    }

    /// <summary>Writes down the lines of one defender's return fire for the playback.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws a line from the defender's hex to each attacker hex that the defender can reach. This only reads results.</para>
    /// <para>When to use: By <see cref="Fight"/>, for a defender that rolled return fire.</para>
    /// <para>Expected outcome: One row for each attacker hex in the defender's range, not the defender's own hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="defender">The defender that rolled.</param>
    /// <param name="attackers">The attackers it can hit.</param>
    private static void RecordReturnFire(CombatLedger ledger, MatchUnit defender, List<MatchUnit> attackers)
    {
        int range = defender.Type == UnitType.Air ? CombatValues.AirStrikeRange : CombatValues.WeaponRange(defender.Type);
        foreach (HexCell cell in attackers.Select(unit => unit.Cell).Distinct().Where(cell => cell != defender.Cell && HexRange.IsWithin(defender.Cell, cell, range)))
        {
            ledger.Shots.Add(new ShotRecord(defender.Owner, defender.Cell, cell, defender.Type == UnitType.Air, true));
        }
    }

    /// <summary>Tells whether a defender can fire back at any attacker's hex.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit needs an intact airport at its base and a strike distance, any other unit its weapon range.</para>
    /// <para>When to use: Before a defender's return fire is rolled.</para>
    /// <para>Expected outcome: True when some attacker hex is in reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="defender">The defender.</param>
    /// <param name="attackerCells">The hexes of the attackers.</param>
    internal static bool CanReturnFire(CombatLedger ledger, MatchUnit defender, IEnumerable<HexCell> attackerCells)
    {
        int range;
        if (defender.Type == UnitType.Air)
        {
            if (ledger.State.Infrastructure.GetValueOrDefault(defender.Cell).Airports <= 0)
            {
                return false;
            }

            range = CombatValues.AirStrikeRange;
        }
        else
        {
            range = CombatValues.WeaponRange(defender.Type);
            if (range < 1)
            {
                return false;
            }
        }

        return attackerCells.Distinct().Any(cell => HexRange.IsWithin(defender.Cell, cell, range));
    }

    /// <summary>Picks the attacker that the next return hit falls on.</summary>
    /// <remarks>
    /// <para>Purpose: The hit goes to the hex with the most attackers still alive, a tie to the lowest hex, and there to the unit <see cref="CombatHits.NextVictim"/> picks.</para>
    /// <para>When to use: For each return hit.</para>
    /// <para>Expected outcome: The unit, or null when no attacker is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="attackers">The attackers.</param>
    /// <param name="removed">The units lost so far.</param>
    private static MatchUnit? NextReturnVictim(CombatLedger ledger, List<MatchUnit> attackers, HashSet<UnitId> removed)
    {
        IGrouping<HexCell, MatchUnit>? best = attackers
            .Where(unit => !removed.Contains(unit.Id))
            .GroupBy(unit => unit.Cell)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .FirstOrDefault();
        return best is null ? null : CombatHits.NextVictim(ledger, [.. best]);
    }

    /// <summary>Orders units the way casualties fall.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by defenders and attackers.</para>
    /// <para>When to use: In the sorts above. The sort is stable, so ties keep their order.</para>
    /// <para>Expected outcome: A comparer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly Comparer<MatchUnit> CasualtyComparer = Comparer<MatchUnit>.Create((left, right) => CombatValues.CompareCasualtyOrder(left.Type, right.Type));
}
