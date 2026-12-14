namespace AgentWars.Core.Replies;

/// <summary>The rule that the last of two rows for one unit counts.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>dedupeByUnitKeepLast</c> and <c>unitIdsWhoseEarlierRowsWereDiscarded</c>. The port's own order rules keep the first row, and they stay as they are for other seats.</para>
/// <para>When to use: On each kind of row a model wrote.</para>
/// <para>Expected outcome: The rows with the last of each unit kept, in the order they were written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReplyDuplicates
{
    /// <summary>Keeps the last row of each unit.</summary>
    /// <remarks>
    /// <para>Purpose: A model that repeats a unit means its last word.</para>
    /// <para>When to use: Before the rows are checked.</para>
    /// <para>Expected outcome: One row for each unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="rows">The rows as written.</param>
    /// <param name="unit">Gives the unit of a row.</param>
    public static List<T> KeepLast<T>(IReadOnlyList<T> rows, Func<T, string> unit)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        List<T> kept = [];
        for (int index = rows.Count - 1; index >= 0; index--)
        {
            if (seen.Add(unit(rows[index])))
            {
                kept.Add(rows[index]);
            }
        }

        kept.Reverse();
        return kept;
    }

    /// <summary>Lists the units of the rows that lose to a later one.</summary>
    /// <remarks>
    /// <para>Purpose: Each lost row gets one reason, so a unit written three times is listed twice.</para>
    /// <para>When to use: Before the rows are checked.</para>
    /// <para>Expected outcome: The unit of each discarded row, in the order written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="rows">The rows as written.</param>
    /// <param name="unit">Gives the unit of a row.</param>
    public static List<string> Discarded<T>(IReadOnlyList<T> rows, Func<T, string> unit)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        List<string> discarded = [];
        for (int index = rows.Count - 1; index >= 0; index--)
        {
            string text = unit(rows[index]);
            if (!seen.Add(text))
            {
                discarded.Add(text);
            }
        }

        discarded.Reverse();
        return discarded;
    }
}
