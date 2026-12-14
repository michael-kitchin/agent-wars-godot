using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Prompts;

/// <summary>Writes the tech bonus rule of a prompt.</summary>
/// <remarks>
/// <para>Purpose: States what an Advanced unit gains, using the urban minimum of the loaded map.</para>
/// <para>When to use: Called by <see cref="GameRuleText.BuildRulesSections"/>.</para>
/// <para>Expected outcome: Static text that equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TechRuleText
{
    /// <summary>Writes the tech bonus rule.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat which units gain from tech and how much.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: Null when the tech bonus is off, and otherwise one paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The loaded map's rules.</param>
    /// <param name="level">The tech bonus level.</param>
    public static string? Build(MapRules rules, BonusLevel level)
    {
        GameLog.Trace("Writing the tech bonus rule for level {0}", level);
        if (level == BonusLevel.Off)
        {
            return null;
        }

        string birth = $"An Advanced unit, born in a hex with at least {rules.AdvancedMinUrbanCells} urban cells,";
        return level == BonusLevel.High
            ? $"Tech bonus is on. {birth} adds 2 to its attack and 2 to its defense. A Basic unit adds nothing. Casualty order still uses printed defense."
            : $"Tech bonus is on. {birth} adds 2 to its attack. A Basic unit adds nothing. The tech bonus does not change defense. Casualty order still uses printed defense.";
    }
}
