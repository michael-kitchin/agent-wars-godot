using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Units;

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
    public static BeatResult Resolve(BattleContext start, BeatOrders lead, BeatOrders opposing, IRandomSources random) =>
        Run(start, lead, opposing, random, null);

    /// <summary>Resolves a beat, and may drop the lead's boardings once the marches are done.</summary>
    /// <remarks>
    /// <para>Purpose: The reference checks the lead's boardings against the sub-units after both marches, and refuses the whole beat when one fails. A refusal that the beat's own dice decide would tell the player part of the dice, so the port plays the beat and drops the boarding instead.</para>
    /// <para>When to use: By the seat-list entry of the beat.</para>
    /// <para>Expected outcome: The result. A beat never fails here.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="start">The match and battle before the beat.</param>
    /// <param name="lead">The lead party's orders.</param>
    /// <param name="opposing">The opposing party's orders.</param>
    /// <param name="random">The random sources of the match.</param>
    /// <param name="legalLeadEmbarks">A filter that keeps the lead party's legal boardings after both marches, or null to keep them all.</param>
    internal static BeatResult Run(BattleContext start, BeatOrders lead, BeatOrders opposing, IRandomSources random, Func<BattleContext, IReadOnlyList<BeatEmbark>, IReadOnlyList<BeatEmbark>>? legalLeadEmbarks)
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
        BattleContext movedContext = BattleContext.Of(start.Map, fired.State, bothMoved);
        Battle leadBoarded = BoardingPhase.Apply(bothMoved, legalLeadEmbarks?.Invoke(movedContext, lead.Embarks) ?? lead.Embarks, leadSide);
        HashSet<SubUnitId> striking = [.. merged.Strikes.Select(order => order.Unit)];
        FerryResult leadFerry = FerryPhase.Apply(BattleContext.Of(start.Map, fired.State, leadBoarded), [.. BattleAirDrops.WithoutFerryForDroppedUnits(lead.Ferries, lead.Drops, striking)], leadSide);
        FerryResult opposingFerry = FerryPhase.Apply(BattleContext.Of(start.Map, leadFerry.State, leadFerry.Battle), holds ? [] : [.. BattleAirDrops.WithoutFerryForDroppedUnits(opposing.Ferries, opposing.Drops, striking)], party);
        Battle synced = opposingFerry.Battle with { SubUnits = EmbarkedCargo.Sync(opposingFerry.Battle.SubUnits) };
        MeleeResult melee = BattleMelee.Run(BattleContext.Of(start.Map, opposingFerry.State, synced), new BattleDice(next));
        Battle advanced = BattleRefresh.Fortifications(start.Map, melee.State, melee.Battle with { Beat = start.Battle.Beat + 1, DestroyedParents = start.Battle.DestroyedParents });
        IReadOnlyList<DestroyedBattleParent> destroyed = BattleDestroyed.Describe([.. fired.DestroyedParents, .. leadFerry.Destroyed, .. opposingFerry.Destroyed, .. melee.DestroyedParents], start.State.Units);
        (MatchState noted, advanced) = BattleDestroyed.Record(melee.State, advanced, destroyed);
        return new BeatResult
        {
            State = noted,
            Battle = advanced,
            AfterMelee = melee.Battle,
            AfterMovement = bothMoved,
            Fire = fired,
            Melee = melee,
            FerryRemoved = [.. leadFerry.Removed, .. opposingFerry.Removed],
        };
    }

    /// <summary>Resolves the beat of the active battle from each party's orders.</summary>
    /// <remarks>
    /// <para>Purpose: One call from the plans of the seats to the new state. A party with no plan gives no orders. In a two-party battle an AI party's plan is treated as a draft, and a human party's plan is checked like the lead's of a battle with a human, with no sweep.</para>
    /// <para>When to use: When every party's orders for the beat are in.</para>
    /// <para>Expected outcome: The attempt. It refuses when the lead's rows fail their checks or a boarding is wrong against the battle after the lead's own marches, or when a human party of a two-party battle gives a row that fails its checks. Every refusal comes before a random stream is opened, so a refused beat draws nothing.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument. <see cref="InvalidOperationException"/> when the state has no battle.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match with its battle.</param>
    /// <param name="plans">The orders of each seat.</param>
    /// <param name="random">The random sources of the match.</param>
    public static BeatAttempt Resolve(GameMap map, MatchState state, IReadOnlyList<(SeatId Seat, BeatOrders Orders)> plans, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(random);
        Battle battle = state.Battle ?? throw new InvalidOperationException("No battle is active.");
        GameLog.Debug("Resolving beat {0} of battle {1} from {2} plans", battle.Beat, battle.Id, plans.Count);
        BattleContext context = BattleContext.Of(map, state, battle);
        var cache = new MarchPlanCache();
        Owner leadSide = battle.Parties.Lead;
        Owner party = battle.Parties.Opposing;
        BeatOrders own = PlanOf(plans, leadSide);
        BeatOrders theirs = party == Owner.Neutral ? BeatOrders.None : PlanOf(plans, party);
        BeatOrders lead;
        ImmutableArray<MarchLeg> legs = [];
        ImmutableArray<BeatMove> continued = [];
        if (battle.Parties.Shape == BattleShape.TwoParty)
        {
            (BeatOrders? leadOrders, string? leadRefusal) = TwoPartyOrders(context, cache, own, leadSide);
            (BeatOrders? opposingOrders, string? opposingRefusal) = TwoPartyOrders(context, cache, theirs, party);
            if ((leadRefusal ?? opposingRefusal) is { } refusal)
            {
                return BeatAttempt.Refused(refusal);
            }

            BeatResult played = AiOnlyBeat.Apply(context, leadOrders!, opposingOrders!, random);
            return new BeatAttempt(null, played, leadOrders!, opposingOrders!, [], []);
        }
        else
        {
            if (Refusal(context, leadSide, own) is { } reason)
            {
                return BeatAttempt.Refused(reason);
            }

            HumanMarchPlan marches = HumanMarches.Plan(context, cache, leadSide, own.Moves);
            if (marches.Failure is not null)
            {
                return BeatAttempt.Refused(marches.Failure);
            }

            if (BoardingRefusal(BattleContext.Of(map, state, BattleProjection.AfterMarches(context, cache, leadSide, marches.Applied)), leadSide, own) is { } wrongBoarding)
            {
                return BeatAttempt.Refused(wrongBoarding);
            }

            lead = own with { Moves = marches.Applied };
            legs = marches.Legs;
            continued = marches.Continuations;
        }

        BeatOrders opposing = Draft(context, cache, theirs, party) ?? BeatOrders.None;
        ImmutableArray<BeatEmbark> kept = lead.Embarks;
        BeatResult result = Run(context, lead, opposing, random, (moved, embarks) => kept = [.. AiOnlyBeat.LegalEmbarks(moved, leadSide, embarks)]);
        lead = lead with { Embarks = kept };
        result = result with { State = BoardingPersistence.Apply(result.State, result.Battle, leadSide, lead.Embarks) };
        HashSet<SubUnitId> living = [.. result.Battle.SubUnits.Select(unit => unit.Id)];
        return new BeatAttempt(null, result, lead, opposing, legs, [.. continued.Where(move => living.Contains(move.Unit))]);
    }

    /// <summary>Takes the orders of the party that a plan names.</summary>
    /// <remarks>
    /// <para>Purpose: A party with no plan gives no orders.</para>
    /// <para>When to use: By the entry.</para>
    /// <para>Expected outcome: The orders, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plans">The plans.</param>
    /// <param name="owner">The party.</param>
    private static BeatOrders PlanOf(IReadOnlyList<(SeatId Seat, BeatOrders Orders)> plans, Owner owner)
    {
        foreach ((SeatId seat, BeatOrders orders) in plans)
        {
            if (Owner.Of(seat) == owner)
            {
                return orders;
            }
        }

        return BeatOrders.None;
    }

    /// <summary>Sweeps and cuts one party's draft.</summary>
    /// <remarks>
    /// <para>Purpose: The reference adds automatic fire to a draft, then drops the rows that no longer pass.</para>
    /// <para>When to use: For a party that is not a player at the keyboard.</para>
    /// <para>Expected outcome: The cut draft, or null when nothing is left and the party did not ask to leave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle before the beat.</param>
    /// <param name="cache">The march planner's cache.</param>
    /// <param name="draft">The party's orders.</param>
    /// <param name="party">The party.</param>
    private static BeatOrders? Draft(BattleContext context, MarchPlanCache cache, BeatOrders draft, Owner party)
    {
        BeatOrders? swept = RangedTargets.WithTempo(context, draft, TempoRuleAttacks.HoldingFire(context.State, party), party, StandingOrderActions.SparedBy(context.State, party));
        return OpponentDrafts.Sanitize(context, cache, swept, party);
    }

    /// <summary>Gives one party's orders in a two-party battle.</summary>
    /// <remarks>
    /// <para>Purpose: An AI party's draft is swept and cut as the reference's AI-only beat does. A human party's orders are refused on the first row that fails, as a lead's are in a battle with a human, and are played as given, with no automatic fire added: the reference has no battle between two humans, and the user chose to check a human's orders rather than clean them.</para>
    /// <para>When to use: By <see cref="Resolve"/> for both parties of a two-party battle.</para>
    /// <para>Expected outcome: The orders to play and no refusal, or no orders and the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle before the beat.</param>
    /// <param name="cache">The march planner's cache.</param>
    /// <param name="orders">The party's orders.</param>
    /// <param name="side">The party.</param>
    private static (BeatOrders? Orders, string? Refusal) TwoPartyOrders(BattleContext context, MarchPlanCache cache, BeatOrders orders, Owner side)
    {
        if (!context.State.IsHuman(side))
        {
            return (Draft(context, cache, orders, side) ?? BeatOrders.None, null);
        }

        if (Refusal(context, side, orders) is { } reason)
        {
            return (null, reason);
        }

        HumanMarchPlan marches = HumanMarches.Plan(context, new MarchPlanCache(), side, orders.Moves);
        return marches.Failure is { } failure ? (null, failure) : (orders, null);
    }

    /// <summary>Checks the lead's fire, strike and ferry rows before anything is done.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refuses the whole commit on the first failing row.</para>
    /// <para>When to use: For the lead of a battle with a human party, and for a human party of a two-party battle.</para>
    /// <para>Expected outcome: The refusal, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle before the beat.</param>
    /// <param name="side">The lead.</param>
    /// <param name="orders">The lead's orders.</param>
    private static string? Refusal(BattleContext context, Owner side, BeatOrders orders)
    {
        foreach (BeatFire fire in orders.Ranged)
        {
            if (RangedTargetValidation.Validate(context, [fire.Unit], fire.Target, side).Reason is { } reason)
            {
                return reason;
            }
        }

        foreach (BeatStrike strike in orders.Strikes)
        {
            if (StrikeChecks.ValidateGroup(context, [strike.Unit], strike.Target, strike.TargetType, side).Reason is { } reason)
            {
                return reason;
            }
        }

        foreach (BeatFerry ferry in orders.Ferries)
        {
            if (FerryAirportRules.ValidateGroup(context.Battle, context.Cells, [ferry.Unit], ferry.Destination, side).Reason is { } reason)
            {
                return reason;
            }
        }

        return null;
    }

    /// <summary>Checks the lead's boardings against the battle after the lead's own marches.</summary>
    /// <remarks>
    /// <para>Purpose: A boarding that is wrong here is wrong whatever the dice do, so it refuses the whole beat before anything is played. A boarding that only the beat's fire, head-on stop or the opposing march makes impossible is dropped in the beat instead.</para>
    /// <para>When to use: Before the beat is played, with no dice.</para>
    /// <para>Expected outcome: The refusal, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="moved">The battle after the lead's marches.</param>
    /// <param name="side">The lead.</param>
    /// <param name="orders">The lead's orders.</param>
    private static string? BoardingRefusal(BattleContext moved, Owner side, BeatOrders orders)
    {
        foreach (BeatEmbark embark in orders.Embarks)
        {
            if (EmbarkChecks.Validate(moved, side, embark).Reason is { } reason)
            {
                return reason;
            }
        }

        return null;
    }
}
