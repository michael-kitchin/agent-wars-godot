using AgentWars.Core.State;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Board;

/// <summary>Picks the damage mark of a unit.</summary>
/// <remarks>
/// <para>Purpose: The one rule that the stack callout and the unit tip read, so they never disagree.</para>
/// <para>When to use: Wherever a unit's damage is shown as a picture.</para>
/// <para>Expected outcome: A check for a whole unit, a cross for one step lost and two crosses for more, and no picture with step losses off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DamageMarks
{
    /// <summary>The mark of a unit that has lost some steps.</summary>
    /// <remarks>
    /// <para>Purpose: A type's strength already bounds how many steps it can lose, so the type is not asked.</para>
    /// <para>When to use: For a unit whose steps lost the seat may see.</para>
    /// <para>Expected outcome: <see cref="TipIcon.None"/> with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="stepsLost">The steps lost.</param>
    public static TipIcon Of(MatchSettings settings, int stepsLost)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!settings.StepLosses)
        {
            return TipIcon.None;
        }

        return stepsLost switch
        {
            <= 0 => TipIcon.Check,
            1 => TipIcon.Blocked,
            _ => TipIcon.BlockedDouble,
        };
    }
}
