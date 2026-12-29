using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace AgentWars.Core.Tests.Support;

/// <summary>One phrase of Electron's prompt text and the phrase that replaces it.</summary>
/// <remarks>
/// <para>Purpose: Names a sentence that changed on purpose, so a test can translate Electron's text and still compare everything else.</para>
/// <para>When to use: In <see cref="CorrectedPrompt.Phrases"/>, or in a test of the translation.</para>
/// <para>Expected outcome: A value with a compiled, culture-invariant pattern. An exact phrase is escaped, and a pattern keeps what its groups capture.</para>
/// <para>Exceptions: An argument exception for an empty phrase.</para>
/// </remarks>
/// <param name="Name">A short name, used to count how often the phrase was used.</param>
/// <param name="Pattern">The compiled pattern, anchored on the words around any number.</param>
/// <param name="Replacement">The replacement, which may refer to captured groups as <c>$1</c>.</param>
internal sealed record Phrase(string Name, Regex Pattern, string Replacement)
{
    /// <summary>Makes a phrase that matches one exact text.</summary>
    /// <remarks>
    /// <para>Purpose: Most changed sentences hold no number.</para>
    /// <para>When to use: To list a sentence.</para>
    /// <para>Expected outcome: A phrase that replaces every exact occurrence.</para>
    /// <para>Exceptions: An argument exception for empty text.</para>
    /// </remarks>
    /// <param name="electron">Electron's text.</param>
    /// <param name="corrected">The corrected text.</param>
    public static Phrase Exact(string electron, string corrected)
    {
        ArgumentException.ThrowIfNullOrEmpty(electron);
        ArgumentNullException.ThrowIfNull(corrected);
        return new Phrase(electron, new Regex(Regex.Escape(electron), RegexOptions.CultureInvariant | RegexOptions.Compiled), corrected.Replace("$", "$$", StringComparison.Ordinal));
    }

    /// <summary>Makes a phrase from a pattern with captured groups.</summary>
    /// <remarks>
    /// <para>Purpose: A phrase that holds a number or a singular and a plural noun keeps what it captured.</para>
    /// <para>When to use: For the risk cell and the posture lines.</para>
    /// <para>Expected outcome: A phrase that replaces every match, with <c>$1</c> and so on kept.</para>
    /// <para>Exceptions: An argument exception for an empty pattern.</para>
    /// </remarks>
    /// <param name="name">A short name.</param>
    /// <param name="pattern">The regular expression, anchored on the words around the number.</param>
    /// <param name="replacement">The replacement text.</param>
    public static Phrase Matching(string name, string pattern, string replacement)
    {
        ArgumentException.ThrowIfNullOrEmpty(pattern);
        return new Phrase(name, new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.Compiled), replacement);
    }
}

/// <summary>Translates Electron's prompt text into the corrected text and cuts out the parts that differ on purpose.</summary>
/// <remarks>
/// <para>Purpose: Where a prompt changes on purpose, a test translates Electron's text, or removes the one section or the rows of one table that change, and compares the rest in full. No consultation is skipped, so an unrelated change in the same prompt still fails.</para>
/// <para>When to use: In the parity tests of prompts, briefings and option tables.</para>
/// <para>Expected outcome: Pure functions on text with <c>\n</c> line endings, compared ordinally.</para>
/// <para>Exceptions: An invalid operation exception when a section or table is missing, or found more than once.</para>
/// </remarks>
internal static class CorrectedPrompt
{
    /// <summary>The phrases that changed on purpose. Each phase that changes a text adds its phrases here.</summary>
    /// <remarks>
    /// <para>Purpose: One fixed list, so the translation is the same in every test.</para>
    /// <para>When to use: By <see cref="Translate(string)"/>.</para>
    /// <para>Expected outcome: A list in the order the phrases are applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<Phrase> Phrases { get; } =
    [
        Phrase.Matching("risk cell", @"(\d+) enemy (units?) within 2 hexes;", "$1 enemy $2 in sight within 2 hexes;"),
        Phrase.Exact("times the enemy units within", "times the enemy units in sight within"),
        Phrase.Exact("onto a city that holds no enemy unit.", "onto a city that holds no enemy unit in sight."),
        Phrase.Exact("an undefended row, or a lightly held one when your posture allows it", "a row with no enemy unit in sight, or with very few when your posture allows it"),
        Phrase.Matching("blitz posture", @"launches against an objective with (\d+) defender\.", "launches against an objective with $1 defender in sight."),
        Phrase.Exact("launches only against undefended objectives.", "launches only against objectives with no defender in sight."),
        Phrase.Exact("include at least one set_build_queue this turn.", "include at least one set_build_queue this turn. Always send \"productionOrders\", as [] only when no queue should change."),
        Phrase.Exact("Optional top-level air actions: ", "Top-level air actions: "),
        Phrase.Exact("Optional top-level missile launches: ", "Top-level missile launches: "),
        Phrase.Exact("airDrops[] entries use { \"unitId\" or \"unitIds\", \"destination\": \"<hex code>\" }.", "airDrops[] entries use { \"unitId\" or \"unitIds\", \"destination\": \"<hex code>\" }. Always send \"airStrikes\", as [] only when no air unit should strike. Always send \"ferryOrders\", as [] only when no air unit should ferry. Always send \"airDrops\", as [] only when no air unit should drop its infantry."),
        Phrase.Exact("each missile launches once and is spent.", "each missile launches once and is spent. Always send \"missileLaunches\", as [] only when no missile should launch."),
        Phrase.Exact("Optional \"agreementDecisions\": for", "\"agreementDecisions\": for"),
        Phrase.Exact("Omit the array to record nothing.", "Always send \"agreementDecisions\", as [] only when you record no decision."),
    ];

    /// <summary>The unit types, as the Available Unit Types cell names them.</summary>
    private static readonly HashSet<string> UnitItems = new(StringComparer.Ordinal) { "infantry", "armor", "naval", "air", "missile" };

    /// <summary>Translates Electron's text with the fixed list.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Before comparing Electron's text with the port's.</para>
    /// <para>Expected outcome: The text with every phrase replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">Electron's text.</param>
    public static string Translate(string text) => BuildingColumn(Apply(text, Phrases).Text);

    /// <summary>Writes the port's Building cell into each row of the reference's table of controlled hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference wrote "yes" for every hex that was not paused. The port writes "idle" for a hex with nothing queued, or only a type at its cap, that can build something, as the production attention line counts it, and "no" for a hex with nothing queued that can build nothing.</para>
    /// <para>When to use: By <see cref="Translate"/>.</para>
    /// <para>Expected outcome: The text with the Building cell of each such row changed, and every other line unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">Electron's text.</param>
    public static string BuildingColumn(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string[] lines = text.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            if (!line.StartsWith("| ", StringComparison.Ordinal) || !line.EndsWith(" | yes |", StringComparison.Ordinal))
            {
                continue;
            }

            string[] cells = [.. line[2..^2].Split(" | ").Select(cell => cell.Trim())];
            if (cells.Length != 9)
            {
                continue;
            }

            bool empty = cells[7] == "—";
            bool blocked = cells[7].EndsWith("(blocked: at cap)", StringComparison.Ordinal);
            if (!empty && !blocked)
            {
                continue;
            }

            string[] items = cells[6] == "—" ? [] : cells[6].Split(", ");
            bool buildable = items.Any(item => UnitItems.Contains(item) || item == "credits" || (item == "fortification" && cells[3] == "yes"));
            string building = buildable ? "idle" : empty ? "no" : "yes";
            lines[index] = line[..^" yes |".Length] + $" {building} |";
        }

        return string.Join('\n', lines);
    }

    /// <summary>Translates a text with a list of phrases and counts the uses of each.</summary>
    /// <remarks>
    /// <para>Purpose: A test asserts over all matches that every phrase was used where the compared messages can hold it.</para>
    /// <para>When to use: By <see cref="Translate(string)"/> and by tests of the translation.</para>
    /// <para>Expected outcome: The text and, for each phrase name, the number of replacements. A phrase that is missing has the count 0.</para>
    /// <para>Exceptions: An argument null exception for a null argument.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="phrases">The phrases, applied in order.</param>
    public static (string Text, ImmutableSortedDictionary<string, int> Uses) Apply(string text, IEnumerable<Phrase> phrases)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(phrases);
        ImmutableSortedDictionary<string, int>.Builder uses = ImmutableSortedDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);
        foreach (Phrase phrase in phrases)
        {
            int count = 0;
            text = phrase.Pattern.Replace(text, match =>
            {
                count++;
                return match.Result(phrase.Replacement);
            });
            uses[phrase.Name] = uses.GetValueOrDefault(phrase.Name) + count;
        }

        return (text, uses.ToImmutable());
    }

    /// <summary>Removes one <c>##</c> or <c>###</c> section.</summary>
    /// <remarks>
    /// <para>Purpose: A prompt that lost a whole section on purpose is compared without it.</para>
    /// <para>When to use: For the four prompts that no longer hold the Fortifications rule.</para>
    /// <para>Expected outcome: The text without the heading line and everything up to the next heading of the same or a higher level, or to the end.</para>
    /// <para>Exceptions: An invalid operation exception when the heading is not on a line of its own exactly once.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="heading">The whole heading line, such as <c>## Fortifications</c>.</param>
    public static string WithoutSection(string text, string heading)
    {
        List<string> lines = [.. SplitLines(text)];
        int start = HeadingIndex(lines, heading);
        int level = Level(heading);
        int end = start + 1;
        while (end < lines.Count && !(Level(lines[end]) is > 0 and var next && next <= level))
        {
            end++;
        }

        lines.RemoveRange(start, end - start);
        return string.Join('\n', lines);
    }

    /// <summary>Splits the rows of the table under a heading from the rest of the text.</summary>
    /// <remarks>
    /// <para>Purpose: A table whose rows change on purpose is compared apart. The header, its separator and the text around the table stay in the first part.</para>
    /// <para>When to use: For the Operation Options table of the consultations that the plan lists.</para>
    /// <para>Expected outcome: The text without the rows, and the rows in order. A table with no rows gives an empty list.</para>
    /// <para>Exceptions: An invalid operation exception when the heading is not found exactly once or has no table before the next heading.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="heading">The whole heading line.</param>
    public static (string Without, ImmutableArray<string> Rows) SplitTable(string text, string heading)
    {
        List<string> lines = [.. SplitLines(text)];
        int start = HeadingIndex(lines, heading);
        int level = Level(heading);
        int first = -1;
        for (int index = start + 1; index < lines.Count && !(Level(lines[index]) is > 0 and var next && next <= level); index++)
        {
            if (lines[index].StartsWith('|'))
            {
                first = index;
                break;
            }
        }

        if (first < 0)
        {
            throw new InvalidOperationException($"No table under {heading}.");
        }

        int rowsStart = Math.Min(first + 2, lines.Count);
        int rowsEnd = rowsStart;
        while (rowsEnd < lines.Count && lines[rowsEnd].StartsWith('|'))
        {
            rowsEnd++;
        }

        ImmutableArray<string> rows = [.. lines.Skip(rowsStart).Take(rowsEnd - rowsStart)];
        lines.RemoveRange(rowsStart, rowsEnd - rowsStart);
        return (string.Join('\n', lines), rows);
    }

    /// <summary>Replaces the rows of the table under a heading.</summary>
    /// <remarks>
    /// <para>Purpose: A test that has checked that the rows of Electron's table differ on purpose puts the port's rows in its copy, so the rest of the comparison is unchanged.</para>
    /// <para>When to use: After <see cref="SplitTable"/> showed that the rows differ.</para>
    /// <para>Expected outcome: The text with the new rows in place of the old.</para>
    /// <para>Exceptions: An invalid operation exception when the heading or its table is missing.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="heading">The whole heading line.</param>
    /// <param name="rows">The new rows.</param>
    public static string ReplaceRows(string text, string heading, IEnumerable<string> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        (string without, ImmutableArray<string> old) = SplitTable(text, heading);
        List<string> lines = [.. without.Split('\n')];
        int start = lines.IndexOf(heading);
        int header = lines.FindIndex(start + 1, line => line.StartsWith('|'));
        lines.InsertRange(Math.Min(header + 2, lines.Count), rows);
        return string.Join('\n', lines);
    }

    private static string[] SplitLines(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Split('\n');
    }

    private static int HeadingIndex(List<string> lines, string heading)
    {
        ArgumentException.ThrowIfNullOrEmpty(heading);
        int[] found = [.. lines.Select((line, index) => (line, index)).Where(pair => string.Equals(pair.line, heading, StringComparison.Ordinal)).Select(pair => pair.index)];
        return found.Length == 1 ? found[0] : throw new InvalidOperationException($"The heading {heading} was found {found.Length} times, not once.");
    }

    private static int Level(string line)
    {
        int count = 0;
        while (count < line.Length && line[count] == '#')
        {
            count++;
        }

        return count > 0 && count < line.Length && line[count] == ' ' ? count : 0;
    }
}
