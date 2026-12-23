using System.Globalization;

namespace AgentWars.Core.Text;

/// <summary>Writes a count with its singular or plural noun.</summary>
/// <remarks>
/// <para>Purpose: "1 hex" and "3 hexes" were written by a ternary at about forty places, in prompts and on screens.</para>
/// <para>When to use: Wherever a sentence counts things.</para>
/// <para>Expected outcome: The singular for a count of exactly one, and the plural for every other count, zero included.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class Counted
{
    /// <summary>Picks the singular or the plural word for a count.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller that formats the number itself still share the rule.</para>
    /// <para>When to use: When the number is written apart from the word.</para>
    /// <para>Expected outcome: The singular for one, the plural otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The count.</param>
    /// <param name="singular">The word for one.</param>
    /// <param name="plural">The word for any other count.</param>
    public static string Word(int count, string singular, string plural) => count == 1 ? singular : plural;

    /// <summary>Writes a count and its word.</summary>
    /// <remarks>
    /// <para>Purpose: "1 hit" or "2 hits", with the digits in the invariant culture.</para>
    /// <para>When to use: In sentences that count things.</para>
    /// <para>Expected outcome: The count, a space and the word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The count.</param>
    /// <param name="singular">The word for one.</param>
    /// <param name="plural">The word for any other count.</param>
    public static string Of(int count, string singular, string plural) =>
        $"{count.ToString(CultureInfo.InvariantCulture)} {Word(count, singular, plural)}";
}
