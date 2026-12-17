using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>The order checks for the air strikes of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>validateTacticalOpponentAirStrikeOrder</c>, <c>validateTacticalHumanAirStrikeGroup</c> and <c>tacticalInfrastructureStrikeStaysOnEnclosingHex</c>. The two paths differ in their texts and in whether the unit's id or the group's id is named. The path comes from the kind of the seat.</para>
/// <para>When to use: When a seat orders an air strike in a battle.</para>
/// <para>Expected outcome: Pure functions of the battle and the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrikeChecks
{
    /// <summary>The refusal for a strike on infrastructure outside the contested hex.</summary>
    /// <remarks>
    /// <para>Purpose: Strikes on an airport, a seaport or a town may only hit the hex the battle is for.</para>
    /// <para>When to use: When a strike order is refused.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ContestedHexOnly = "Air strikes may only target the contested strategic hex.";

    /// <summary>Tells whether an infrastructure strike on a cell stays on the contested hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalInfrastructureStrikeStaysOnEnclosingHex</c>: the cell must be a core cell of the battle.</para>
    /// <para>When to use: Before an infrastructure strike is accepted.</para>
    /// <para>Expected outcome: True for a core cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="target">The cell struck.</param>
    public static bool StaysOnContestedHex(BattleContext context, AgentWars.Core.Geometry.HexCell target)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Area.IsCore(target);
    }

    /// <summary>Checks the air strike of one unit, as the opposing sides' path does.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>validateTacticalOpponentAirStrikeOrder</c>. A human side's unit is refused here, because a human's strike goes through <see cref="ValidateGroup"/>.</para>
    /// <para>When to use: When an AI seat's strike is checked.</para>
    /// <para>Expected outcome: A valid check, or the refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="order">The strike.</param>
    public static BattleCheck ValidateForAi(BattleContext context, BeatStrike order)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Checking the air strike of {0} for an AI seat", order.Unit);
        if (context.Find(order.Unit) is not { } unit)
        {
            return BattleCheck.Invalid($"Unit not found: {BattleLabels.Of(order.Unit)}");
        }

        if (context.State.IsHuman(unit.Owner) || unit.Owner == Owner.Neutral)
        {
            return BattleCheck.Invalid("Only opponent units can execute tactical AI strikes");
        }

        if (unit.Type != UnitType.Air)
        {
            return BattleCheck.Invalid(OrderMessages.OnlyAirStrikes);
        }

        if (!context.Cells.Contains(order.Target))
        {
            return BattleCheck.Invalid("Target not on tactical map");
        }

        if (!context.Cells.Contains(unit.Cell))
        {
            return BattleCheck.Invalid("Air unit not on tactical map");
        }

        if (BaseAirports(context, unit) <= 0)
        {
            return BattleCheck.Invalid(OrderMessages.StrikeBase);
        }

        if (order.TargetType == StrikeTarget.Units)
        {
            return context.Battle.SubUnits.Any(other => other.Cell == order.Target && other.Owner != unit.Owner) ? BattleCheck.Valid : BattleCheck.Invalid(OrderMessages.NoEnemyUnits);
        }

        if (!StaysOnContestedHex(context, order.Target))
        {
            return BattleCheck.Invalid(ContestedHexOnly);
        }

        return Gap(context, order.TargetType) is { } gap ? BattleCheck.Invalid(gap) : BattleCheck.Valid;
    }

    /// <summary>Checks the air strike of a group of units, as a human seat's path does.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>validateTacticalHumanAirStrikeGroup</c>: the target must be in the battle, an infrastructure target on the contested hex, and each unit an air unit of the side, inside the battle, based at an intact airport. The first failure wins and names the unit.</para>
    /// <para>When to use: When a human seat orders a strike.</para>
    /// <para>Expected outcome: A valid check, or the refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="units">The units that strike.</param>
    /// <param name="target">The cell struck.</param>
    /// <param name="targetType">What the strike aims at.</param>
    /// <param name="attacker">The side that strikes.</param>
    public static BattleCheck ValidateGroup(BattleContext context, IEnumerable<SubUnitId> units, AgentWars.Core.Geometry.HexCell target, StrikeTarget targetType, Owner attacker)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(units);
        if (!context.Cells.Contains(target))
        {
            return BattleCheck.Invalid("Target is outside the tactical battle.");
        }

        if (targetType != StrikeTarget.Units && !StaysOnContestedHex(context, target))
        {
            return BattleCheck.Invalid(ContestedHexOnly);
        }

        foreach (SubUnitId id in units)
        {
            string label = BattleLabels.Of(id);
            if (context.Find(id) is not { } unit || unit.Owner != attacker)
            {
                return BattleCheck.Invalid($"{label}: Unit not in tactical battle.");
            }

            if (unit.Type != UnitType.Air)
            {
                return BattleCheck.Invalid($"{label}: Only air units can strike.");
            }

            if (!context.Cells.Contains(unit.Cell))
            {
                return BattleCheck.Invalid($"{label}: Air unit is outside the tactical battle footprint.");
            }

            if (BaseAirports(context, unit) <= 0)
            {
                return BattleCheck.Invalid($"{label}: {OrderMessages.StrikeBase}");
            }

            if (targetType == StrikeTarget.Units)
            {
                if (!context.Battle.SubUnits.Any(other => other.Cell == target && other.Owner != unit.Owner))
                {
                    return BattleCheck.Invalid($"{label}: {OrderMessages.NoEnemyUnits}");
                }

                continue;
            }

            if (Gap(context, targetType) is { } gap)
            {
                return BattleCheck.Invalid($"{label}: {gap}");
            }
        }

        return BattleCheck.Valid;
    }

    /// <summary>Counts the airports of the strategic hex a unit stands in.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads the strategic infrastructure of the unit's parent hex.</para>
    /// <para>When to use: By both checks.</para>
    /// <para>Expected outcome: The number of intact airports of that hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match.</param>
    /// <param name="unit">The air sub-unit.</param>
    internal static int BaseAirports(BattleContext context, SubUnit unit) =>
        context.State.Infrastructure.GetValueOrDefault(context.Map.Profile.Resolutions.StrategicParentCell(unit.Cell)).Airports;

    /// <summary>Gives the refusal for an infrastructure strike on a hex that lacks the target.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the contested hex's infrastructure.</para>
    /// <para>When to use: By both checks, for a strike that is not on units.</para>
    /// <para>Expected outcome: The reference's gap text, or null when the hex has the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match.</param>
    /// <param name="type">What the strike aims at.</param>
    private static string? Gap(BattleContext context, StrikeTarget type)
    {
        Maps.HexInfrastructure counts = context.State.Infrastructure.GetValueOrDefault(context.Battle.Hex);
        return OrderMessages.InfrastructureGap(type, counts.UrbanCells, counts.Airports, counts.Seaports);
    }
}
