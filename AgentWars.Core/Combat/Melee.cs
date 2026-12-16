using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Resolves the melee of hexes that hold units of two or more owners.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>runMeleePhase</c>, <c>resolveOneMeleeEngagement</c> and <c>resolveMultiSideMeleeEngagement</c>. Every owner in any contested hex is shuffled once, and the order decides who attacks.</para>
/// <para>When to use: By <see cref="TurnCombat"/>, after the moves.</para>
/// <para>Expected outcome: The units that fell are gone, with rows in the ledger, and the hexes that fought are returned so that sieges leave them out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class Melee
{
    /// <summary>Finds the hexes where two or more owners still have units that may fight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's list of melee candidates, which neither draws nor changes anything. Units that sit out, such as cargo at sea or in an air unit, are left out.</para>
    /// <para>When to use: By melee itself and by the turn that pauses before it.</para>
    /// <para>Expected outcome: The ids of the units that may fight, and each contested hex in cell order with the units that fight there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger, after the moves.</param>
    public static (HashSet<UnitId> Fighters, SortedDictionary<HexCell, List<MatchUnit>> Contested) Contest(CombatLedger ledger)
    {
        MatchState start = ledger.State;
        HashSet<UnitId> fighters = [.. start.Units.Where(unit => !Cargo.SitsOut(ledger.Map, start, unit)).Select(unit => unit.Id)];
        SortedDictionary<HexCell, List<MatchUnit>> contested = [];
        foreach (IGrouping<HexCell, MatchUnit> group in start.Units.Where(unit => fighters.Contains(unit.Id) && ledger.Map.Hexes.ContainsKey(unit.Cell)).GroupBy(unit => unit.Cell))
        {
            if (group.Select(unit => unit.Owner).Distinct().Count() >= 2)
            {
                contested[group.Key] = [.. group];
            }
        }

        return (fighters, contested);
    }

    /// <summary>Resolves every contested hex except those left to a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Units that sit out, such as cargo at sea or in an air unit, do not fight. The shuffle counts the owners of the hexes left to a battle too, because the reference shuffles before it skips. Hexes go in cell order.</para>
    /// <para>When to use: Once a turn, after the moves.</para>
    /// <para>Expected outcome: The hexes where melee took place, and the ids of the units that may fight, for the sieges.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="hexesLeftToBattle">The hexes whose fight is left to a tactical battle.</param>
    public static (HashSet<HexCell> Fought, HashSet<UnitId> Fighters) Resolve(CombatLedger ledger, IReadOnlySet<HexCell> hexesLeftToBattle)
    {
        GameLog.Debug("Resolving melee with {0} hexes left to a battle", hexesLeftToBattle.Count);
        MatchState start = ledger.State;
        (HashSet<UnitId> fighters, SortedDictionary<HexCell, List<MatchUnit>> contested) = Contest(ledger);

        List<Owner> shuffled = [.. contested.Values.SelectMany(units => units.Select(unit => unit.Owner)).Distinct().OrderBy(owner => OwnerTexts.Of(start, owner), StringComparer.Ordinal)];
        for (int index = shuffled.Count - 1; index > 0; index--)
        {
            int other = (int)Math.Floor(ledger.Dice.Next() * (index + 1));
            (shuffled[index], shuffled[other]) = (shuffled[other], shuffled[index]);
        }

        HashSet<HexCell> fought = [];
        foreach (HexCell cell in contested.Keys.Where(cell => !hexesLeftToBattle.Contains(cell)))
        {
            List<MatchUnit> here = [.. ledger.State.Units.Where(unit => unit.Cell == cell && fighters.Contains(unit.Id))];
            List<Owner> sides = [.. here.Select(unit => unit.Owner).Distinct().OrderBy(owner => shuffled.IndexOf(owner))];
            if (sides.Count < 2)
            {
                continue;
            }

            fought.Add(cell);
            if (sides.Count == 2)
            {
                Duel(ledger, cell, [.. here.Where(unit => unit.Owner == sides[0])], [.. here.Where(unit => unit.Owner == sides[1])]);
            }
            else
            {
                Free(ledger, cell, sides, here);
            }
        }

        return (fought, fighters);
    }

    /// <summary>Resolves a hex with two owners.</summary>
    /// <remarks>
    /// <para>Purpose: The attacker's units roll attack numbers, then the defender's roll defense numbers. The defenders' losses fall first, then the attackers'.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The units that fell are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="attackers">The attacking owner's units in creation order.</param>
    /// <param name="defenders">The defending owner's units in creation order.</param>
    private static void Duel(CombatLedger ledger, HexCell cell, List<MatchUnit> attackers, List<MatchUnit> defenders)
    {
        int attackHits = attackers.Count(unit => CombatValues.RollsInCombat(unit.Type)
            && DieRolling.Roll(ledger, ledger.MeleeDice, new RollSource(DieRollKind.Melee, unit.Owner, unit.Type, cell), RollNumbers.MeleeAttack(ledger, unit)));
        int defenseHits = defenders.Count(unit => CombatValues.RollsInCombat(unit.Type)
            && DieRolling.Roll(ledger, ledger.MeleeDice, new RollSource(DieRollKind.MeleeDefense, unit.Owner, unit.Type, cell), RollNumbers.MeleeDefense(ledger, unit)));
        ImmutableArray<MatchUnit> defenderLosses = FortificationCombat.TakeHits(ledger, [.. defenders.OrderBy(unit => unit, RangedFire.CasualtyComparer)], attackHits);
        ImmutableArray<MatchUnit> attackerLosses = FortificationCombat.TakeHits(ledger, [.. attackers.OrderBy(unit => unit, RangedFire.CasualtyComparer)], defenseHits);
        foreach (MatchUnit lost in defenderLosses)
        {
            CombatLosses.RemoveKeepingCargo(ledger, lost, cell, LossCause.Melee, attackers[0].Owner, [.. attackers.Select(unit => unit.Id)]);
        }

        foreach (MatchUnit lost in attackerLosses)
        {
            CombatLosses.RemoveKeepingCargo(ledger, lost, cell, LossCause.Melee, defenders[0].Owner, [.. defenders.Select(unit => unit.Id)]);
        }
    }

    /// <summary>Resolves a hex with three or more owners.</summary>
    /// <remarks>
    /// <para>Purpose: The first owner attacks and the others defend, all dice rolled before any hit lands. Then, owner by owner, each hit picks a victim owner with one draw, weighted by the units that owner has left, and takes that owner's first unit in casualty order. An absorbed hit is spent and the unit stays. With nobody left to hit, nothing is drawn.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The units that fell are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="sides">The owners in the shuffled order.</param>
    /// <param name="here">The units in the hex in creation order.</param>
    private static void Free(CombatLedger ledger, HexCell cell, List<Owner> sides, List<MatchUnit> here)
    {
        Dictionary<Owner, int> hits = [];
        foreach (Owner side in sides)
        {
            bool attacking = side == sides[0];
            hits[side] = here.Where(unit => unit.Owner == side && CombatValues.RollsInCombat(unit.Type)).Count(unit => DieRolling.Roll(
                ledger,
                ledger.MeleeDice,
                new RollSource(attacking ? DieRollKind.Melee : DieRollKind.MeleeDefense, unit.Owner, unit.Type, cell),
                attacking ? RollNumbers.MeleeAttack(ledger, unit) : RollNumbers.MeleeDefense(ledger, unit)));
        }

        Dictionary<Owner, List<MatchUnit>> remaining = sides.ToDictionary(side => side, side => (List<MatchUnit>)[.. here.Where(unit => unit.Owner == side).OrderBy(unit => unit, RangedFire.CasualtyComparer)]);
        List<(MatchUnit Victim, Owner By)> removals = [];
        foreach (Owner side in sides)
        {
            int left = hits[side];
            while (left > 0)
            {
                List<Owner> candidates = [.. sides.Where(other => other != side && remaining[other].Count > 0)];
                if (candidates.Count == 0)
                {
                    break;
                }

                int total = candidates.Sum(other => remaining[other].Count);
                double draw = ledger.Dice.Next() * total;
                Owner chosen = candidates[^1];
                foreach (Owner candidate in candidates)
                {
                    int count = remaining[candidate].Count;
                    if (draw < count)
                    {
                        chosen = candidate;
                        break;
                    }

                    draw -= count;
                }

                MatchUnit victim = remaining[chosen][0];
                left--;
                if (FortificationCombat.AbsorbHit(ledger, victim.Cell, victim.Owner))
                {
                    continue;
                }

                remaining[chosen].RemoveAt(0);
                removals.Add((victim, side));
            }
        }

        foreach ((MatchUnit victim, Owner by) in removals)
        {
            CombatLosses.RemoveKeepingCargo(ledger, victim, cell, LossCause.Melee, by, [.. here.Where(unit => unit.Owner == by).Select(unit => unit.Id)]);
        }
    }
}
