namespace AgentWars.Core.Briefings.Units;

/// <summary>The orderless units that can take a mission this turn.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OrderlessActionNeededSets</c> with the air-strike set that <c>collectOrderlessMissionContext</c> returns beside it, and the rules of <c>briefingOrderlessMission.ts</c> that read them.</para>
/// <para>When to use: Built only when standing orders are on, so its existence means they are, and read by the status table and the attention flags.</para>
/// <para>Expected outcome: An immutable value of three sets of unit IDs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SuggestedUnitIds">The units that have a suggested destination.</param>
/// <param name="OneStepMoveUnitIds">The units with a one-step move row in the options table.</param>
/// <param name="AirStrikeUnitIds">The units with an air-strike row in the options table.</param>
public sealed record OrderlessAction(IReadOnlySet<string> SuggestedUnitIds, IReadOnlySet<string> OneStepMoveUnitIds, IReadOnlySet<string> AirStrikeUnitIds)
{
    /// <summary>Reports whether an orderless unit can take a mission.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>missionActionNeeded</c> for the strategic map: a unit with no standing order and a suggestion, a legal attack or a one-step move row can take one.</para>
    /// <para>When to use: By the status table and the mission count.</para>
    /// <para>Expected outcome: True when the unit can.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessment">The unit's assessment.</param>
    public bool MissionNeeded(UnitAssessment assessment)
    {
        ArgumentNullException.ThrowIfNull(assessment);
        return assessment.Order is null
            && (SuggestedUnitIds.Contains(assessment.UnitId) || UnitRules.HasLegalAttackThisTurn(assessment) || OneStepMoveUnitIds.Contains(assessment.UnitId));
    }

    /// <summary>Counts the units that can take a mission.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>orderlessMissionCount</c>; units held by an operation are skipped.</para>
    /// <para>When to use: By the attention flags.</para>
    /// <para>Expected outcome: The number of units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessments">The assessments.</param>
    /// <param name="held">The units held by an operation.</param>
    public int MissionCount(IEnumerable<UnitAssessment> assessments, IReadOnlySet<string> held) =>
        assessments.Count(assessment => !held.Contains(assessment.UnitId) && MissionNeeded(assessment));

    /// <summary>Writes the attention line for the units that can take a mission.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>orderlessMissionAttentionText</c>.</para>
    /// <para>When to use: By the attention flags.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The number of units.</param>
    public static string AttentionText(int count) =>
        $"{count} unit(s) have no standing order and can take a mission this turn. Assign the Suggested Destination when that cell names one, and copy a Best Options move or strike when the table lists that unit.";
}
