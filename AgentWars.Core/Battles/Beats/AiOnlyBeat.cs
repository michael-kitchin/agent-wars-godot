using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Combat;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>What a beat between two parties adds to its battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the end of the reference's <c>applyAiOnlyTacticalBeat</c>: the activity of the beat, the quiet streak and the reason the battle ends on its own, in the reference's order.</para>
/// <para>When to use: After a beat of a battle whose parties both lead by themselves, which is any battle of the two-party shape.</para>
/// <para>Expected outcome: The beat's result with its battle holding the activity, the streak and the end reason, if any.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AiOnlyBeat
{
    /// <summary>Plays one beat between two parties from their drafts.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from the reference's <c>applyAiOnlyTacticalBeat</c>. A march that cannot be carried out is dropped, a boarding that is not legal is dropped, and everything else of each draft plays as it stands. The opposing party's boardings are checked against the battle before the beat, and the lead's after both marches.</para>
    /// <para>When to use: Once for each beat of a battle of two parties, with the drafts already cleaned as a commit cleans them.</para>
    /// <para>Expected outcome: The beat's result, marked by <see cref="Finish"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The battle before the beat.</param>
    /// <param name="leadDraft">The lead party's draft.</param>
    /// <param name="opposingDraft">The opposing party's draft.</param>
    /// <param name="random">The host's random sources.</param>
    internal static BeatResult Apply(BattleContext start, BeatOrders? leadDraft, BeatOrders? opposingDraft, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Playing beat {0} of battle {1} between two parties", start.Battle.Beat, start.Battle.Id);
        Owner leadSide = start.Battle.Parties.Lead;
        Owner party = start.Battle.Parties.Opposing;
        var cache = new MarchPlanCache();
        BeatOrders lead = Kept(start, cache, leadDraft, leadSide);
        BeatOrders opposing = Kept(start, cache, opposingDraft, party);
        opposing = opposing with { Embarks = [.. LegalEmbarks(start, party, opposing.Embarks)] };
        BeatResult result = BattleBeat.Run(start, lead, opposing, random, (moved, embarks) => [.. LegalEmbarks(moved, leadSide, embarks)]);
        return Finish(start, result, lead, opposing);
    }

    /// <summary>Drops the marches of a draft that cannot be carried out.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>keptOrdersForSeat</c>.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The draft with the marches that pass, or no orders for a missing draft.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle before the beat.</param>
    /// <param name="cache">The march plans so far.</param>
    /// <param name="draft">The draft, or null.</param>
    /// <param name="party">The party that gave it.</param>
    private static BeatOrders Kept(BattleContext context, MarchPlanCache cache, BeatOrders? draft, Owner party)
    {
        if (draft is null)
        {
            return BeatOrders.None;
        }

        ImmutableArray<BeatMove> moves = [.. draft.Moves.Where(order =>
        {
            bool ok = MovementOutcomes.ForSide(context, cache, party, order).Block is null;
            if (!ok)
            {
                GameLog.Debug("Dropped the march of {0} in a beat between two parties", order.Unit);
            }

            return ok;
        })];
        return draft with { Moves = moves };
    }

    /// <summary>Keeps the boardings that are legal in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>legalEmbarkOrders</c>: the land sub-unit must exist and belong to the party, and the boarding must pass the checks.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The legal boardings, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle to check against.</param>
    /// <param name="party">The party.</param>
    /// <param name="embarks">The boardings.</param>
    internal static IEnumerable<BeatEmbark> LegalEmbarks(BattleContext context, Owner party, IEnumerable<BeatEmbark> embarks) =>
        embarks.Where(embark =>
        {
            bool legal = context.Find(embark.Unit) is { } land && land.Owner == party && EmbarkChecks.Validate(context, party, embark).IsValid;
            if (!legal)
            {
                GameLog.Debug("Dropped the boarding of {0} on {1}: not legal after the beat's fire and marches", embark.Unit, embark.Carrier);
            }

            return legal;
        });

    /// <summary>Marks the beat's battle with its activity, quiet streak and end reason.</summary>
    /// <remarks>
    /// <para>Purpose: The reasons come in the reference's order: a wiped side (mutual first), three quiet beats, both commanders leaving, then the beat limit. A battle between two humans is different: it has no quiet ending, it ends when either person exits and not only when both do (a stand-in's exit never ends it while a person is the other party), and its limit is <see cref="BattleSettings.HumanBeatLimit"/> and not the AI-only limit, by the user's decision. A battle between a human and an AI side is not of this shape and has neither ending.</para>
    /// <para>When to use: Once for each resolved beat of two parties.</para>
    /// <para>Expected outcome: The result with the battle changed and nothing else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The battle before the beat.</param>
    /// <param name="result">The resolved beat.</param>
    /// <param name="lead">The lead party's orders as applied.</param>
    /// <param name="opposing">The opposing party's orders as applied.</param>
    public static BeatResult Finish(BattleContext start, BeatResult result, BeatOrders lead, BeatOrders opposing)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(lead);
        ArgumentNullException.ThrowIfNull(opposing);
        GameLog.Debug("Marking beat {0} of battle {1} between two parties", start.Battle.Beat, start.Battle.Id);
        Owner leadSide = start.Battle.Parties.Lead;
        Owner party = start.Battle.Parties.Opposing;
        DieRoll[] attackRolls = [.. result.Fire.AirDice, .. result.Fire.RangedDice];
        var activity = new BeatActivity(start.Battle.Beat, QuietBeats.CountAttackShots(attackRolls, leadSide), QuietBeats.CountAttackShots(attackRolls, party), !result.Melee.Dice.IsEmpty);
        bool quiet = QuietBeats.IsQuiet(activity, QuietBeats.AnyMovedCloser(start.Battle.SubUnits, result.AfterMelee.SubUnits, leadSide, party), attackRolls.Any(roll => roll.Kind == DieRollKind.AntiAir));
        int streak = quiet ? (start.Battle.QuietBeatStreak ?? 0) + 1 : 0;
        TacticalAnnihilation.TwoPartyOutcome? wiped = TacticalAnnihilation.OfTwoParties(result.AfterMelee.SubUnits.Select(unit => unit.Owner), leadSide, party);
        // A battle between two people ends by their own rule: no ending for quiet beats, and the limit for people.
        bool betweenHumans = start.State.CountsAsHuman(leadSide) && start.State.CountsAsHuman(party);
        BattleSettings battles = start.State.Settings.Battles;
        BattleEndReason? reason = wiped is { } outcome
            ? outcome.IsMutual ? BattleEndReason.Mutual : BattleEndReason.Elimination
            : !betweenHumans && streak >= QuietBeats.ToEnd
                ? BattleEndReason.Quiet
                : (betweenHumans ? BattleExitRule.EndsBetweenHumans(start.State, leadSide, lead.ExitBattle, party, opposing.ExitBattle) : lead.ExitBattle && opposing.ExitBattle)
                    ? BattleEndReason.Exit
                    : AiOnlyBeatLimit.Reached(start.Battle.Beat, betweenHumans ? battles.HumanBeatLimit : battles.BeatLimit) ? BattleEndReason.BeatLimit : null;
        return result with { Battle = result.Battle with { QuietBeatStreak = streak, LastBeatActivity = activity, EndReason = reason } };
    }
}
