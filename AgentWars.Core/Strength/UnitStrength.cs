using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Strength;

/// <summary>How many hits a unit takes.</summary>
/// <remarks>
/// <para>Purpose: The only place the hit counts of the step losses option appear, so that combat, battles, prompts and the client agree.</para>
/// <para>When to use: Whenever a rule or a text needs a unit's hits, its hits left or whether it is damaged.</para>
/// <para>Expected outcome: With the option off every unit takes one hit, which is the game without the option.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitStrength
{
    /// <summary>The hits that destroy a whole unit of a type.</summary>
    /// <remarks>
    /// <para>Purpose: Gives infantry and air two hits, armor and naval three, and a missile one.</para>
    /// <para>When to use: For the strength of a type, such as in a rules text or an assumed enemy.</para>
    /// <para>Expected outcome: 1 for every type when step losses are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    public static int MaxHits(MatchSettings settings, UnitType type)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!settings.StepLosses)
        {
            return 1;
        }

        return type switch
        {
            UnitType.Armor or UnitType.Naval => 3,
            UnitType.Infantry or UnitType.Air => 2,
            _ => 1,
        };
    }

    /// <summary>The hits that a unit can still take, the last of which destroys it.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MaxHits"/> less the steps lost.</para>
    /// <para>When to use: To choose who takes a hit and whether a hit destroys.</para>
    /// <para>Expected outcome: At least 1, because a unit that exists has not been destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="unit">The unit.</param>
    public static int HitsLeft(MatchSettings settings, MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return Math.Max(1, MaxHits(settings, unit.Type) - unit.StepsLost);
    }

    /// <summary>Whether a unit has lost a step.</summary>
    /// <remarks>
    /// <para>Purpose: Names the test for repair, marks and reports.</para>
    /// <para>When to use: Before repairing a unit or showing its strength.</para>
    /// <para>Expected outcome: True when the unit has a step to regain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public static bool IsDamaged(MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.StepsLost > 0;
    }
}
