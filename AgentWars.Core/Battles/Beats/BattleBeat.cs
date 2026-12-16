using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Resolves one beat of a battle from the orders both parties gave.</summary>
/// <remarks>
/// <para>Purpose: Ports the phase order of <c>applyHumanTacticalDraftBeatInStrategicOrder</c> and <c>applyAiOnlyTacticalBeat</c>: the opposing party boards, air and ranged fire is resolved for both, head-on contact is settled, the lead marches, then the opposing party, the lead boards, both ferry, the cargo is synced and the melee is fought. The orders must already be checked and trimmed.</para>
/// <para>When to use: Once for each beat, after the orders of both parties are final.</para>
/// <para>Expected outcome: The state and battle after the beat, with each phase's result. Every die and draw comes from the combat stream of the beat or the head-on stream, in the reference's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleBeat
{
    /// <summary>Resolves a beat.</summary>
    /// <remarks>
    /// <para>Purpose: The single path of a beat for every shape of battle.</para>
    /// <para>When to use: After the orders were validated and the marches trimmed to their first stop.</para>
    /// <para>Expected outcome: See <see cref="BeatResult"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="start">The match and battle before the beat.</param>
    /// <param name="lead">The lead party's orders.</param>
    /// <param name="opposing">The opposing party's orders. A Neutral opposing party holds and gives none.</param>
    /// <param name="random">The random sources of the match.</param>
    public static BeatResult Resolve(BattleContext start, BeatOrders lead, BeatOrders opposing, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(lead);
        ArgumentNullException.ThrowIfNull(opposing);
        ArgumentNullException.ThrowIfNull(random);
        Owner leadSide = start.Battle.Parties.Lead;
        Owner party = start.Battle.Parties.Opposing;
        bool holds = party == Owner.Neutral;
        var cache = new MarchPlanCache();
        IRandomSource next = random.Open(new RandomSequence(RandomPurpose.Combat, BeatSeeds.Combat(start.State, start.Battle)));
        Battle opposingBoarded = BoardingPhase.Apply(start.Battle, holds ? [] : opposing.Embarks, party);
        AirRangedOrders merged = new([.. lead.Strikes, .. opposing.Strikes], [.. lead.Ranged, .. opposing.Ranged], [.. lead.Drops, .. opposing.Drops]);
        AirRangedResult fired = AirRangedPhase.Run(start with { Battle = opposingBoarded }, merged, null, next);
        BattleContext afterFire = BattleContext.Of(start.Map, fired.State, fired.Battle);
        HeadOnOutcome headOn = BeatHeadOn.WithoutHolders(afterFire, cache, new SideMarch(leadSide, lead.Moves), new SideMarch(party, holds ? [] : opposing.Moves), random);
        Battle leadMoved = headOn.First.IsEmpty ? fired.Battle : BattleProjection.AfterMarches(afterFire, cache, leadSide, headOn.First);
        Battle bothMoved = headOn.Second.IsEmpty ? leadMoved : BattleProjection.AfterMarches(BattleContext.Of(start.Map, fired.State, leadMoved), cache, party, headOn.Second);
        Battle leadBoarded = BoardingPhase.Apply(bothMoved, lead.Embarks, leadSide);
        HashSet<SubUnitId> striking = [.. merged.Strikes.Select(order => order.Unit)];
        FerryResult leadFerry = FerryPhase.Apply(BattleContext.Of(start.Map, fired.State, leadBoarded), [.. BattleAirDrops.WithoutFerryForDroppedUnits(lead.Ferries, lead.Drops, striking)], leadSide);
        FerryResult opposingFerry = FerryPhase.Apply(BattleContext.Of(start.Map, leadFerry.State, leadFerry.Battle), holds ? [] : [.. BattleAirDrops.WithoutFerryForDroppedUnits(opposing.Ferries, opposing.Drops, striking)], party);
        Battle synced = opposingFerry.Battle with { SubUnits = EmbarkedCargo.Sync(opposingFerry.Battle.SubUnits) };
        MeleeResult melee = BattleMelee.Run(BattleContext.Of(start.Map, opposingFerry.State, synced), new BattleDice(next));
        Battle advanced = BattleRefresh.Fortifications(start.Map, melee.State, melee.Battle with { Beat = start.Battle.Beat + 1 });
        return new BeatResult
        {
            State = melee.State,
            Battle = advanced,
            AfterMelee = melee.Battle,
            AfterMovement = bothMoved,
            Fire = fired,
            Melee = melee,
            FerryRemoved = [.. leadFerry.Removed, .. opposingFerry.Removed],
        };
    }
}
