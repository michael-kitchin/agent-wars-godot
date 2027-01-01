using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Fire;

/// <summary>Fights the melee of one beat on the cells of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyTacticalMeleeAfterSupportOrders</c> and the <c>runMeleePhase</c> it calls, with no fortification hooks, as the reference passes none. Two sides in a cell roll attack against defense. Three or more roll every unit once and then choose victims by draw.</para>
/// <para>When to use: At the end of a beat, after the marches, the boarding, the ferries and the cargo sync.</para>
/// <para>Expected outcome: The units that fell are gone, an air unit takes its cargo down with it, and a parent with no sub-unit left leaves the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleMelee
{
    /// <summary>Runs the melee over every cell of the footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The beat's last fight. The sides of the cells that fight are shuffled once with raw draws, and that order decides who attacks in each cell.</para>
    /// <para>When to use: Once a beat, on the same dice as the air and ranged phases.</para>
    /// <para>Expected outcome: See <see cref="MeleeResult"/>. A sub-unit aboard an air unit does not fight.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle, the match and the map.</param>
    /// <param name="dice">The beat's dice, which also give the raw draws.</param>
    public static MeleeResult Run(BattleContext context, BattleDice dice)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(dice);
        GameLog.Debug("Fighting the melee of battle {0}, beat {1}", context.Battle.Id, context.Battle.Beat);
        ImmutableArray<SubUnit> all = context.Battle.SubUnits;
        HashSet<SubUnitId> airIds = [.. all.Where(unit => unit.Type == UnitType.Air).Select(unit => unit.Id)];
        List<SubUnit> field = [.. all.Where(unit => unit.EmbarkedOn is not { } carrier || !airIds.Contains(carrier))];
        List<Owner> shuffled = Shuffle(context, dice, field);
        HashSet<SubUnitId> removed = [];
        var hits = new SubUnitHits(context.State.Settings);
        List<(SubUnit Victim, ImmutableArray<SubUnitId> Killers, HexCell Cell)> losses = [];
        List<HexCell> combat = [];
        foreach (HexCell cell in context.Cells)
        {
            List<SubUnit> here = [.. field.Where(unit => unit.Cell == cell && !removed.Contains(unit.Id))];
            List<Owner> sides = [.. here.Select(unit => unit.Owner).Distinct().OrderBy(owner => shuffled.IndexOf(owner))];
            if (sides.Count < 2)
            {
                continue;
            }

            combat.Add(cell);
            List<(SubUnit Victim, ImmutableArray<SubUnitId> Killers)> fallen = sides.Count == 2 ? Duel(context, (dice, hits), here, sides) : Free(context, (dice, hits), here, sides);
            foreach ((SubUnit victim, ImmutableArray<SubUnitId> killers) in fallen)
            {
                removed.Add(victim.Id);
                losses.Add((victim, killers, cell));
            }
        }

        return Finish(context, (dice, hits), losses, combat);
    }

    /// <summary>Shuffles the sides that fight anywhere in the footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference collects the sides of every cell with two or more, sorts their texts, and shuffles from the end with one raw draw for each step.</para>
    /// <para>When to use: First, before any die.</para>
    /// <para>Expected outcome: The sides in the order that decides who attacks. No draw when no cell is contested.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="dice">The beat's dice.</param>
    /// <param name="field">The sub-units that fight.</param>
    private static List<Owner> Shuffle(BattleContext context, BattleDice dice, List<SubUnit> field)
    {
        HashSet<Owner> contested = [];
        foreach (HexCell cell in context.Cells)
        {
            List<Owner> sides = [.. field.Where(unit => unit.Cell == cell).Select(unit => unit.Owner).Distinct()];
            if (sides.Count >= 2)
            {
                contested.UnionWith(sides);
            }
        }

        List<Owner> shuffled = [.. contested.OrderBy(owner => OwnerTexts.Of(context.State, owner), StringComparer.Ordinal)];
        for (int index = shuffled.Count - 1; index > 0; index--)
        {
            int other = (int)Math.Floor(dice.Next() * (index + 1));
            (shuffled[index], shuffled[other]) = (shuffled[other], shuffled[index]);
        }

        return shuffled;
    }

    /// <summary>Rolls one unit's die as an attack or a defense.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the two kinds of fight.</para>
    /// <para>When to use: For every unit that rolls in a melee.</para>
    /// <para>Expected outcome: True for a hit. A missile never rolls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="dice">The beat's dice.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="attacking">Whether the unit attacks.</param>
    private static bool Roll(BattleContext context, BattleDice dice, SubUnit unit, bool attacking) =>
        CombatValues.RollsInCombat(unit.Type)
        && dice.Roll(
            attacking ? DieRollKind.Melee : DieRollKind.MeleeDefense,
            unit.Owner,
            unit.Type,
            unit.Cell,
            attacking ? BattleHitNumbers.MeleeAttack(context, unit) : BattleHitNumbers.MeleeDefense(context, unit));

    /// <summary>Resolves a cell with two sides.</summary>
    /// <remarks>
    /// <para>Purpose: Attackers roll, then defenders. The defenders' losses fall first, then the attackers'.</para>
    /// <para>When to use: For a cell with two owners.</para>
    /// <para>Expected outcome: The fallen with the units that killed them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="roll">The beat's dice and the melee's hit ledger.</param>
    /// <param name="here">The units of the cell in battle order.</param>
    /// <param name="sides">The two owners, attacker first.</param>
    private static List<(SubUnit Victim, ImmutableArray<SubUnitId> Killers)> Duel(BattleContext context, (BattleDice Dice, SubUnitHits Hits) roll, List<SubUnit> here, List<Owner> sides)
    {
        (BattleDice dice, SubUnitHits hits) = roll;
        List<SubUnit> attackers = [.. here.Where(unit => unit.Owner == sides[0])];
        List<SubUnit> defenders = [.. here.Where(unit => unit.Owner == sides[1])];
        int attackHits = attackers.Count(unit => Roll(context, dice, unit, true));
        int defenseHits = defenders.Count(unit => Roll(context, dice, unit, false));
        ImmutableArray<SubUnitId> attackerIds = [.. attackers.Select(unit => unit.Id)];
        ImmutableArray<SubUnitId> defenderIds = [.. defenders.Select(unit => unit.Id)];
        List<(SubUnit, ImmutableArray<SubUnitId>)> fallen = [];
        fallen.AddRange(TakeHits(hits, defenders, attackHits).Select(unit => (unit, attackerIds)));
        fallen.AddRange(TakeHits(hits, attackers, defenseHits).Select(unit => (unit, defenderIds)));
        return fallen;
    }

    /// <summary>Resolves a cell with three or more sides.</summary>
    /// <remarks>
    /// <para>Purpose: Every unit rolls once, the first side as attacker. Then, side by side, each hit picks a victim side with one draw weighted by the units it has left and takes that side's first unit in casualty order.</para>
    /// <para>When to use: For a cell with three or more owners.</para>
    /// <para>Expected outcome: The fallen in assignment order, each with all the units of the side that hit it. With nobody left to hit, no draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="roll">The beat's dice and the melee's hit ledger.</param>
    /// <param name="here">The units of the cell in battle order.</param>
    /// <param name="sides">The owners in shuffled order.</param>
    private static List<(SubUnit Victim, ImmutableArray<SubUnitId> Killers)> Free(BattleContext context, (BattleDice Dice, SubUnitHits Hits) roll, List<SubUnit> here, List<Owner> sides)
    {
        (BattleDice dice, SubUnitHits ledger) = roll;
        Dictionary<Owner, int> hits = [];
        foreach (Owner side in sides)
        {
            hits[side] = here.Where(unit => unit.Owner == side).Count(unit => Roll(context, dice, unit, side == sides[0]));
        }

        Dictionary<Owner, List<SubUnit>> remaining = sides.ToDictionary(side => side, side => here.Where(unit => unit.Owner == side).ToList());
        List<(SubUnit, ImmutableArray<SubUnitId>)> fallen = [];
        foreach (Owner side in sides)
        {
            ImmutableArray<SubUnitId> killers = [.. here.Where(unit => unit.Owner == side).Select(unit => unit.Id)];
            for (int left = hits[side]; left > 0; left--)
            {
                List<Owner> candidates = [.. sides.Where(other => other != side && remaining[other].Count > 0)];
                if (candidates.Count == 0)
                {
                    break;
                }

                double draw = dice.Next() * candidates.Sum(other => remaining[other].Count);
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

                SubUnit victim = ledger.NextVictim(remaining[chosen])!;
                if (ledger.Hit(victim, victim.Cell))
                {
                    remaining[chosen].Remove(victim);
                    fallen.Add((victim, killers));
                }
            }
        }

        return fallen;
    }

    /// <summary>Applies a side's hits to the units that they land on.</summary>
    /// <remarks>
    /// <para>Purpose: Each hit goes to the next victim, which leaves the side only when it is destroyed.</para>
    /// <para>When to use: For each side of a cell with two owners.</para>
    /// <para>Expected outcome: The destroyed units in the order that they fell. Hits with nobody left are lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The melee's hit ledger.</param>
    /// <param name="units">The side's units.</param>
    /// <param name="count">The hits scored against them.</param>
    private static List<SubUnit> TakeHits(SubUnitHits ledger, List<SubUnit> units, int count)
    {
        List<SubUnit> living = [.. units];
        List<SubUnit> fallen = [];
        for (int hit = 0; hit < count && ledger.NextVictim(living) is { } victim; hit++)
        {
            if (ledger.Hit(victim, victim.Cell))
            {
                living.Remove(victim);
                fallen.Add(victim);
            }
        }

        return fallen;
    }

    /// <summary>Builds the result from the losses.</summary>
    /// <remarks>
    /// <para>Purpose: Takes an air unit's cargo down with it, removes the fallen from the battle, writes the damage of the others and deletes the parents with no sub-unit left.</para>
    /// <para>When to use: Last.</para>
    /// <para>Expected outcome: With no loss, the same state, and the same battle apart from the damage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="roll">The beat's dice, for the roll record, and the melee's hit ledger.</param>
    /// <param name="losses">The fallen, in order, with their killers and the cell.</param>
    /// <param name="combat">The cells that fought.</param>
    private static MeleeResult Finish(BattleContext context, (BattleDice Dice, SubUnitHits Hits) roll, List<(SubUnit Victim, ImmutableArray<SubUnitId> Killers, HexCell Cell)> losses, List<HexCell> combat)
    {
        (BattleDice dice, SubUnitHits hits) = roll;
        if (losses.Count == 0)
        {
            return new MeleeResult { State = context.State, Battle = hits.Damage.IsEmpty ? context.Battle : context.Battle with { SubUnits = hits.Write(context.Battle.SubUnits) }, CombatCells = [.. combat], Dice = [.. dice.Rolls], Damaged = hits.Damage };
        }

        ImmutableArray<SubUnit> all = context.Battle.SubUnits;
        HashSet<SubUnitId> shot = [.. losses.Select(row => row.Victim.Id)];
        SubUnitId[] airLost = [.. losses.Where(row => row.Victim.Type == UnitType.Air).Select(row => row.Victim.Id)];
        ImmutableArray<SubUnitId> cargo = EmbarkedCargo.AboardAny(all, airLost);
        HashSet<SubUnitId> gone = [.. shot, .. cargo];
        List<SubUnit> removed = [.. losses.Select(row => row.Victim)];
        removed.AddRange(cargo.Where(id => !shot.Contains(id)).Select(id => all.First(unit => unit.Id == id)));
        List<BattleKill> kills = [.. losses.Select(row => new BattleKill(row.Victim.Id, row.Killers))];
        kills.AddRange(EmbarkedCargo.KillsForCarriers(all, [.. kills], airLost, shot));
        ImmutableArray<SubUnit> survivors = [.. all.Where(unit => !gone.Contains(unit.Id))];
        (MatchState state, ImmutableArray<MatchUnit> destroyed) = ParentLoss.Sync(context.State, all, survivors);
        return new MeleeResult
        {
            State = state,
            Battle = context.Battle with { SubUnits = hits.Write(survivors) },
            Damaged = hits.Damage,
            Kills = [.. kills],
            Removed = [.. removed],
            CombatCells = [.. combat],
            CasualtyCells = [.. losses.Select(row => row.Cell).Distinct()],
            Dice = [.. dice.Rolls],
            DestroyedParents = destroyed,
        };
    }
}
