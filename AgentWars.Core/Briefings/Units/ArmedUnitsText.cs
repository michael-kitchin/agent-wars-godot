namespace AgentWars.Core.Briefings.Units;

/// <summary>Writes the attention line for units that have a legal attack.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingArmedUnits.ts</c>. Armor and naval units whose only attack is a melee in their own hex are told not to order a ranged attack.</para>
/// <para>When to use: By the attention flags.</para>
/// <para>Expected outcome: One sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ArmedUnitsText
{
    /// <summary>Reports whether an armor or naval unit can only fight in its own hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isSameHexContactOnly</c> for the strategic map.</para>
    /// <para>When to use: By <see cref="Bullet"/>.</para>
    /// <para>Expected outcome: True for an armor or naval unit whose legal attacks are all melee.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessment">The unit's assessment, or null.</param>
    public static bool IsSameHexContactOnly(UnitAssessment? assessment) =>
        assessment is { Type: "armor" or "naval" } && assessment.AttackTypes.Count > 0 && assessment.AttackTypes.All(type => type == "melee");

    /// <summary>Writes the sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the units to shoot with, the units already in contact and how many more were left out.</para>
    /// <para>When to use: By the attention flags, once.</para>
    /// <para>Expected outcome: The sentence, ending in a full stop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="listedIds">The listed unit IDs.</param>
    /// <param name="overflow">How many more units have a legal attack.</param>
    /// <param name="assessmentsById">The assessments by unit ID.</param>
    /// <param name="hasAirShooter">Whether a listed unit is an air unit.</param>
    /// <param name="battle">Whether the sentence is for a tactical battle, where no unit is held to melee in contact and the period is a beat.</param>
    public static string Bullet(IReadOnlyList<string> listedIds, int overflow, IReadOnlyDictionary<string, UnitAssessment> assessmentsById, bool hasAirShooter, bool battle = false)
    {
        ArgumentNullException.ThrowIfNull(listedIds);
        ArgumentNullException.ThrowIfNull(assessmentsById);
        List<string> shot = [];
        List<string> contact = [];
        foreach (string id in listedIds)
        {
            (!battle && IsSameHexContactOnly(assessmentsById.GetValueOrDefault(id)) ? contact : shot).Add(id);
        }

        int count = listedIds.Count + overflow;
        string overflowText = overflow > 0 ? $", and {overflow} more marked Action needed = yes" : string.Empty;
        string kinds = hasAirShooter ? "a Best Options ranged or air-strike row" : "a Best Options ranged row";
        List<string> clauses = [];
        if (shot.Count > 0)
        {
            clauses.Add($"copy {kinds} for each and do not invent a target: {string.Join(", ", shot)}");
        }

        if (contact.Count > 0)
        {
            clauses.Add($"do not order a ranged_attack for {string.Join(", ", contact)}, they are already in contact, and melee resolves if they stay");
        }

        return $"{count} unit(s) have a legal attack this {(battle ? "beat" : "turn")} — {string.Join("; ", clauses)}{overflowText}.";
    }
}
