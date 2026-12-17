using System.Globalization;

namespace AgentWars.Presentation.Diagnostics;

/// <summary>Shapes the lines of the client's log.</summary>
/// <remarks>
/// <para>Purpose: Puts the time in front of a line and hides the player's home folder, so a log can be sent without a user name in it.</para>
/// <para>When to use: The client's log sink calls it for every line it writes.</para>
/// <para>Expected outcome: A line that starts with the local time and shows the home folder as <see cref="HomeMark"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LogLines
{
    /// <summary>What replaces the player's home folder.</summary>
    public const char HomeMark = '~';

    /// <summary>The shortest home folder that is replaced, so that a root such as <c>/</c> never is.</summary>
    private const int ShortestHome = 3;

    /// <summary>Replaces the home folder in a line.</summary>
    /// <remarks>
    /// <para>Purpose: Both separator forms are replaced, because the engine writes paths with forward slashes. A match counts only at a path boundary, so a longer folder name that starts the same is left alone. It uses no pattern, because a folder name can hold characters that a pattern reads as syntax.</para>
    /// <para>When to use: Before a line is stamped and written.</para>
    /// <para>Expected outcome: The same string when nothing matched, and no replacement for a home that is null, empty or shorter than three characters once its trailing separators are removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The text of the line.</param>
    /// <param name="home">The home folder, or null.</param>
    /// <param name="ignoreCase">True on Windows, where folder names ignore case.</param>
    /// <returns>The line with the home folder replaced.</returns>
    public static string Redact(string line, string? home, bool ignoreCase)
    {
        string trimmed = (home ?? string.Empty).TrimEnd('\\', '/');
        if (trimmed.Length < ShortestHome)
        {
            return line;
        }

        StringComparison comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string result = Replace(line, trimmed, comparison);
        string flipped = trimmed.Contains('\\', StringComparison.Ordinal) ? trimmed.Replace('\\', '/') : trimmed.Replace('/', '\\');
        return string.Equals(flipped, trimmed, StringComparison.Ordinal) ? result : Replace(result, flipped, comparison);
    }

    /// <summary>Writes the time in front of a line.</summary>
    /// <remarks>
    /// <para>Purpose: Every line shows the time of day. The header line gives the date and the offset.</para>
    /// <para>When to use: After the line has been redacted.</para>
    /// <para>Expected outcome: For example <c>09:05:03.007 text</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="time">The local time of the line.</param>
    /// <param name="line">The text of the line.</param>
    /// <returns>The stamped line.</returns>
    public static string Stamp(DateTimeOffset time, string line) =>
        time.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + line;

    /// <summary>Replaces every occurrence of a folder that ends at a path boundary.</summary>
    /// <remarks>
    /// <para>Purpose: The loop behind <see cref="Redact"/> for one separator form.</para>
    /// <para>When to use: Only <see cref="Redact"/> calls it.</para>
    /// <para>Expected outcome: The text with each bounded occurrence replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to search.</param>
    /// <param name="folder">The folder, with no trailing separator.</param>
    /// <param name="comparison">How to compare.</param>
    /// <returns>The text, or the same string when nothing matched.</returns>
    private static string Replace(string text, string folder, StringComparison comparison)
    {
        System.Text.StringBuilder? built = null;
        int copied = 0;
        int index = text.IndexOf(folder, comparison);
        while (index >= 0)
        {
            int end = index + folder.Length;
            if (EndsAtBoundary(text, end))
            {
                built ??= new System.Text.StringBuilder(text.Length);
                built.Append(text, copied, index - copied).Append(HomeMark);
                copied = end;
            }

            index = text.IndexOf(folder, end, comparison);
        }

        if (built is null)
        {
            return text;
        }

        return built.Append(text, copied, text.Length - copied).ToString();
    }

    /// <summary>Tells whether a folder name ends at the given position.</summary>
    /// <remarks>
    /// <para>Purpose: The end of the line, a separator, or a character that cannot continue a name ends a folder.</para>
    /// <para>When to use: Only <see cref="Replace"/> calls it.</para>
    /// <para>Expected outcome: False when a letter, a digit, an underscore, a hyphen or a dot follows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="end">The index just after the folder.</param>
    /// <returns>True at a boundary.</returns>
    private static bool EndsAtBoundary(string text, int end)
    {
        if (end >= text.Length)
        {
            return true;
        }

        char next = text[end];
        return !(char.IsLetterOrDigit(next) || next is '_' or '-' or '.');
    }
}
