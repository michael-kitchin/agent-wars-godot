namespace AgentWars.Core.Tests.Support;

/// <summary>Describes where two texts first differ.</summary>
/// <remarks>
/// <para>Purpose: A prompt or a golden text is too long to read in a failure message, so a test reports only the first line that differs.</para>
/// <para>When to use: When a test compares a written text with an exported one and wants a readable failure.</para>
/// <para>Expected outcome: The nearest section heading, the line and column of the first difference, and both lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TextDifference
{
    /// <summary>Finds the first line where two texts differ.</summary>
    /// <remarks>
    /// <para>Purpose: Points at the difference without printing both texts.</para>
    /// <para>When to use: In the failure message of a text comparison.</para>
    /// <para>Expected outcome: A sentence with the section, the line, the column and both lines, or null when the texts are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The recorded or exported text.</param>
    /// <param name="got">The text the port wrote.</param>
    /// <param name="cut">The length at which each reported line is cut.</param>
    public static string? First(string wanted, string got, int cut = 300)
    {
        string[] left = wanted.Split('\n');
        string[] right = got.Split('\n');
        for (int line = 0; line < Math.Max(left.Length, right.Length); line++)
        {
            string a = line < left.Length ? left[line] : "<end>";
            string b = line < right.Length ? right[line] : "<end>";
            if (string.Equals(a, b, StringComparison.Ordinal))
            {
                continue;
            }

            int column = 0;
            while (column < a.Length && column < b.Length && a[column] == b[column])
            {
                column++;
            }

            string section = left.Take(line + 1).Reverse().FirstOrDefault(text => text.StartsWith('#')) ?? "(start)";
            return $"section {section}, line {line + 1}, column {column + 1}: wanted [{Cut(a, cut)}] got [{Cut(b, cut)}]";
        }

        return null;
    }

    /// <summary>Shortens a long line.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a failure message short.</para>
    /// <para>When to use: By <see cref="First"/>.</para>
    /// <para>Expected outcome: The line, cut with three dots when it is longer than the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="cut">The limit.</param>
    private static string Cut(string line, int cut) => line.Length <= cut ? line : line[..cut] + "...";
}
