using System.Globalization;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Board;

/// <summary>How a unit's strength reads.</summary>
/// <remarks>
/// <para>Purpose: The callout, the unit tip and the Forces tab write hits left the same way.</para>
/// <para>When to use: Wherever a unit's strength is shown.</para>
/// <para>Expected outcome: Null with step losses off, so nothing new shows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrengthText
{
    /// <summary>The hits left out of the hits of the type.</summary>
    /// <remarks>
    /// <para>Purpose: Such as 2/3.</para>
    /// <para>When to use: For a line that always shows strength.</para>
    /// <para>Expected outcome: Null with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="stepsLost">The steps lost.</param>
    public static string? Of(MatchSettings settings, UnitType type, int stepsLost)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.StepLosses
            ? string.Create(CultureInfo.InvariantCulture, $"{UnitStrength.HitsLeft(settings, type, stepsLost)}/{UnitStrength.MaxHits(settings, type)}")
            : null;
    }

    /// <summary>A name with the strength of a damaged unit after it.</summary>
    /// <remarks>
    /// <para>Purpose: A whole unit reads as before.</para>
    /// <para>When to use: For a row that names a unit.</para>
    /// <para>Expected outcome: The name alone for a whole unit or with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The unit's row text.</param>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="stepsLost">The steps lost.</param>
    public static string After(string name, MatchSettings settings, UnitType type, int stepsLost) =>
        stepsLost > 0 && Of(settings, type, stepsLost) is { } strength ? $"{name} {strength}" : name;
}
