using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>What a projection of one side's orders gives.</summary>
/// <remarks>
/// <para>Purpose: The reference's projections change a snapshot and write the database. The port returns both.</para>
/// <para>When to use: As the result of <see cref="CompositeOrders.Opponent"/> and <see cref="CompositeOrders.Support"/>.</para>
/// <para>Expected outcome: The state and the battle after the orders, or a refusal and the inputs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The match state after the orders.</param>
/// <param name="Battle">The battle after the orders.</param>
/// <param name="Refusal">The reason a boarding order was refused, or null.</param>
public sealed record CompositeResult(MatchState State, Battle Battle, string? Refusal = null)
{
    /// <summary>The air and ranged result a support projection reads its ledgers from.</summary>
    /// <remarks>
    /// <para>Purpose: A support projection reports kills, losses and strikes.</para>
    /// <para>When to use: By the toast of a beat.</para>
    /// <para>Expected outcome: Null for an opposing projection, which keeps no ledger.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AirRangedResult? Fire { get; init; }

    /// <summary>The air sub-units that a ferry destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Ferry losses join the losses of the air and ranged phase.</para>
    /// <para>When to use: By the toast of a beat.</para>
    /// <para>Expected outcome: Empty unless a ferry order was illegal and its origin was lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SubUnit> FerryRemoved { get; init; } = [];
}

/// <summary>Plays a side's orders in the reference's order of phases, without melee.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalCompositeOrdersApply.ts</c>: boarding, air and ranged fire, marches, ferries and cargo sync for the opposing side, and the support orders of the leading side.</para>
/// <para>When to use: To project what a plan does, for a consultation's plan state and for tests.</para>
/// <para>Expected outcome: The state and battle after the phases. The combat stream is opened from the seed of the beat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CompositeOrders
{
    /// <summary>Projects the validated orders of the opposing side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>projectTacticalSnapshotAfterValidatedOpponentOrders</c>. A Neutral opponent only holds and fires.</para>
    /// <para>When to use: When the opposing side's plan is projected onto the battle.</para>
    /// <para>Expected outcome: Boarding, then air and ranged fire, then marches, then ferries, then synced cargo. The combat seed leaves the layout out, as the reference does here.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle and match state.</param>
    /// <param name="orders">The orders of the opposing side.</param>
    /// <param name="cache">The march plan cache of the beat.</param>
    /// <param name="random">The random sources of the match.</param>
    public static CompositeResult Opponent(BattleContext context, BeatOrders orders, MarchPlanCache cache, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Projecting the orders of the opposing side of battle {0}", context.Battle.Id);
        Owner party = context.Battle.Parties.Opposing;
        bool holds = party == Owner.Neutral;
        Battle boarded = BoardingPhase.Apply(context.Battle, holds ? [] : orders.Embarks, party);
        IRandomSource next = random.Open(new RandomSequence(RandomPurpose.Combat, BeatSeeds.Combat(context.State, context.Battle, false)));
        AirRangedResult fired = AirRangedPhase.Run(context with { Battle = boarded }, new AirRangedOrders(orders.Strikes, orders.Ranged, orders.Drops), party, next);
        BattleContext after = BattleContext.Of(context.Map, fired.State, fired.Battle);
        Battle moved = holds || orders.Moves.IsDefaultOrEmpty ? fired.Battle : BattleProjection.AfterOpposingMarches(after, cache, orders.Moves);
        HashSet<SubUnitId> striking = [.. orders.Strikes.Select(order => order.Unit)];
        ImmutableArray<BeatFerry> ferries = holds ? [] : BattleAirDrops.WithoutFerryForDroppedUnits(orders.Ferries, orders.Drops, striking);
        FerryResult ferried = FerryPhase.Apply(BattleContext.Of(context.Map, fired.State, moved), [.. ferries], party);
        return new CompositeResult(ferried.State, ferried.Battle with { SubUnits = EmbarkedCargo.Sync(ferried.Battle.SubUnits) });
    }

    /// <summary>Projects the validated support orders of one side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>projectTacticalSnapshotAfterValidatedHumanSupportOrders</c>, for any leading side. It plays air and ranged fire first, then checks and applies boarding, then ferries.</para>
    /// <para>When to use: When the leading side's support orders are projected, and by a beat.</para>
    /// <para>Expected outcome: The ledgers of the fire in <see cref="CompositeResult.Fire"/>. A boarding order that fails its check refuses the whole projection with its reason.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle and match state.</param>
    /// <param name="orders">The support orders: ranged fire, strikes, drops, ferries and boarding.</param>
    /// <param name="side">The side that gave the orders.</param>
    /// <param name="random">The random sources of the match.</param>
    public static CompositeResult Support(BattleContext context, BeatOrders orders, Owner side, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Projecting the support orders of {0} in battle {1}", side, context.Battle.Id);
        IRandomSource next = random.Open(new RandomSequence(RandomPurpose.Combat, BeatSeeds.Combat(context.State, context.Battle)));
        AirRangedResult fired = AirRangedPhase.Run(context, new AirRangedOrders(orders.Strikes, orders.Ranged, orders.Drops), side, next);
        BattleContext after = BattleContext.Of(context.Map, fired.State, fired.Battle);
        foreach (BeatEmbark order in orders.Embarks)
        {
            BattleCheck check = EmbarkChecks.Validate(after, side, order);
            if (!check.IsValid)
            {
                return new CompositeResult(context.State, context.Battle, check.Reason) { Fire = fired };
            }
        }

        Battle boarded = BoardingPhase.Apply(fired.Battle, [.. orders.Embarks], side);
        HashSet<SubUnitId> striking = [.. orders.Strikes.Select(order => order.Unit)];
        ImmutableArray<BeatFerry> ferries = BattleAirDrops.WithoutFerryForDroppedUnits(orders.Ferries, orders.Drops, striking);
        FerryResult ferried = FerryPhase.Apply(BattleContext.Of(context.Map, fired.State, boarded), [.. ferries], side);
        return new CompositeResult(ferried.State, ferried.Battle with { SubUnits = EmbarkedCargo.Sync(ferried.Battle.SubUnits) }) { Fire = fired, FerryRemoved = ferried.Removed };
    }
}
