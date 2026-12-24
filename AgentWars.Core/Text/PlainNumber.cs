using System.Globalization;

namespace AgentWars.Core.Text;

/// <summary>Reads a whole number that was typed exactly as it is written back.</summary>
/// <remarks>
/// <para>Purpose: Options that offer a short list of numbers accept plain digits and nothing else, so that two texts never stand for one value.</para>
/// <para>When to use: When a command line, a request or a setting names one of a list of offered numbers.</para>
/// <para>Expected outcome: A number only when it is offered and its own text is the digits that the number writes back to.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlainNumber
{
    /// <summary>Reads a text as one of the offered numbers.</summary>
    /// <remarks>
    /// <para>Purpose: "30" is accepted, while "030", "+30", " 30", "30.0" and "-1" are not.</para>
    /// <para>When to use: After the caller has handled its own keyword, such as <c>unlimited</c> or <c>off</c>.</para>
    /// <para>Expected outcome: True with the number when the digits are plain, the number is offered and the digits equal the number written back in the invariant culture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="isOffered">Tells whether a number is one of the offered ones.</param>
    /// <param name="value">The number when the result is true.</param>
    public static bool TryRead(string text, Func<int, bool> isOffered, out int value)
    {
        ArgumentNullException.ThrowIfNull(isOffered);
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) && isOffered(parsed)
            && string.Equals(text, parsed.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal))
        {
            value = parsed;
            return true;
        }

        value = 0;
        return false;
    }
}
