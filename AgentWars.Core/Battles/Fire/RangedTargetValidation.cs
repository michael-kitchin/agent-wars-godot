using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Fire;

/// <summary>The check of one target for a group of shooters.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>validateTacticalGroupRangedTarget</c>. Every shooter must be on the side that gives the order, have a ranged attack, reach the target and see it past the mountains. The target must hold an enemy or infrastructure that fire can destroy.</para>
/// <para>When to use: When a human or an AI gives a ranged order to selected sub-units.</para>
/// <para>Expected outcome: Valid, or the first reason in the reference's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RangedTargetValidation
{
    /// <summary>The refusal for a target off the battle's cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first sentence.</para>
    /// <para>When to use: In the check.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OutsideBattle = "Target is outside the tactical battle.";

    /// <summary>The refusal for a target that holds nothing to hit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's last sentence.</para>
    /// <para>When to use: In the check.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NothingToHit = "Target hex has no enemy units or strikeable infrastructure";

    /// <summary>Checks a group of shooters against one target.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: See the type.</para>
    /// <para>Expected outcome: The first problem, with the shooter's label before it when it is about one shooter.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="units">The selected sub-units, each once.</param>
    /// <param name="target">The cell to shoot at.</param>
    /// <param name="attacker">The side that gives the order.</param>
    public static BattleCheck Validate(BattleContext context, IEnumerable<SubUnitId> units, HexCell target, Owner attacker)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(units);
        GameLog.Debug("Checking the ranged target {0} for {1}", target, attacker);
        if (!context.Cells.Contains(target))
        {
            return BattleCheck.Invalid(OutsideBattle);
        }

        foreach (SubUnitId id in units)
        {
            string label = BattleLabels.Of(id);
            if (context.Find(id) is not { } unit || unit.Owner != attacker)
            {
                return BattleCheck.Invalid($"{label}: Unit not in tactical battle.");
            }

            HexCell anchor = MarchBudgets.Anchor(unit, context.Battle.SubUnits);
            int range = FireTerrain.MaxRange(context.Terrain, unit.Type, anchor);
            if (range < 1)
            {
                return BattleCheck.Invalid($"{label}: Unit has no ranged attack.");
            }

            if (!HexRange.IsWithin(anchor, target, range))
            {
                return BattleCheck.Invalid($"{label}: Target out of range.");
            }

            LineOfSight line = FireTerrain.MountainLine(context.Terrain, anchor, target, unit.Type);
            if (line.TraceFailed)
            {
                GameLog.Info("The line of sight from {0} to {1} could not be traced and counts as blocked", anchor, target);
            }

            if (line.Blocked)
            {
                return BattleCheck.Invalid($"{label}: Line of sight blocked by mountains.");
            }
        }

        if (context.Battle.SubUnits.Any(unit => unit.Cell == target && unit.Owner != attacker) || StrikeableInfrastructure.Holds(context, target))
        {
            return BattleCheck.Valid;
        }

        return BattleCheck.Invalid(NothingToHit);
    }
}
