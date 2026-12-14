using System.Text.Json.Nodes;

namespace AgentWars.Core.Briefings.Units;

/// <summary>The rules that say which units need the commander's action this turn.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingUnitRules.ts</c>. The status table, the narrative and the attention flags all ask the same questions of an assessment.</para>
/// <para>When to use: By the briefing sections.</para>
/// <para>Expected outcome: Pure functions of an assessment.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitRules
{
    /// <summary>The statuses of a standing order that ask for a decision.</summary>
    public static readonly IReadOnlySet<string> WarningStatuses = new HashSet<string>(StringComparer.Ordinal) { "blocked", "target_lost", "target_out_of_range", "target_destroyed", "arrived", "contact" };

    /// <summary>The type name of a missile.</summary>
    private const string Missile = "missile";

    /// <summary>Reports whether any threat is critical or moderate.</summary>
    /// <remarks>
    /// <para>Purpose: Low threats do not ask for action.</para>
    /// <para>When to use: By the rules below and the flags.</para>
    /// <para>Expected outcome: True for a critical or moderate threat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessment">The unit's assessment.</param>
    public static bool HasActionableThreat(UnitAssessment assessment) =>
        assessment.Severities.Any(severity => severity is "critical" or "moderate");

    /// <summary>Reports whether the unit has a legal attack this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Any attack type other than none counts.</para>
    /// <para>When to use: By the rules below and the flags.</para>
    /// <para>Expected outcome: True when canAttackThisTurn lists one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessment">The unit's assessment.</param>
    public static bool HasLegalAttackThisTurn(UnitAssessment assessment) => assessment.AttackTypes.Count > 0;

    /// <summary>Reports whether the unit can reach its nearest enemy this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Air units need melee range. Others count a grid distance within the stamped movement budget, then the estimated turns, then melee range.</para>
    /// <para>When to use: By the rules below and the flags.</para>
    /// <para>Expected outcome: True when the unit can close.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessment">The unit's assessment.</param>
    /// <param name="useGridHopBudget">True on the strategic map, where the grid distance is compared with the budget.</param>
    public static bool CanCloseThisTurn(UnitAssessment assessment, bool useGridHopBudget)
    {
        JsonObject? nearest = assessment.NearestEnemy;
        if (nearest is null)
        {
            return false;
        }

        bool melee = nearest["inMeleeRange"] is JsonValue { } flag && flag.GetValueKind() == System.Text.Json.JsonValueKind.True;
        if (assessment.Type == "air")
        {
            return melee;
        }

        if (useGridHopBudget && UnitAssessment.Number(nearest, "gridDistance") is { } grid and < 900)
        {
            double budget = UnitAssessment.Number(assessment.Unit, "movementBudget") ?? 1;
            if (budget > 0 && grid <= budget)
            {
                return true;
            }
        }

        return UnitAssessment.Number(nearest, "estimatedTurnsToReach") is { } turns ? turns <= 1 : melee;
    }

    /// <summary>Reports whether an air unit has an air-strike row in the options table.</summary>
    /// <remarks>
    /// <para>Purpose: A listed strike needs an order even with no enemy in range.</para>
    /// <para>When to use: By the rules below and the flags.</para>
    /// <para>Expected outcome: True for an air unit whose ID is in the set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessment">The unit's assessment.</param>
    /// <param name="airStrikeRowUnitIds">The units with an air-strike row.</param>
    public static bool HasListedAirStrike(UnitAssessment assessment, IReadOnlySet<string> airStrikeRowUnitIds) =>
        assessment.Type == "air" && airStrikeRowUnitIds.Contains(assessment.UnitId);

    /// <summary>Reports whether the unit needs the commander's action this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>needsAction</c>: a missile never does, a legal attack or listed strike always does, and the rest depends on threats and standing orders.</para>
    /// <para>When to use: By the status table, the narrative and the flags.</para>
    /// <para>Expected outcome: True when the unit needs action.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessment">The unit's assessment.</param>
    /// <param name="standingOrdersActive">Whether standing orders are on.</param>
    /// <param name="useGridHopBudget">True on the strategic map.</param>
    /// <param name="airStrikeRowUnitIds">The units with an air-strike row.</param>
    public static bool NeedsAction(UnitAssessment assessment, bool standingOrdersActive, bool useGridHopBudget, IReadOnlySet<string> airStrikeRowUnitIds)
    {
        if (assessment.Type == Missile)
        {
            return false;
        }

        if (HasLegalAttackThisTurn(assessment) || HasListedAirStrike(assessment, airStrikeRowUnitIds))
        {
            return true;
        }

        bool actionable = HasActionableThreat(assessment);
        if ((CanCloseThisTurn(assessment, useGridHopBudget) || StandingMarchReceding.Recedes(assessment)) && actionable)
        {
            return true;
        }

        if (!standingOrdersActive)
        {
            return actionable;
        }

        JsonObject? order = assessment.Order;
        return order is null ? actionable : UnitAssessment.Text(order, "status") is { } status && WarningStatuses.Contains(status);
    }
}
