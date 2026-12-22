using System.Globalization;

namespace AgentWars.Core.Tests.Support;

/// <summary>One difference from the reference that a corrected bug explains.</summary>
/// <remarks>
/// <para>Purpose: Pairs the text of a difference with the bug that causes it, so that the list names why each case differs.</para>
/// <para>When to use: In the expected list of <see cref="NamedDifferences.Check"/>.</para>
/// <para>Expected outcome: A value that compares by its two texts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Bug">A short description of the corrected bug, such as "a defender that a strike just destroyed keeps its weather tags".</param>
/// <param name="Text">The whole text of the difference, holding both values, such as "port 12, reference 9".</param>
internal sealed record NamedDifference(string Bug, string Text);

/// <summary>Checks the differences that a parity test found against the list of those that a fix explains.</summary>
/// <remarks>
/// <para>Purpose: Lets a parity test accept the cases that differ on purpose and nothing else, so that a real regression can't hide among them.</para>
/// <para>When to use: In a parity test where the old behavior can't be given to the corrected code as an input.</para>
/// <para>Expected outcome: Silence when the found texts and the expected texts are the same multiset. Otherwise one failure that names what is unexplained and what no longer differs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NamedDifferences
{
    private const int ListLimit = 20;

    /// <summary>Compares the found texts with the expected list, in both directions.</summary>
    /// <remarks>
    /// <para>Purpose: Fails when a found difference is not listed and when a listed difference was not found. The same text twice differs from once.</para>
    /// <para>When to use: At the end of a parity test, with every difference it collected.</para>
    /// <para>Expected outcome: Returns when both are the same multiset, compared ordinally.</para>
    /// <para>Exceptions: <see cref="Xunit.Sdk.XunitException"/> naming the differences, at most 20 of each kind, whole.</para>
    /// </remarks>
    public static void Check(IReadOnlyCollection<string> found, params IReadOnlyList<NamedDifference> expected)
    {
        ArgumentNullException.ThrowIfNull(found);
        ArgumentNullException.ThrowIfNull(expected);
        Dictionary<string, int> remaining = new(StringComparer.Ordinal);
        foreach (NamedDifference listed in expected)
        {
            remaining[listed.Text] = remaining.GetValueOrDefault(listed.Text) + 1;
        }

        List<string> unexplained = [];
        foreach (string text in found)
        {
            if (remaining.TryGetValue(text, out int count) && count > 0)
            {
                remaining[text] = count - 1;
            }
            else
            {
                unexplained.Add(text);
            }
        }

        List<string> gone = [];
        foreach (NamedDifference listed in expected)
        {
            if (remaining.TryGetValue(listed.Text, out int count) && count > 0)
            {
                remaining[listed.Text] = count - 1;
                gone.Add($"{listed.Text} ({listed.Bug})");
            }
        }

        if (unexplained.Count == 0 && gone.Count == 0)
        {
            return;
        }

        List<string> lines = [];
        AddSection(lines, "Not explained by any corrected bug", unexplained);
        AddSection(lines, "No longer differs", gone);
        Assert.Fail(string.Join("\n", lines));
    }

    private static void AddSection(List<string> lines, string title, List<string> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        lines.Add(string.Create(CultureInfo.InvariantCulture, $"{title}: {items.Count} in all."));
        foreach (string item in items.Take(ListLimit))
        {
            lines.Add($"{title}: {item}");
        }
    }
}
