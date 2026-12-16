using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>What the phases of one beat produced.</summary>
/// <remarks>
/// <para>Purpose: Holds the results that the exported beats record phase by phase.</para>
/// <para>When to use: Returned by <see cref="BeatPhaseRun.Play"/>.</para>
/// <para>Expected outcome: One value for each phase result that a test compares.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record BeatPhases
{
    /// <summary>The match after the last phase.</summary>
    /// <remarks>
    /// <para>Purpose: The roster after the deletions.</para>
    /// <para>When to use: Compared with the exported state after.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchState State { get; init; }

    /// <summary>The battle after the melee.</summary>
    /// <remarks>
    /// <para>Purpose: The sub-units that survived the beat.</para>
    /// <para>When to use: Compared with the exported snapshot after.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Battle Battle { get; init; }

    /// <summary>The air and ranged phase.</summary>
    /// <remarks>
    /// <para>Purpose: Its dice and losses.</para>
    /// <para>When to use: Compared with the exported air and ranged dice.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AirRangedResult Fire { get; init; }

    /// <summary>The melee phase.</summary>
    /// <remarks>
    /// <para>Purpose: Its dice and losses.</para>
    /// <para>When to use: Compared with the exported melee dice.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MeleeResult Melee { get; init; }

    /// <summary>The draws of the combat stream, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that every phase draws as the reference does.</para>
    /// <para>When to use: Compared with the exported combat draws.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<double> CombatDraws { get; init; }

    /// <summary>The draws of the head-on contact streams, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the contact picks draw as the reference does.</para>
    /// <para>When to use: Compared with the exported head-on draws.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<double> HeadOnDraws { get; init; }
}

/// <summary>Plays the phases of one beat in the reference's order, for the tests of the phases.</summary>
/// <remarks>
/// <para>Purpose: Chains the opposing boarding, the air and ranged phase, the head-on contact, the marches, the boarding of the lead, the ferries, the cargo sync and the melee, with the order checks left to the test data, which holds orders the reference already accepted.</para>
/// <para>When to use: By the tests that compare a whole exported beat phase by phase. The beat runner of the host replaces it.</para>
/// <para>Expected outcome: The result of every phase.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BeatPhaseRun
{
    /// <summary>Plays one beat.</summary>
    /// <remarks>
    /// <para>Purpose: The shared order of <c>applyHumanTacticalDraftBeatInStrategicOrder</c> and <c>applyAiOnlyTacticalBeat</c>.</para>
    /// <para>When to use: Once for each exported beat.</para>
    /// <para>Expected outcome: See <see cref="BeatPhases"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The match and battle before the beat.</param>
    /// <param name="orders">The lead party's orders and the opposing party's.</param>
    /// <param name="random">The random sources of the beat, which record the draws.</param>
    public static BeatPhases Play(BattleContext start, (BeatOrders Lead, BeatOrders Opposing) orders, RememberingRandomSources random)
    {
        Owner lead = start.Battle.Parties.Lead;
        Owner party = start.Battle.Parties.Opposing;
        bool holds = party == Owner.Neutral;
        var cache = new MarchPlanCache();
        IRandomSource next = random.Open(new RandomSequence(RandomPurpose.Combat, BeatSeeds.Combat(start.State, start.Battle)));
        Battle opposingBoarded = BoardingPhase.Apply(start.Battle, holds ? [] : orders.Opposing.Embarks, party);
        AirRangedOrders merged = new(
            [.. orders.Lead.Strikes, .. orders.Opposing.Strikes],
            [.. orders.Lead.Ranged, .. orders.Opposing.Ranged],
            [.. orders.Lead.Drops, .. orders.Opposing.Drops]);
        AirRangedResult fired = AirRangedPhase.Run(start with { Battle = opposingBoarded }, merged, null, next);
        BattleContext afterFire = BattleContext.Of(start.Map, fired.State, fired.Battle);
        HeadOnOutcome headOn = BeatHeadOn.WithoutHolders(afterFire, cache, new SideMarch(lead, orders.Lead.Moves), new SideMarch(party, holds ? [] : orders.Opposing.Moves), random);
        Battle leadMoved = headOn.First.IsEmpty ? fired.Battle : BattleProjection.AfterMarches(afterFire, cache, lead, headOn.First);
        Battle bothMoved = headOn.Second.IsEmpty ? leadMoved : BattleProjection.AfterMarches(BattleContext.Of(start.Map, fired.State, leadMoved), cache, party, headOn.Second);
        Battle leadBoarded = BoardingPhase.Apply(bothMoved, orders.Lead.Embarks, lead);
        HashSet<SubUnitId> striking = [.. merged.Strikes.Select(order => order.Unit)];
        FerryResult leadFerry = FerryPhase.Apply(BattleContext.Of(start.Map, fired.State, leadBoarded), [.. BattleAirDrops.WithoutFerryForDroppedUnits(orders.Lead.Ferries, orders.Lead.Drops, striking)], lead);
        FerryResult opposingFerry = FerryPhase.Apply(BattleContext.Of(start.Map, leadFerry.State, leadFerry.Battle), holds ? [] : [.. BattleAirDrops.WithoutFerryForDroppedUnits(orders.Opposing.Ferries, orders.Opposing.Drops, striking)], party);
        Battle synced = opposingFerry.Battle with { SubUnits = EmbarkedCargo.Sync(opposingFerry.Battle.SubUnits) };
        MeleeResult melee = BattleMelee.Run(BattleContext.Of(start.Map, opposingFerry.State, synced), new BattleDice(next));
        return new BeatPhases
        {
            State = melee.State,
            Battle = melee.Battle,
            Fire = fired,
            Melee = melee,
            CombatDraws = random.Drawn(RandomPurpose.Combat),
            HeadOnDraws = random.Drawn(RandomPurpose.HeadOnContact),
        };
    }
}
