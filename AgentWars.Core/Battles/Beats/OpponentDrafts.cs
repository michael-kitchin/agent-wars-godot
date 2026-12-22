using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Cleans the plan of an AI party before the beat uses it.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sanitizeOpponentTacticalDraftForReadyCommit</c>: each row that the beat could not carry out is dropped on its own, so one bad row never costs the party its whole plan.</para>
/// <para>When to use: For the draft of every AI party, on the battle as it stood before the beat.</para>
/// <para>Expected outcome: The rows that pass, or null when none is left and the party does not exit. An air drop is kept when it passes its check for the party and its unit is not striking. The reference lost every drop of an AI party here, because its cleaned draft is built without them (fixed).</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OpponentDrafts
{
    /// <summary>Drops the rows of a draft that cannot be carried out.</summary>
    /// <remarks>
    /// <para>Purpose: Marches that are refused or that end where the unit stands are dropped, a ranged attack is aimed again when its target fails, strikes, drops and ferries are checked for the party, a drop or a ferry of a striking unit is dropped, and a boarding is checked after the party's marches.</para>
    /// <para>When to use: Once for each AI party, before the beat.</para>
    /// <para>Expected outcome: See the type's remarks.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null context or cache.</para>
    /// </remarks>
    /// <param name="context">The battle before the beat.</param>
    /// <param name="cache">The memory of march plans.</param>
    /// <param name="draft">The party's plan, or null.</param>
    /// <param name="party">The party that wrote it.</param>
    public static BeatOrders? Sanitize(BattleContext context, MarchPlanCache cache, BeatOrders? draft, Owner party)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(cache);
        if (draft is null)
        {
            return null;
        }

        int dropped = 0;
        ImmutableArray<BeatMove>.Builder moves = ImmutableArray.CreateBuilder<BeatMove>();
        foreach (BeatMove order in draft.Moves)
        {
            MovementOutcome outcome = MovementOutcomes.ForSide(context, cache, party, order);
            if (outcome.Block is not null || context.Find(order.Unit) is not { } unit || outcome.Applied == unit.Cell)
            {
                dropped++;
                GameLog.Debug("Dropped the march of {0} to {1} from a draft", order.Unit, order.To);
                continue;
            }

            moves.Add(order);
        }

        ImmutableArray<BeatFire>.Builder ranged = ImmutableArray.CreateBuilder<BeatFire>();
        foreach (BeatFire fire in draft.Ranged)
        {
            HexCell target = fire.Target;
            BattleCheck checkedTarget = RangedTargetValidation.Validate(context, [fire.Unit], target, party);
            if (!checkedTarget.IsValid && RangedTargets.Resolve(context, fire.Unit, target) is { } retarget)
            {
                target = retarget;
                checkedTarget = RangedTargetValidation.Validate(context, [fire.Unit], target, party);
            }

            if (!checkedTarget.IsValid)
            {
                dropped++;
                GameLog.Debug("Dropped the ranged attack of {0} from a draft: {1}", fire.Unit, checkedTarget.Reason);
                continue;
            }

            ranged.Add(fire with { Target = target });
        }

        ImmutableArray<BeatStrike>.Builder strikes = ImmutableArray.CreateBuilder<BeatStrike>();
        foreach (BeatStrike strike in draft.Strikes)
        {
            BattleCheck checkedStrike = StrikeChecks.ValidateGroup(context, [strike.Unit], strike.Target, strike.TargetType, party);
            if (!checkedStrike.IsValid)
            {
                dropped++;
                GameLog.Debug("Dropped the strike of {0} from a draft: {1}", strike.Unit, checkedStrike.Reason);
                continue;
            }

            strikes.Add(strike);
        }

        HashSet<SubUnitId> striking = [.. strikes.Select(strike => strike.Unit)];
        ImmutableArray<BeatFerry>.Builder ferries = ImmutableArray.CreateBuilder<BeatFerry>();
        foreach (BeatFerry ferry in draft.Ferries)
        {
            if (striking.Contains(ferry.Unit) || !FerryAirportRules.ValidateGroup(context.Battle, context.Cells, [ferry.Unit], ferry.Destination, party).IsValid)
            {
                dropped++;
                GameLog.Debug("Dropped the ferry of {0} from a draft", ferry.Unit);
                continue;
            }

            ferries.Add(ferry);
        }

        ImmutableArray<BeatDrop>.Builder drops = ImmutableArray.CreateBuilder<BeatDrop>();
        foreach (BeatDrop drop in draft.Drops)
        {
            if (striking.Contains(drop.Unit) || !BattleAirDrops.ValidateGroup(context, [drop.Unit], drop.Target, party).IsValid)
            {
                dropped++;
                GameLog.Debug("Dropped the air drop of {0} from a draft", drop.Unit);
                continue;
            }

            drops.Add(drop);
        }

        BattleContext projected = moves.Count == 0 ? context : BattleContext.Of(context.Map, context.State, BattleProjection.AfterMarches(context, cache, party, moves));
        ImmutableArray<BeatEmbark>.Builder embarks = ImmutableArray.CreateBuilder<BeatEmbark>();
        foreach (BeatEmbark embark in draft.Embarks)
        {
            if (!EmbarkChecks.Validate(projected, party, embark).IsValid)
            {
                dropped++;
                GameLog.Debug("Dropped the boarding of {0} from a draft", embark.Unit);
                continue;
            }

            embarks.Add(embark);
        }

        int kept = moves.Count + ranged.Count + strikes.Count + drops.Count + ferries.Count + embarks.Count;
        if (dropped > 0)
        {
            GameLog.Debug("A draft lost {0} rows and kept {1}", dropped, kept);
        }

        if (kept == 0 && !draft.ExitBattle)
        {
            return null;
        }

        return new BeatOrders(moves.ToImmutable(), ranged.ToImmutable(), strikes.ToImmutable(), drops.ToImmutable(), ferries.ToImmutable(), embarks.ToImmutable(), draft.ExitBattle);
    }
}
