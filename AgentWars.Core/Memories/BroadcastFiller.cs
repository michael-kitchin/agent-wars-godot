namespace AgentWars.Core.Memories;

/// <summary>Recognizes a broadcast that says nothing.</summary>
/// <remarks>
/// <para>Purpose: Every orders reply must carry a broadcast, and some models fill the field with a dummy word such as "placeholder". Shown as it is, it reads like a fault of the game, and the commander then sees it among its own recent broadcasts and repeats it.</para>
/// <para>When to use: On a broadcast from a reply, and on one read from a match file that was written before replies were checked.</para>
/// <para>Expected outcome: Only a whole text that is filler is recognized. A sentence that contains such a word is a broadcast.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BroadcastFiller
{
    /// <summary>The words that are filler when they are the whole text.</summary>
    private static readonly HashSet<string> Words = new(StringComparer.OrdinalIgnoreCase)
    {
        "placeholder", "broadcast", "propaganda", "string", "none", "null", "n/a", "tbd", "todo",
    };

    /// <summary>The marks that models put around a dummy word, or write in place of one.</summary>
    private static readonly char[] Marks = [' ', '.', '…', '-', '–', '—', '_', '*', '"', '\'', '<', '>', '[', ']', '(', ')', '{', '}'];

    /// <summary>Tells whether a text is filler and not a broadcast.</summary>
    /// <remarks>
    /// <para>Purpose: The one rule that the reply reader and the match file share.</para>
    /// <para>When to use: On the whole text of a broadcast.</para>
    /// <para>Expected outcome: True for a text that is empty, only marks, one basic Latin letter or digit, or one of the dummy words, whatever its case and the marks around it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static bool IsFiller(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string bare = text.Trim(Marks);
        return bare.Length == 0 || (bare.Length == 1 && char.IsAsciiLetterOrDigit(bare[0])) || Words.Contains(bare);
    }
}
