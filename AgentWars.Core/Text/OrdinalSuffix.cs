namespace AgentWars.Core.Text;

/// <summary>Gives the English suffix of an ordinal number.</summary>
/// <remarks>
/// <para>Purpose: Days, places and side names all write 1st, 2nd, 3rd and 4th, and each used to carry its own copy of the rule.</para>
/// <para>When to use: After a number that a caller has already formatted in its own way.</para>
/// <para>Expected outcome: "st", "nd", "rd" or "th".</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrdinalSuffix
{
    /// <summary>Gives the suffix of a number.</summary>
    /// <remarks>
    /// <para>Purpose: 11, 12 and 13 take "th", and so do 111 to 113. Otherwise the last digit decides.</para>
    /// <para>When to use: Next to the digits of a day or a place.</para>
    /// <para>Expected outcome: The suffix alone, from the absolute value of the number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The number.</param>
    public static string Of(int number)
    {
        long magnitude = Math.Abs((long)number);
        return magnitude % 100 is >= 11 and <= 13 ? "th" : (magnitude % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
    }
}
