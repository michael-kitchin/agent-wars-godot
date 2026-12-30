using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Board;

/// <summary>Says how cracked a unit is.</summary>
/// <remarks>
/// <para>Purpose: One rule for the map.</para>
/// <para>When to use: When a board is made.</para>
/// <para>Expected outcome: None for a whole unit and with step losses off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CrackLevels
{
    /// <summary>The crack level of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Heavy when the next hit destroys it.</para>
    /// <para>When to use: When a board is made.</para>
    /// <para>Expected outcome: The level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="stepsLost">The steps lost.</param>
    public static CrackLevel Of(MatchSettings settings, UnitType type, int stepsLost)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return !settings.StepLosses || stepsLost <= 0
            ? CrackLevel.None
            : UnitStrength.HitsLeft(settings, type, stepsLost) <= 1 ? CrackLevel.Heavy : CrackLevel.Light;
    }
}
