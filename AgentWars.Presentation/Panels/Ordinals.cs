using System.Globalization;

namespace AgentWars.Presentation.Panels;

/// <summary>Writes a place as an English ordinal.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatPlaceOrdinal</c> of the reference, for "You placed 2nd of 4.".</para>
/// <para>When to use: By the knocked-out dialog.</para>
/// <para>Expected outcome: "1st", "2nd", "3rd", "4th", "11th", "12th", "13th", "21st".</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class Ordinals
{
    /// <summary>Writes an ordinal.</summary>
    /// <remarks>
    /// <para>Purpose: Numbers ending in 11, 12 or 13 take "th".</para>
    /// <para>When to use: When a place is shown.</para>
    /// <para>Expected outcome: The number with its suffix.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The place, from 1.</param>
    public static string Of(int number)
    {
        int lastTwo = Math.Abs(number) % 100;
        string suffix = lastTwo is >= 11 and <= 13
            ? "th"
            : (Math.Abs(number) % 10) switch
            {
                1 => "st",
                2 => "nd",
                3 => "rd",
                _ => "th",
            };
        return string.Create(CultureInfo.InvariantCulture, $"{number}{suffix}");
    }
}
