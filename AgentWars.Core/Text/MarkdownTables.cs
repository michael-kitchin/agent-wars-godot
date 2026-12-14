using System.Globalization;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Text;

/// <summary>Writes the markdown pieces that briefings use: headings and pipe tables.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>promptTableHelpers.ts</c> and <c>briefing/briefingMarkdown.ts</c>. A cell with no text shows an em dash, a pipe in a cell is escaped, and a line break in a cell becomes a space.</para>
/// <para>When to use: Wherever a prompt or a tool answer holds a table or a heading.</para>
/// <para>Expected outcome: The same lines as the reference, joined with <c>\n</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MarkdownTables
{
    /// <summary>The text of a cell that has none.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>PROMPT_EMPTY_CELL</c>, an em dash.</para>
    /// <para>When to use: In a table row that needs the same mark outside a cell.</para>
    /// <para>Expected outcome: One character, U+2014.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string EmptyCell = "—";

    /// <summary>Makes a cell safe for a table.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>sanitizePromptTableCell</c>.</para>
    /// <para>When to use: For each cell, by <see cref="Lines"/>, and for a cell that is written on its own.</para>
    /// <para>Expected outcome: An em dash for null or empty text, otherwise the text with <c>|</c> as <c>\|</c> and a line break as a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell, a string, a number or null. A number is written like <c>String(number)</c>.</param>
    public static string Cell(object? cell)
    {
        string text = cell switch
        {
            null => string.Empty,
            double number => ReferenceNumbers.ToText(number),
            float number => ReferenceNumbers.ToText(number),
            IFormattable value => value.ToString(null, CultureInfo.InvariantCulture),
            _ => cell.ToString() ?? string.Empty,
        };
        return text.Length == 0 ? EmptyCell : text.Replace("|", "\\|", StringComparison.Ordinal).Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ');
    }

    /// <summary>Writes a table as lines.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildPromptTableLines</c>: the header, a row of <c>---</c>, then the rows, or the empty row when there are none.</para>
    /// <para>When to use: For every table of a briefing.</para>
    /// <para>Expected outcome: The lines, each as <c>| a | b |</c>. With no rows and no empty row, the header and the divider only.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the headers or the rows are null.</para>
    /// </remarks>
    /// <param name="headers">The column headers.</param>
    /// <param name="rows">The rows.</param>
    /// <param name="emptyRow">The row to show when there are no rows, or null for none.</param>
    public static IReadOnlyList<string> Lines(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows, IReadOnlyList<object?>? emptyRow = null)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);
        GameLog.Trace("Writing a table of {0} rows", rows.Count);
        List<string> lines = [Row(headers), Row(headers.Select(_ => (object?)"---").ToList())];
        if (rows.Count > 0)
        {
            lines.AddRange(rows.Select(Row));
        }
        else if (emptyRow is not null)
        {
            lines.Add(Row(emptyRow));
        }

        return lines;
    }

    /// <summary>Writes a first level heading.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>markdownHeading1</c>.</para>
    /// <para>When to use: At the start of a briefing.</para>
    /// <para>Expected outcome: <c># title</c> and a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title.</param>
    public static string Heading1(string title) => $"# {title}\n\n";

    /// <summary>Writes a second level heading.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>markdownHeading2</c>, which starts with a blank line so that sections can follow each other.</para>
    /// <para>When to use: For each section of a briefing.</para>
    /// <para>Expected outcome: A blank line, <c>## title</c> and a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title.</param>
    public static string Heading2(string title) => $"\n\n## {title}\n\n";

    /// <summary>Writes one row.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>formatRow</c>.</para>
    /// <para>When to use: By <see cref="Lines"/>.</para>
    /// <para>Expected outcome: The cells between pipes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells.</param>
    private static string Row(IReadOnlyList<object?> cells) => $"| {string.Join(" | ", cells.Select(Cell))} |";
}
