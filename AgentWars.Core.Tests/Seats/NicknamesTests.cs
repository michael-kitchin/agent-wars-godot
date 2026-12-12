using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Seats;

/// <summary>Tests nickname cleaning and the short side names.</summary>
/// <remarks>
/// <para>Purpose: Guards this behavior: tests nickname cleaning and the short side names.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The assertions hold.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NicknamesTests
{
    /// <summary>A normal name is trimmed and cut to 16 code points.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a normal name is trimmed and cut to 16 code points.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NormalizeTrimsAndCaps()
    {
        Assert.Equal("Scout", Nicknames.Normalize("  Scout  "));
        Assert.Equal(16, Nicknames.MaxLength);
        Assert.Equal("ABCDEFGHIJKLMNOP", Nicknames.Normalize("ABCDEFGHIJKLMNOPQRST"));
        Assert.Equal("a b", Nicknames.Normalize("a    b"));
    }

    /// <summary>A letter outside the basic plane counts as one code point.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a letter outside the basic plane counts as one code point.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NormalizeCountsCodePointsAndKeepsLettersOutsideTheBasicPlane()
    {
        string wide = "\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7\U00020BB7";
        Assert.Equal(wide[..32], Nicknames.Normalize(wide));
    }

    /// <summary>Characters that break the update text are removed.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: characters that break the update text are removed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NormalizeDropsDisallowedCharacters()
    {
        Assert.Equal("Ab", Nicknames.Normalize("A<b"));
        Assert.Equal("AB", Nicknames.Normalize("A&B"));
        Assert.Equal("AB", Nicknames.Normalize("A\"B"));
        Assert.Equal("AB", Nicknames.Normalize("A,B"));
        Assert.Equal("AB", Nicknames.Normalize("A\nB"));
        Assert.Equal("AB", Nicknames.Normalize("A\tB"));
        Assert.Equal("W. Turkey", Nicknames.Normalize("W. Turkey"));
        Assert.Equal("Seven seas open", Nicknames.Normalize("Seven seas (open ocean)"));
        Assert.Equal("O'Brien", Nicknames.Normalize("O'Brien"));
        Assert.Equal("O\u2019Brien-Smith", Nicknames.Normalize("O\u2019Brien-Smith"));
    }

    /// <summary>The words the update text already uses are refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: the words the update text already uses are refused.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NormalizeRefusesReservedWords()
    {
        foreach (string text in new[] { "you", "YOUR", "Neutral", "we lost 1", "they took 2", "A and B" })
        {
            Assert.Equal(string.Empty, Nicknames.Normalize(text));
        }

        Assert.Equal("Andes", Nicknames.Normalize("Andes"));
        Assert.Equal(string.Empty, Nicknames.Normalize(null));
    }

    /// <summary>An AI seat keeps a custom name and stores nothing for the short home name.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: an AI seat keeps a custom name and stores nothing for the short home name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ForAiSeatLeavesTheShortHomeNameUnset()
    {
        Assert.Equal("Grok", Nicknames.ForAiSeat("Grok", "Central African Republic"));
        Assert.Null(Nicknames.ForAiSeat("C. African Republic", "Central African Republic"));
        Assert.Null(Nicknames.ForAiSeat("Seven seas (open ocean)", "Seven seas (open ocean)"));
        Assert.Null(Nicknames.ForAiSeat("you", "Western Turkey"));
        Assert.Null(Nicknames.ForAiSeat(null, "Western Turkey"));
    }

    /// <summary>A name is cut at its first separator and its compass word is shortened.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a name is cut at its first separator and its compass word is shortened.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShortNameCutsAtTheFirstSeparator()
    {
        Assert.Equal("W. Turkey", ShortSideName.Of("Western Turkey"));
        Assert.Equal("E. Turkey", ShortSideName.Of("Eastern Turkey & Caucasus"));
        Assert.Equal("Levant", ShortSideName.Of("Levant & Cyprus"));
        Assert.Equal("S. Asia", ShortSideName.Of("Southern Asia"));
        Assert.Equal("Iraq", ShortSideName.Of("Iraq & Kuwait"));
        Assert.Equal("S. America", ShortSideName.Of("South America"));
        Assert.Equal("W. Europe", ShortSideName.Of("Western Europe"));
        Assert.Equal("C. America", ShortSideName.Of("Central America"));
        Assert.Equal("Iraq", ShortSideName.Of("Iraq"));
    }

    /// <summary>A name that is only single letters after the cut gets a letter form.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a name that is only single letters after the cut gets a letter form.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShortNameUsesALetterFormWhenTheCutNameIsOnlyLetters()
    {
        (string Name, string Short)[] forms =
        [
            ("South & east China, Taiwan", "SECT"), ("Southern & eastern Germany, Austria, Switzerland", "SEGAS"),
            ("Northern & western Iran", "NWI"), ("Southern & eastern Iran", "SEI"),
            ("North & East India, Bangladesh, Nepal, Bhutan", "NEIBNB"), ("Central & western Mexico", "CWM"),
            ("Central & northwestern Russia", "CNWR"), ("Central & northern Brazil, Paraguay", "CNBP"),
            ("Central & western Cameroon", "CWC"), ("Northern & eastern Nigeria", "NEN"),
            ("Northern & western DR Congo, Congo", "NWDRCC"), ("Western & central Algeria", "WCA"),
        ];
        foreach ((string name, string expected) in forms)
        {
            Assert.Equal(expected, ShortSideName.Of(name));
            Assert.Equal(expected, ShortSideName.Of($"{name} ({expected})"));
        }

        Assert.Equal("East", ShortSideName.Of("East"));
        Assert.Equal("Northwestern Italy", ShortSideName.Of("Northwestern Italy"));
        Assert.Equal("NE Mexico", ShortSideName.Of("NE Mexico & the Bajio"));
        Assert.Equal("S. France", ShortSideName.Of("Southern France"));
        Assert.Equal("TVTNZ", ShortSideName.Of("Tasman (Victoria, Tasmania, NZ)"));
        Assert.Equal("TVTNZ", ShortSideName.Of("Tasman (Victoria, Tasmania, NZ) (TVTNZ)"));
        Assert.Equal("Q (alpha, beta)", ShortSideName.Of("Q (alpha, beta)"));
        Assert.Equal(string.Empty, ShortSideName.Of(string.Empty));
    }

    /// <summary>The home key drops a trailing abbreviation.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: the home key drops a trailing abbreviation.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HomeKeyDropsATrailingAbbreviation()
    {
        Assert.Equal("Northern & western Iran", ShortSideName.HomeKey("  Northern & western Iran (NWI) "));
        Assert.Equal("Iraq (A)", ShortSideName.HomeKey("Iraq (A)"));
    }
}
