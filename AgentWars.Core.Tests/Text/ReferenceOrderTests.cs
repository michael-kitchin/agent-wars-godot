using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.Text;

/// <summary>Tests the order of text against what Node 24's <c>localeCompare</c> gives.</summary>
/// <remarks>
/// <para>Purpose: The prompts list names and ids in the order of JavaScript's <c>localeCompare</c>, and a culture comparer of .NET gives another order.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReferenceOrderTests
{
    /// <summary>The texts that the reference's runtime sorted.</summary>
    /// <remarks>
    /// <para>Purpose: Every printable ASCII character alone, and words that differ only by case, accent, punctuation, digits or spaces. Node 24 (ICU 78) sorted them with <c>localeCompare</c>, and no two compare equal.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Unique texts, in the order Node gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Sorted =
    [
        "_", "-", ",", ";", ":", "!", "?", ".", "'", "\"", "(", ")", "[", "]", "{", "}", "@", "*", "/", "\\", "&", "#", "%", "`", "^", "+", "<", "=",
        ">", "|", "~", "$", "0", "1", "10th", "1st", "2", "2nd", "3", "4", "5", "6", "7", "8", "9", "a", "A", "a b", "a-b", "a,b", "a.b", "a(b",
        "ab", "Aelfred", "\u00C6lfred", "air force", "Air Force", "Air-force", "airborne", "Airborne", "Aland", "\u00C5land", "apple", "Apple",
        "APPLE", "apple pie", "Apple pie", "apple_pie", "apple-pie", "apple1", "apple10", "apple2", "applepie", "b", "B", "c", "C", "Ca", "\u00C7a",
        "Cb", "cote", "cot\u00E9", "c\u00F4te", "c\u00F4t\u00E9", "Cote d'Ivoire", "C\u00F4te d'Ivoire", "Curacao", "Cura\u00E7ao", "d", "D", "Da",
        "\u0110\u00E0", "Db", "e", "E", "f", "F", "g", "G", "h", "H", "Ha", "\u0126a", "Hb", "i", "I", "infantry", "Infantry", "INFANTRY", "j", "J",
        "k", "K", "l", "L", "La", "\u0141a", "Lb", "Lodz", "\u0141\u00F3d\u017A", "m", "M", "n", "N", "naive", "Naive", "na\u00EFve", "Na\u00EFve",
        "Nandu", "\u00D1and\u00FA", "naval", "Naval", "Nz", "o", "O", "Oersted", "Oeuvre", "\u0152uvre", "Oezone", "Orsted", "\u00D8rsted", "p", "P",
        "q", "Q", "r", "R", "resume", "Resume", "resum\u00E9", "r\u00E9sume", "r\u00E9sum\u00E9", "R\u00E9sum\u00E9", "s", "S", "Sao Tome",
        "S\u00E3o Tom\u00E9", "seat1", "Seat1", "seat10", "seat2", "Stra\u00DFe", "t", "T", "Ta", "Tb", "\u0166a", "u", "U", "unit", "Unit",
        "\u00FCnit", "\u00DCnit", "Unit 1", "Unit 10", "unit 2", "Unit 2", "v", "V", "w", "W", "west europe", "West Europe", "West-Europe",
        "WestEurope", "x", "X", "x y", "x_y", "x-y", "x\u2013y", "x\u2014y", "x;y", "x:y", "x'y", "x\"y", "x/y", "x\\y", "x&y", "x#y", "x%y", "x+y",
        "x<y", "x=y", "x|y", "x~y", "x$y", "x1y", "xay", "xAy", "x\u00E1y", "x\u00E0y", "x\u0103y", "x\u00E2y", "x\u00E4y", "x\u00E3y", "x\u0101y",
        "y", "Y", "z", "Z", "Zealand", "zebra", "Zebra", "Zoe", "Zo\u00EB", "Zof",
    ];

    /// <summary>Sorting the texts from the back and from a fixed shuffle gives the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: The whole order at once, with every level of the comparison.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sorted list equals the list Node gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOrderOfTheReferenceIsReproduced()
    {
        string[] reversed = [.. Sorted.Reverse()];
        string[] shuffled = [.. Sorted.Select((text, index) => (Text: text, Key: index * 7919 % 227)).OrderBy(pair => pair.Key).Select(pair => pair.Text)];

        Assert.Equal(Sorted, reversed.OrderBy(text => text, ReferenceOrder.Comparer));
        Assert.Equal(Sorted, shuffled.OrderBy(text => text, ReferenceOrder.Comparer));
    }

    /// <summary>The ASCII characters come in the order Node gives.</summary>
    /// <remarks>
    /// <para>Purpose: A space, then punctuation, then digits, then letters with a lower case letter before its capital.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The characters sort into the listed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWholeAsciiOrderMatches()
    {
        const string Expected = " _-,;:!?.'\"()[]{}@*/\\&#%`^+<=>|~$0123456789aAbBcCdDeEfFgGhHiIjJkKlLmMnNoOpPqQrRsStTuUvVwWxXyYzZ";

        string sorted = string.Concat(Expected.Reverse().Select(character => character.ToString()).Order(ReferenceOrder.Comparer));

        Assert.Equal(Expected, sorted);
    }

    /// <summary>Words that differ only in case sort lower case first, and words that differ in letters ignore case.</summary>
    /// <remarks>
    /// <para>Purpose: Letters first, accents second, case last.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CaseIsTheLastLevel()
    {
        Assert.True(ReferenceOrder.Compare("apple", "Apple") < 0);
        Assert.True(ReferenceOrder.Compare("Apple", "apple") > 0);
        Assert.True(ReferenceOrder.Compare("Apple", "apples") < 0);
        Assert.True(ReferenceOrder.Compare("Zebra", "apple") > 0);
        Assert.Equal(0, ReferenceOrder.Compare("apple", "apple"));
    }

    /// <summary>Two names that differ only in an accent sort the plain one first, and a letter outweighs an accent.</summary>
    /// <remarks>
    /// <para>Purpose: The accent is the second level.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAccentSortsAfterThePlainLetter()
    {
        Assert.True(ReferenceOrder.Compare("Cote", "C\u00F4te") < 0);
        Assert.True(ReferenceOrder.Compare("C\u00F4te", "Cota") > 0);
        Assert.True(ReferenceOrder.Compare("\u00E9a", "eb") < 0);
        Assert.True(ReferenceOrder.Compare("Zo\u00EB", "Zof") < 0);
    }
}
