using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Fire;

/// <summary>The picking of ranged targets in a battle and the sweep for sub-units that were not ordered to fire.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>collectTacticalLegalRangedTargetHexes</c> and <c>tacticalRangedTargetResolve.ts</c>. A target is the closest legal enemy cell by hop distance, a tie going to the first cell in the battle's cell order. A side's spared owners are never picked.</para>
/// <para>When to use: When a beat's orders are completed for a side, and when a proposed target is checked.</para>
/// <para>Expected outcome: Pure functions of the battle, which never throw for a missing sub-unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RangedTargets
{
    /// <summary>Lists the cells that a sub-unit may fire at.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>collectTacticalLegalRangedTargetHexes</c>: every cell but the shooter's anchor that holds an enemy, or strikeable infrastructure when the caller names it, and passes range and mountain line of sight.</para>
    /// <para>When to use: When targets are picked or listed for a briefing.</para>
    /// <para>Expected outcome: The cells in the battle's cell order. Empty for an unknown sub-unit or a type with no ranged fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its terrain.</param>
    /// <param name="attacker">The shooter.</param>
    /// <param name="strikeable">Tells whether a cell holds infrastructure that a shot may hit; null leaves infrastructure out.</param>
    public static ImmutableArray<HexCell> Legal(BattleContext context, SubUnitId attacker, Func<HexCell, bool>? strikeable = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Find(attacker) is not { } unit || !BattleRanges.HasRangedBaseline(unit.Type))
        {
            return [];
        }

        HexCell anchor = MarchBudgets.Anchor(unit, context.Battle.SubUnits);
        IReadOnlySet<HexCell> footprint = context.Area.CellSet;
        List<HexCell> found = [];
        foreach (HexCell cell in context.Cells)
        {
            if (cell == anchor)
            {
                continue;
            }

            bool enemyHere = context.Battle.SubUnits.Any(other => other.Cell == cell && other.Owner != unit.Owner);
            if ((enemyHere || strikeable?.Invoke(cell) == true) && FireTerrain.DirectShotPasses(context.Terrain, footprint, unit.Type, anchor, cell))
            {
                found.Add(cell);
            }
        }

        return [.. found];
    }

    /// <summary>Picks the closest enemy cell that a sub-unit may fire at.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>pickClosestEnemyTacticalRangedTargetForSubUnit</c>. A cell whose distance cannot be measured ranks last and is kept, because it is a legal shot.</para>
    /// <para>When to use: When a proposed target is missing or invalid, and by the sweep.</para>
    /// <para>Expected outcome: The cell, or null when no enemy outside the spared sides is in reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its terrain.</param>
    /// <param name="attacker">The shooter.</param>
    /// <param name="spared">The sides that are never picked; null spares nobody.</param>
    public static HexCell? PickClosestEnemy(BattleContext context, SubUnitId attacker, IReadOnlySet<SeatId>? spared = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Picking the closest enemy for {0}", attacker);
        if (context.Find(attacker) is not { } unit)
        {
            return null;
        }

        HexCell anchor = MarchBudgets.Anchor(unit, context.Battle.SubUnits);
        HexCell? best = null;
        int bestDistance = int.MaxValue;
        foreach (HexCell cell in Legal(context, attacker))
        {
            if (!context.Battle.SubUnits.Any(other => other.Cell == cell && other.Owner != unit.Owner && !IsSpared(other.Owner, spared)))
            {
                continue;
            }

            int distance = HexRange.Distance(anchor, cell) ?? int.MaxValue;
            if (best is null || distance < bestDistance)
            {
                best = cell;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>Returns a valid ranged target, keeping a proposed cell that holds an enemy.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>resolveTacticalRangedTargetForSubUnit</c>, a safeguard for orders that carry a stale cell.</para>
    /// <para>When to use: When a draft's ranged row is sanitized.</para>
    /// <para>Expected outcome: The proposed cell when an enemy stands there and the shot is legal, otherwise the closest enemy cell, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its terrain.</param>
    /// <param name="attacker">The shooter.</param>
    /// <param name="proposed">The cell the order named, if any.</param>
    public static HexCell? Resolve(BattleContext context, SubUnitId attacker, HexCell? proposed)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Find(attacker) is not { } unit)
        {
            return null;
        }

        if (proposed is { } cell
            && Legal(context, attacker).Contains(cell)
            && context.Battle.SubUnits.Any(other => other.Cell == cell && other.Owner != unit.Owner))
        {
            return cell;
        }

        return PickClosestEnemy(context, attacker);
    }

    /// <summary>Gives each idle sub-unit of a side the closest legal shot.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>collectTacticalTempoAttacks</c>: a beat without a model's reply still fires. Sub-units that already attack, whose parent holds fire, or that have only spared owners in reach, get nothing.</para>
    /// <para>When to use: When a side's orders for a beat are assembled, after the model's own attacks are known.</para>
    /// <para>Expected outcome: At most one row for each sub-unit, in the order of the battle's sub-units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="args">The battle, the side and the sets that leave sub-units out.</param>
    public static TempoAttacks Tempo(TempoAttackArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        List<BeatFire> ranged = [];
        List<BeatStrike> strikes = [];
        foreach (SubUnit unit in args.Battle.Battle.SubUnits)
        {
            if (unit.Owner != args.Player || args.AlreadyAttacking.Contains(unit.Id) || args.HoldFireParents.Contains(unit.Parent))
            {
                continue;
            }

            if (PickClosestEnemy(args.Battle, unit.Id, args.SparedSides) is not { } target)
            {
                continue;
            }

            if (unit.Type == UnitType.Air)
            {
                strikes.Add(new BeatStrike(unit.Id, target, StrikeTarget.Units));
            }
            else
            {
                ranged.Add(new BeatFire(unit.Id, target));
            }
        }

        return new TempoAttacks([.. ranged], [.. strikes]);
    }

    /// <summary>Adds the sweep to a side's draft of orders.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>withTacticalTempoAttacks</c>. The draft's rows stay as they are, and a row aimed at a spared owner is kept, but nothing new is aimed at one. A unit that the draft already sends on an air drop or a ferry gets no automatic strike, because the strike would take the unit and the drop or ferry would be refused (fixed: the reference's sweep did not look at drops or ferries).</para>
    /// <para>When to use: At the commit of a beat, against the battle as it stood at the start of the beat.</para>
    /// <para>Expected outcome: The draft itself when there is nothing to add, which includes null when there was no draft either, otherwise new orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its terrain, before the beat.</param>
    /// <param name="draft">The side's orders so far, or null.</param>
    /// <param name="holdFireParents">The parent units under a hold fire order.</param>
    /// <param name="player">The side whose sub-units are swept.</param>
    /// <param name="spared">The sides that are never aimed at.</param>
    public static BeatOrders? WithTempo(BattleContext context, BeatOrders? draft, IReadOnlySet<UnitId> holdFireParents, Owner player, IReadOnlySet<SeatId> spared)
    {
        ArgumentNullException.ThrowIfNull(context);
        HashSet<SubUnitId> already = [.. (draft?.Ranged ?? []).Select(row => row.Unit), .. (draft?.Strikes ?? []).Select(row => row.Unit), .. (draft?.Drops ?? []).Select(row => row.Unit), .. (draft?.Ferries ?? []).Select(row => row.Unit)];
        TempoAttacks sweep = Tempo(new TempoAttackArgs { Battle = context, Player = player, AlreadyAttacking = already, HoldFireParents = holdFireParents, SparedSides = spared });
        if (sweep.IsEmpty)
        {
            return draft;
        }

        BeatOrders own = draft ?? BeatOrders.None;
        return own with { Ranged = [.. own.Ranged, .. sweep.Ranged], Strikes = [.. own.Strikes, .. sweep.AirStrikes] };
    }

    private static bool IsSpared(Owner owner, IReadOnlySet<SeatId>? spared) => spared is not null && owner.Seat is { } seat && spared.Contains(seat);
}
