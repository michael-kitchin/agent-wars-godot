namespace AgentWars.Core.Text;

/// <summary>Joins parts into the lists that sentences use.</summary>
/// <remarks>
/// <para>Purpose: Model prompts, reports and screens all write "A, B, and C" or "A, B and C", and each used to carry its own copy of the join.</para>
/// <para>When to use: Wherever a sentence names several things.</para>
/// <para>Expected outcome: The same text that each of the copies wrote.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
/// </remarks>
public static class ProseList
{
    /// <summary>The words for a hex whose code is not known.</summary>
    private const string UnidentifiedHex = "an unidentified hex";

    /// <summary>Joins parts with a serial comma.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>joinWithSerialComma</c>.</para>
    /// <para>When to use: For lists in a sentence that the reference words with a serial comma.</para>
    /// <para>Expected outcome: "A", "A and B" or "A, B, and C", and an empty text for no parts.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the list is null.</para>
    /// </remarks>
    /// <param name="parts">The parts.</param>
    public static string WithSerialComma(IEnumerable<string> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        string[] list = [.. parts];
        return list.Length <= 1 ? string.Concat(list) : list.Length == 2 ? $"{list[0]} and {list[1]}" : $"{string.Join(", ", list[..^1])}, and {list[^1]}";
    }

    /// <summary>Joins parts with "and" before the last and no serial comma.</summary>
    /// <remarks>
    /// <para>Purpose: One list style for the screens.</para>
    /// <para>When to use: For lists in text that a person reads on screen.</para>
    /// <para>Expected outcome: "A", "A and B" or "A, B and C", and an empty text for no parts.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the list is null.</para>
    /// </remarks>
    /// <param name="parts">The parts.</param>
    public static string WithAnd(IEnumerable<string> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        string[] list = [.. parts];
        return list.Length <= 1 ? string.Concat(list) : $"{string.Join(", ", list[..^1])} and {list[^1]}";
    }

    /// <summary>Lists hex codes for a sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatTurnReportHexList</c>: known codes once each in code-unit order, then "an unidentified hex" when any is unknown.</para>
    /// <para>When to use: In strike, fortification and paused-production sentences.</para>
    /// <para>Expected outcome: The codes joined with <see cref="WithSerialComma"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the list is null.</para>
    /// </remarks>
    /// <param name="codes">The codes, with null or blank for an unknown hex.</param>
    public static string Hexes(IEnumerable<string?> codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        SortedSet<string> known = new(StringComparer.Ordinal);
        bool unknown = false;
        foreach (string? code in codes)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                unknown = true;
            }
            else
            {
                known.Add(code.Trim());
            }
        }

        List<string> parts = [.. known];
        if (unknown)
        {
            parts.Add(UnidentifiedHex);
        }

        return WithSerialComma(parts);
    }
}
