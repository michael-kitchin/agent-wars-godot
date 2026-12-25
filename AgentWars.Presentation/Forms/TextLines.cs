using System.Text;

namespace AgentWars.Presentation.Forms;

/// <summary>Breaks text into lines of a given width.</summary>
/// <remarks>
/// <para>Purpose: A form measures a value as one line, so a long value that must wrap is broken into lines before it is shown, and the form sees its real width and height.</para>
/// <para>When to use: For a long value in a form, such as a credit on the About tab.</para>
/// <para>Expected outcome: The words in their order, with a line break wherever the next word would pass the width.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TextLines
{
    /// <summary>Breaks text at the spaces between words so that no line is wider than the width.</summary>
    /// <remarks>
    /// <para>Purpose: A greedy wrap: each line takes words while they fit.</para>
    /// <para>When to use: Before a long value is shown in a form.</para>
    /// <para>Expected outcome: The text with <c>\n</c> between its lines. A word wider than the width is a line of its own. Runs of spaces between words become one.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the text or the measure is null, and <see cref="ArgumentOutOfRangeException"/> when the width is not positive.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="width">The widest a line may be.</param>
    /// <param name="measure">Gives the width of a line of text.</param>
    /// <returns>The text broken into lines.</returns>
    public static string Break(string text, float width, Func<string, float> measure)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        var lines = new StringBuilder();
        string line = string.Empty;
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string longer = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && measure(longer) > width)
            {
                lines.Append(line).Append('\n');
                line = word;
            }
            else
            {
                line = longer;
            }
        }

        return lines.Append(line).ToString();
    }
}
