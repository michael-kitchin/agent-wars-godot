using System.Globalization;
using System.Text;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Text;

/// <summary>Sorts text the way JavaScript's <c>localeCompare</c> does in Node 24.</summary>
/// <remarks>
/// <para>Purpose: The reference sorts names, ids and phrases with <c>a.localeCompare(b)</c>, which follows the root collation of ICU. Rows of a prompt must come in the same order on every machine, so the order is written out here and no <see cref="CultureInfo"/> comparer is used. Spaces and punctuation come first, in the order ``_-,;:!?.'"()[]{}@*/\&amp;#%`^+&lt;=&gt;|~$``, then digits, then letters. The whole text is compared by letters with case and accents ignored, then by accent, then by case with lower case first.</para>
/// <para>When to use: In every <c>OrderBy</c> or sort of text that the reference sorts with <c>localeCompare</c>. Sorts with no comparer in the reference are ordinal and use <see cref="StringComparer.Ordinal"/>.</para>
/// <para>Expected outcome: The sign of the result matches Node's for ASCII text, for Latin letters with accents and for the common ligatures and barred letters. Other characters sort by code point after the known ones, which is not ICU's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReferenceOrder
{
    /// <summary>The punctuation and symbols that ICU knows, in its order.</summary>
    /// <remarks>
    /// <para>Purpose: The order of these characters was read from Node 24's own sort.</para>
    /// <para>When to use: By <see cref="PrimaryOf"/>.</para>
    /// <para>Expected outcome: Unique characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Symbols = "\t\n \u00A0_-\u2013\u2014,;:!?.\u2026\u00B7'\u2019\"\u201C()[]{}\u00A7\u00B6@*/\\&#%`^\u00B0\u00A9\u2192+\u00D7<=>|~$\u00A3\u20AC";

    /// <summary>How far apart primary weights lie.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves room between known characters for the code points of unknown ones.</para>
    /// <para>When to use: By <see cref="PrimaryOf"/>.</para>
    /// <para>Expected outcome: Larger than the largest code point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const long Band = 0x200000;

    /// <summary>The combining marks of the first Unicode block, in the order ICU sorts them.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which accent sorts first when two words differ only by accent.</para>
    /// <para>When to use: By <see cref="SecondaryOf"/>.</para>
    /// <para>Expected outcome: Code points, from the first to the last in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly int[] MarkOrder = [.. "34f 332 313 343 314 301 341 300 340 306 302 30c 30a 342 308 344 30b 303 307 338 327 328 304 30d 30e 312 315 31a 33d 33e 33f 346 34a 34b 34c 350 351 352 357 35b 35d 35e 316 317 318 319 31c 31d 31e 31f 320 329 32a 32b 32c 32f 333 33a 33b 33c 347 348 349 34d 34e 353 354 355 356 359 35a 35c 35f 362 336 337 335 305 309 30f 310 311 31b 321 322 323 324 325 326 32d 32e 330 331 334 339 345 358 360 361 363 368 369 364 36a 365 36b 366 36c 36d 367 36e 36f"
        .Split(' ').Select(code => int.Parse(code, NumberStyles.HexNumber, CultureInfo.InvariantCulture))];

    /// <summary>Letters that do not split into a letter and a mark, with what they sort as.</summary>
    /// <remarks>
    /// <para>Purpose: ICU sorts a barred letter as its plain letter with a mark, and a ligature as two letters. The sharp s sorts as two letters here, so it compares equal to them, which ICU does not.</para>
    /// <para>When to use: By <see cref="Elements"/>.</para>
    /// <para>Expected outcome: The letters and marks that a character stands for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<char, string> Replacements = new()
    {
        ['\u00F8'] = "o\u0338", ['\u00D8'] = "O\u0338", ['\u0111'] = "d\u0335", ['\u0110'] = "D\u0335",
        ['\u0127'] = "h\u0335", ['\u0126'] = "H\u0335", ['\u0142'] = "l\u0337", ['\u0141'] = "L\u0337",
        ['\u00E6'] = "ae", ['\u00C6'] = "AE",
        ['\u0153'] = "oe", ['\u0152'] = "OE", ['\u00DF'] = "ss",
    };

    /// <summary>The comparer.</summary>
    /// <remarks>
    /// <para>Purpose: One shared comparer for every sort that follows <c>localeCompare</c>.</para>
    /// <para>When to use: As the comparer of <c>OrderBy</c>, <c>ThenBy</c> and <c>Order</c>, which are stable like JavaScript's sort.</para>
    /// <para>Expected outcome: Negative when the first text sorts first, zero when the two are equal and positive otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IComparer<string> Comparer { get; } = new LocaleComparer();

    /// <summary>Compares two texts.</summary>
    /// <remarks>
    /// <para>Purpose: The same call as <c>a.localeCompare(b)</c>, which gives the sign of the order.</para>
    /// <para>When to use: Where a single comparison reads better than a comparer.</para>
    /// <para>Expected outcome: Negative, zero or positive.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when a text is null.</para>
    /// </remarks>
    /// <param name="left">The first text.</param>
    /// <param name="right">The second text.</param>
    public static int Compare(string left, string right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        GameLog.Trace("Comparing texts of {0} and {1} characters", left.Length, right.Length);
        (long Primary, int Secondary, int Tertiary)[] first = Elements(left);
        (long Primary, int Secondary, int Tertiary)[] second = Elements(right);
        int result = CompareLevel(first.Where(element => element.Primary != 0).Select(element => (long)element.Primary), second.Where(element => element.Primary != 0).Select(element => (long)element.Primary));
        result = result != 0 ? result : CompareLevel(first.Select(element => (long)element.Secondary), second.Select(element => (long)element.Secondary));
        return result != 0 ? result : CompareLevel(first.Select(element => (long)element.Tertiary), second.Select(element => (long)element.Tertiary));
    }

    /// <summary>Compares two sequences of weights, a shorter one first when it is a prefix.</summary>
    /// <remarks>
    /// <para>Purpose: One level of the comparison.</para>
    /// <para>When to use: By <see cref="Compare"/>.</para>
    /// <para>Expected outcome: Negative, zero or positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The weights of the first text.</param>
    /// <param name="right">The weights of the second text.</param>
    private static int CompareLevel(IEnumerable<long> left, IEnumerable<long> right)
    {
        using IEnumerator<long> a = left.GetEnumerator();
        using IEnumerator<long> b = right.GetEnumerator();
        while (true)
        {
            bool hasA = a.MoveNext();
            bool hasB = b.MoveNext();
            if (!hasA || !hasB)
            {
                return hasA ? 1 : hasB ? -1 : 0;
            }

            if (a.Current != b.Current)
            {
                return a.Current < b.Current ? -1 : 1;
            }
        }
    }

    /// <summary>Splits a text into its collation elements.</summary>
    /// <remarks>
    /// <para>Purpose: A letter is one element. An accent is an element of its own, with no letter weight. A ligature is two elements.</para>
    /// <para>When to use: By <see cref="Compare"/>.</para>
    /// <para>Expected outcome: The primary weight (zero for an accent), the secondary weight (zero for a letter) and the tertiary weight (one for a capital) of each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static (long Primary, int Secondary, int Tertiary)[] Elements(string text)
    {
        List<(long Primary, int Secondary, int Tertiary)> elements = [];
        foreach (char character in text.Normalize(NormalizationForm.FormD))
        {
            foreach (char part in Replacements.TryGetValue(character, out string? replacement) ? replacement : character.ToString())
            {
                if (CharUnicodeInfo.GetUnicodeCategory(part) == UnicodeCategory.NonSpacingMark)
                {
                    elements.Add((0, SecondaryOf(part), 0));
                }
                else
                {
                    elements.Add((PrimaryOf(part), 0, char.IsUpper(part) ? 1 : 0));
                }
            }
        }

        return [.. elements];
    }

    /// <summary>Gives the letter weight of a character.</summary>
    /// <remarks>
    /// <para>Purpose: Spaces and punctuation come first, then symbols that are not listed, then digits, then letters.</para>
    /// <para>When to use: By <see cref="Elements"/>.</para>
    /// <para>Expected outcome: A positive weight, equal for a letter and its capital.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="character">The character.</param>
    private static long PrimaryOf(char character)
    {
        int known = Symbols.IndexOf(character, StringComparison.Ordinal);
        if (known >= 0)
        {
            return (known + 1) * Band;
        }

        long afterSymbols = (Symbols.Length + 1) * Band;
        return character switch
        {
            >= '0' and <= '9' => afterSymbols + Band + (character - '0'),
            >= 'a' and <= 'z' => afterSymbols + (2 * Band) + ((character - 'a') * 16),
            >= 'A' and <= 'Z' => afterSymbols + (2 * Band) + ((character - 'A') * 16),
            '\u0167' or '\u0166' => afterSymbols + (2 * Band) + (('t' - 'a') * 16) + 8,
            _ when char.IsLetter(character) => afterSymbols + (3 * Band) + char.ToLowerInvariant(character),
            _ => afterSymbols + character,
        };
    }

    /// <summary>Gives the weight of an accent.</summary>
    /// <remarks>
    /// <para>Purpose: Letters have the same weight, which is below every accent, so a word with no accent comes first.</para>
    /// <para>When to use: By <see cref="Elements"/>.</para>
    /// <para>Expected outcome: A positive weight for an accent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mark">The combining mark.</param>
    private static int SecondaryOf(char mark)
    {
        int place = Array.IndexOf(MarkOrder, (int)mark);
        return place >= 0 ? place + 1 : MarkOrder.Length + 1 + mark;
    }

    /// <summary>Compares text in the order of <see cref="ReferenceOrder"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a sort take the order as a comparer.</para>
    /// <para>When to use: Through <see cref="Comparer"/>.</para>
    /// <para>Expected outcome: The result of <see cref="Compare"/>, with a missing text first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class LocaleComparer : IComparer<string>
    {
        /// <summary>Compares two texts.</summary>
        /// <remarks>
        /// <para>Purpose: The comparer's one method.</para>
        /// <para>When to use: By sorts.</para>
        /// <para>Expected outcome: Negative, zero or positive.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="x">The first text.</param>
        /// <param name="y">The second text.</param>
        public int Compare(string? x, string? y) => x is null || y is null ? (x is null ? 0 : 1) - (y is null ? 0 : 1) : ReferenceOrder.Compare(x, y);
    }
}
