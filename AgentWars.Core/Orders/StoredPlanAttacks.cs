using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Aims the automatic attacks of a plan that was stored earlier again after the list of spared sides changed.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>repickStoredPlanAttacks</c> and <c>holdsOnlyListedEnemies</c> of the reference. A plan that a commander made before a battle already holds the attacks that the engine chose for its idle units. A side that the commander spares during the battle must not take them at the next Ready. Only rows that the engine chose are aimed again. Attacks that the commander ordered and shots of a pursuing unit stay.</para>
/// <para>When to use: After a consultation changed a seat's list of spared sides while the seat holds a plan for a later Ready.</para>
/// <para>Expected outcome: The plan without the engine's attacks that now aim at spared sides only, plus the shots that the freed units now take at the nearest enemy outside the list, and the picks that go with them.</para>
/// <para>Exceptions: An argument null exception when an argument is missing.</para>
/// </remarks>
public static class StoredPlanAttacks
{
    /// <summary>Aims the engine's attacks of a stored plan again.</summary>
    /// <remarks>
    /// <para>Purpose: Removes each engine-chosen ranged and air row whose hex now holds spared sides only, and lets the sweep give those units a new shot. Movement and every other order stay.</para>
    /// <para>When to use: When the spared sides of the seat changed and a plan is stored.</para>
    /// <para>Expected outcome: The same plan and picks when no row is stale, and otherwise the changed plan and picks.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="state">The live state, whose memory of the seat holds the list of spared sides.</param>
    /// <param name="seat">The seat that holds the plan.</param>
    /// <param name="plan">The stored plan.</param>
    /// <param name="picks">The attacks of the plan that the engine chose.</param>
    public static (OrderSet Orders, ImmutableArray<PlannedAttack> Picks) Repick(GameMap map, MatchState state, SeatId seat, OrderSet plan, ImmutableArray<PlannedAttack> picks)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(plan);
        Owner owner = Owner.Of(seat);
        IReadOnlySet<SeatId> spared = StandingOrderActions.SparedBy(state, owner);
        ImmutableArray<PlannedAttack> known = picks.IsDefault ? [] : picks;
        bool IsStale(UnitId unit, HexCell target) =>
            known.Any(pick => pick.Unit == unit && pick.Target == target) && HoldsOnlyListedEnemies(state, owner, target, spared);

        ImmutableArray<RangedAttack> staleRanged = [.. plan.RangedAttacks.Where(row => IsStale(row.Unit, row.Target))];
        ImmutableArray<AirStrike> staleStrikes = [.. plan.AirStrikes.Where(row => IsStale(row.Unit, row.Target))];
        if (staleRanged.IsEmpty && staleStrikes.IsEmpty)
        {
            return (plan, picks);
        }

        HashSet<UnitId> freed = [.. staleRanged.Select(row => row.Unit), .. staleStrikes.Select(row => row.Unit)];
        HashSet<UnitId> others = [.. state.Units.Select(unit => unit.Id).Where(id => !freed.Contains(id))];
        TempoSweep sweep = TempoRuleAttacks.Collect(map, state, seat, others);
        OrderSet next = plan with
        {
            RangedAttacks = [.. plan.RangedAttacks.Where(row => !IsStale(row.Unit, row.Target)), .. sweep.Ranged],
            AirStrikes = [.. plan.AirStrikes.Where(row => !IsStale(row.Unit, row.Target)), .. sweep.Strikes],
        };
        ImmutableArray<PlannedAttack> nextPicks =
        [
            .. known.Where(pick => !freed.Contains(pick.Unit)),
            .. sweep.Ranged.Select(row => new PlannedAttack(row.Unit, row.Target)),
            .. sweep.Strikes.Select(row => new PlannedAttack(row.Unit, row.Target)),
        ];
        return (next, nextPicks);
    }

    /// <summary>Tells whether a hex now holds spared sides only, besides the seat's own units.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>holdsOnlyListedEnemies</c>, the rule the engine applies when it picks a target.</para>
    /// <para>When to use: For each engine-chosen row.</para>
    /// <para>Expected outcome: True when a spared side stands there and no other enemy does. An empty hex gives false, and so does a hex that Neutral holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="owner">The seat's owner.</param>
    /// <param name="cell">The target hex.</param>
    /// <param name="spared">The spared sides.</param>
    private static bool HoldsOnlyListedEnemies(MatchState state, Owner owner, HexCell cell, IReadOnlySet<SeatId> spared)
    {
        List<Owner> enemies = [.. state.Units.Where(unit => unit.Cell == cell && unit.Owner != owner).Select(unit => unit.Owner).Distinct()];
        return enemies.Count > 0 && enemies.All(enemy => enemy.Seat is { } side && spared.Contains(side));
    }
}
