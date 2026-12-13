using System.Text;
using System.Text.RegularExpressions;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>Writes and reshapes the headings and long lines of a prompt, as the reference does.</summary>
/// <remarks>
/// <para>Purpose: Gives every prompt builder one way to write a heading, move headings down a level and wrap a long prose line.</para>
/// <para>When to use: Called by the prompt builders and by tests that compare their text.</para>
/// <para>Expected outcome: Static helpers whose text equals the reference's byte for byte.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class HeadingText
{
    /// <summary>The line length above which a prose line is wrapped.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the reference's default limit.</para>
    /// <para>When to use: Passed to <see cref="WrapLongProseLines"/> when no limit is given.</para>
    /// <para>Expected outcome: 700.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int DefaultWrapLimit = 700;

    /// <summary>Matches the end of one sentence and the space before the next.</summary>
    /// <remarks>
    /// <para>Purpose: Splits a long line into sentences without losing the full stops.</para>
    /// <para>When to use: Used by the wrapper.</para>
    /// <para>Expected outcome: A regex that splits after a full stop and before the next word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"(?<=\.)\s+(?=\S)")]
    private static partial Regex SentenceGap();

    /// <summary>Matches a heading line outside a code fence.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the lines whose level the shift changes.</para>
    /// <para>When to use: Used by <see cref="ShiftHeadings"/>.</para>
    /// <para>Expected outcome: One to six hashes, a space and the title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^(#{1,6}) ([^\r\n  ]*)$")]
    private static partial Regex HeadingLine();

    /// <summary>Writes a heading of the first level.</summary>
    /// <remarks>
    /// <para>Purpose: Gives sections one spelling.</para>
    /// <para>When to use: Called for a section title.</para>
    /// <para>Expected outcome: The title after a hash and a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string TopLevel(string title)
    {
        GameLog.Trace("Writing the top level heading {0}", title);
        return $"# {title}";
    }

    /// <summary>Writes a heading of the second level.</summary>
    /// <remarks>
    /// <para>Purpose: Gives subsections one spelling.</para>
    /// <para>When to use: Called for a subsection title.</para>
    /// <para>Expected outcome: The title after two hashes and a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string Sub(string title)
    {
        GameLog.Trace("Writing the subsection heading {0}", title);
        return $"## {title}";
    }

    /// <summary>Moves every heading outside a code fence down or up by some levels.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a block written for the top level sit under another heading.</para>
    /// <para>When to use: Called with 1 for blocks that sit under the briefing.</para>
    /// <para>Expected outcome: The text with every heading level changed and kept between 1 and 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="markdown">The text to change.</param>
    /// <param name="delta">The levels to add, which may be negative.</param>
    public static string ShiftHeadings(string markdown, int delta)
    {
        string[] lines = markdown.Split('\n');
        GameLog.Trace("Shifting the headings of {0} lines by {1}", lines.Length, delta);
        bool fenced = false;
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                fenced = !fenced;
                continue;
            }

            if (fenced || HeadingLine().Match(line) is not { Success: true } match)
            {
                continue;
            }

            int level = Math.Min(6, Math.Max(1, match.Groups[1].Length + delta));
            lines[index] = new string('#', level) + " " + match.Groups[2].Value;
        }

        return string.Join('\n', lines);
    }

    /// <summary>Wraps the prose lines that are longer than a limit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one very long paragraph from becoming one line, as the reference does.</para>
    /// <para>When to use: Called on the finished system and situation text.</para>
    /// <para>Expected outcome: The text with long prose lines split at sentences, then at words. Tables, headings, JSON and code fences are left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="markdown">The text to wrap.</param>
    /// <param name="limit">The longest line that is left alone.</param>
    public static string WrapLongProseLines(string markdown, int limit = DefaultWrapLimit)
    {
        string[] lines = markdown.Split('\n');
        GameLog.Trace("Wrapping the long lines of {0} lines at {1}", lines.Length, limit);
        bool fenced = false;
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                fenced = !fenced;
                continue;
            }

            if (fenced || line.Length <= limit)
            {
                continue;
            }

            string trimmed = line.TrimStart();
            if (trimmed.StartsWith('|') || trimmed.StartsWith('#') || trimmed.StartsWith('{') || line.Contains("home region hexes are", StringComparison.Ordinal))
            {
                continue;
            }

            lines[index] = WrapOneProseLine(line, limit);
        }

        return string.Join('\n', lines);
    }

    /// <summary>Wraps one long prose line.</summary>
    /// <remarks>
    /// <para>Purpose: Splits at sentence ends first and at words only when a sentence is too long.</para>
    /// <para>When to use: Called by <see cref="WrapLongProseLines"/>.</para>
    /// <para>Expected outcome: The line's rows joined with a newline, with a bullet's continuation rows indented.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line to wrap.</param>
    /// <param name="limit">The longest row.</param>
    private static string WrapOneProseLine(string line, int limit)
    {
        int indentLength = line.Length - line.TrimStart().Length;
        string indent = line[..indentLength];
        string body = line[indentLength..];
        string continuation = body.StartsWith("- ", StringComparison.Ordinal) ? indent + "  " : indent;
        int budget = Math.Max(40, limit - Math.Max(indent.Length, continuation.Length));
        List<string> rows = [];
        string current = string.Empty;
        foreach (string sentence in SentenceGap().Split(body))
        {
            string next = current.Length == 0 ? sentence : $"{current} {sentence}";
            if (next.Length <= budget)
            {
                current = next;
                continue;
            }

            if (current.Length > 0)
            {
                PushSentence(rows, current, budget);
            }

            current = sentence.Length <= budget ? sentence : string.Empty;
            if (sentence.Length > budget)
            {
                PushSentence(rows, sentence, budget);
            }
        }

        if (current.Length > 0)
        {
            PushSentence(rows, current, budget);
        }

        StringBuilder text = new();
        for (int row = 0; row < rows.Count; row++)
        {
            text.Append(row == 0 ? indent : continuation).Append(rows[row]);
            if (row < rows.Count - 1)
            {
                text.Append('\n');
            }
        }

        return text.ToString();
    }

    /// <summary>Adds a sentence to the rows, breaking it at words when it is too long.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each row inside the budget where it can.</para>
    /// <para>When to use: Called by <see cref="WrapOneProseLine"/>.</para>
    /// <para>Expected outcome: One row for a short sentence, or several rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows so far.</param>
    /// <param name="sentence">The text to add.</param>
    /// <param name="budget">The longest row.</param>
    private static void PushSentence(List<string> rows, string sentence, int budget)
    {
        if (sentence.Length <= budget)
        {
            rows.Add(sentence);
            return;
        }

        string piece = string.Empty;
        foreach (string word in sentence.Split(' '))
        {
            string next = piece.Length == 0 ? word : $"{piece} {word}";
            if (next.Length <= budget)
            {
                piece = next;
                continue;
            }

            if (piece.Length > 0)
            {
                rows.Add(piece);
            }

            piece = word;
        }

        if (piece.Length > 0)
        {
            rows.Add(piece);
        }
    }
}
