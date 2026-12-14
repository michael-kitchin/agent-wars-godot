using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Gives an idle unit of a commander's seat the shot it has in range.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>collectTempoRuleAttacks</c> and <c>mergeCommanderAttackOrders</c>. A model that orders no attack still fires the units that have a legal shot, so a seat is never passive by omission.</para>
/// <para>When to use: When the complete orders of a seat that a model leads are built, from a reply or without one.</para>
/// <para>Expected outcome: Ranged attacks and air strikes for units that have none, in the order of the seat's units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TempoRuleAttacks
{
    /// <summary>Finds the shots of the units that have no attack yet.</summary>
    /// <remarks>
    /// <para>Purpose: Takes each unit of the seat in state order, skips those that hold fire or already attack, and gives the others the nearest legal target, as a defend order does.</para>
    /// <para>When to use: After the standing orders and the model's rows are known.</para>
    /// <para>Expected outcome: The sweep's attacks. Nothing when the seat sees no enemy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="alreadyAttacking">The units that already have a ranged attack or an air strike, or that ferry or drop.</param>
    public static TempoSweep Collect(GameMap map, MatchState state, SeatId seat, IReadOnlySet<UnitId> alreadyAttacking)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(alreadyAttacking);
        Owner owner = Owner.Of(seat);
        var routes = new OrderRoutes(map, state, owner);
        if (!routes.Others.Any())
        {
            return TempoSweep.Empty;
        }

        HashSet<UnitId> holdingFire = HoldingFire(state, owner);
        var context = new FireContext(map, state, routes, StandingOrderActions.SparedBy(state, owner));
        var fire = new FireLists();
        foreach (MatchUnit unit in state.Units.Where(candidate => candidate.Owner == owner))
        {
            if (!alreadyAttacking.Contains(unit.Id) && !holdingFire.Contains(unit.Id))
            {
                AutomaticFire.Add(context, unit, FireKind.Defend, null, fire);
            }
        }

        return new TempoSweep([.. fire.Ranged], [.. fire.Strikes]);
    }

    /// <summary>Merges a model's attacks with the standing orders' and the sweep.</summary>
    /// <remarks>
    /// <para>Purpose: A row of the model replaces a standing order of the same unit, a unit that ferries or drops gets no standing strike, and the sweep fills in the units left over. The picks that the standing orders and the sweep made are returned, to be stored with the plan.</para>
    /// <para>When to use: When a reply's attack rows are applied.</para>
    /// <para>Expected outcome: The standing rows that the model did not replace, then the model's rows, then the sweep's, and the picks of the standing orders and the sweep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="standing">The attacks the standing orders gave.</param>
    /// <param name="model">The attacks the model ordered.</param>
    /// <param name="modelCarriers">The units the model told to ferry or drop.</param>
    public static MergedAttacks Merge(GameMap map, MatchState state, SeatId seat, OrderSet standing, OrderSet model, IReadOnlySet<UnitId> modelCarriers)
    {
        ArgumentNullException.ThrowIfNull(standing);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(modelCarriers);
        HashSet<UnitId> claimed = [.. model.RangedAttacks.Select(row => row.Unit), .. model.AirStrikes.Select(row => row.Unit)];
        ImmutableArray<RangedAttack> keptRanged = [.. standing.RangedAttacks.Where(row => !claimed.Contains(row.Unit))];
        ImmutableArray<AirStrike> keptStrikes = [.. standing.AirStrikes.Where(row => !claimed.Contains(row.Unit) && !modelCarriers.Contains(row.Unit))];
        ImmutableArray<RangedAttack> ranged = [.. keptRanged, .. model.RangedAttacks];
        ImmutableArray<AirStrike> strikes = [.. keptStrikes, .. model.AirStrikes];
        HashSet<UnitId> attacking = [.. ranged.Select(row => row.Unit), .. strikes.Select(row => row.Unit), .. modelCarriers];
        TempoSweep sweep = Collect(map, state, seat, attacking);
        Owner owner = Owner.Of(seat);
        HashSet<UnitId> pursuing = [.. state.StandingOrders.Values.Where(order => order.Owner == owner && order.Type == StandingOrderType.Pursue).Select(order => order.Unit)];
        ImmutableArray<PlannedAttack> picks =
        [
            .. keptRanged.Where(row => !pursuing.Contains(row.Unit)).Select(row => new PlannedAttack(row.Unit, row.Target)),
            .. keptStrikes.Where(row => !pursuing.Contains(row.Unit)).Select(row => new PlannedAttack(row.Unit, row.Target)),
            .. sweep.Ranged.Select(row => new PlannedAttack(row.Unit, row.Target)),
            .. sweep.Strikes.Select(row => new PlannedAttack(row.Unit, row.Target)),
        ];
        return new MergedAttacks([.. ranged, .. sweep.Ranged], [.. strikes, .. sweep.Strikes], picks);
    }

    /// <summary>Lists the units of an owner that hold fire.</summary>
    /// <remarks>
    /// <para>Purpose: A hold-fire order means the unit takes no shot of its own.</para>
    /// <para>When to use: By the sweep and the ferry sweep.</para>
    /// <para>Expected outcome: The unit IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="owner">The owner.</param>
    internal static HashSet<UnitId> HoldingFire(MatchState state, Owner owner) =>
        [.. state.StandingOrders.Values.Where(order => order.Owner == owner && order.Type == StandingOrderType.HoldFire).Select(order => order.Unit)];
}

/// <summary>The shots a sweep found.</summary>
/// <remarks>
/// <para>Purpose: Returns both lists of a sweep together.</para>
/// <para>When to use: By <see cref="TempoRuleAttacks"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ranged">The ranged attacks.</param>
/// <param name="Strikes">The air strikes.</param>
public sealed record TempoSweep(ImmutableArray<RangedAttack> Ranged, ImmutableArray<AirStrike> Strikes)
{
    /// <summary>A sweep that found nothing.</summary>
    public static TempoSweep Empty { get; } = new([], []);
}

/// <summary>The attacks of a seat after a model's rows were merged in.</summary>
/// <remarks>
/// <para>Purpose: Carries the rows and the picks that the plan stores.</para>
/// <para>When to use: By <see cref="TempoRuleAttacks.Merge"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ranged">The ranged attacks.</param>
/// <param name="Strikes">The air strikes.</param>
/// <param name="Picks">The attacks that the standing orders and the sweep chose, which a change of the spared sides may re-aim.</param>
public sealed record MergedAttacks(ImmutableArray<RangedAttack> Ranged, ImmutableArray<AirStrike> Strikes, ImmutableArray<PlannedAttack> Picks);
