using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Board;

/// <summary>Picks the damage mark of a unit.</summary>
/// <remarks>
/// <para>Purpose: The one rule that the stack callout and the unit tip read, so they never disagree.</para>
/// <para>When to use: Wherever a unit's damage is shown as a picture.</para>
/// <para>Expected outcome: A green check for a whole unit. A damaged unit has one cross for one step lost and two for more, yellow while it can take another hit and red when the next hit destroys it. No picture with step losses off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DamageMarks
{
    /// <summary>The mark of a unit of a type that has lost some steps.</summary>
    /// <remarks>
    /// <para>Purpose: The crosses count the steps lost, and their color says what the unit can still take, by <see cref="UnitStrength.HitsLeft(MatchSettings, UnitType, int)"/>.</para>
    /// <para>When to use: For a unit whose steps lost the seat may see.</para>
    /// <para>Expected outcome: <see cref="TipIcon.None"/> with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="stepsLost">The steps lost.</param>
    public static TipIcon Of(MatchSettings settings, UnitType type, int stepsLost)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!settings.StepLosses)
        {
            return TipIcon.None;
        }

        if (stepsLost <= 0)
        {
            return TipIcon.Check;
        }

        bool lastHit = UnitStrength.HitsLeft(settings, type, stepsLost) <= 1;
        if (stepsLost == 1)
        {
            return lastHit ? TipIcon.Blocked : TipIcon.YellowCross;
        }

        return lastHit ? TipIcon.BlockedDouble : TipIcon.YellowCrossDouble;
    }
}
