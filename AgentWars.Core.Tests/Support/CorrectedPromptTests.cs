namespace AgentWars.Core.Tests.Support;

/// <summary>Tests the translation of Electron's prompt text and the cutting of sections and tables.</summary>
/// <remarks>
/// <para>Purpose: Proves that the helpers change only what a test names and report every other difference.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Phrases translate with their numbers kept, a missing phrase counts zero, a section or table that is not there once fails, and a changed character outside the cut part still shows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CorrectedPromptTests
{
    private const string Prompt = "intro\n\n## Fortifications\nline a\nline b\n\n## Next\nbody\n\n### Options\ntext\n| Hex | Risk |\n|---|---|\n| A | 1 enemy unit within 2 hexes; x |\n| B | 3 enemy units within 2 hexes; y |\n\n## Last\nend";

    /// <summary>A pattern keeps the number and the noun's form, and other sentences are left alone.</summary>
    /// <remarks>
    /// <para>Purpose: The risk cell translation must not touch another sentence with the same words.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both forms are translated, a sentence without the semicolon is not, and the uses are counted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APatternKeepsItsNumberAndLeavesOtherSentencesAlone()
    {
        Phrase risk = Phrase.Matching("risk", @"(\d+) enemy (units?) within 2 hexes;", "$1 enemy $2 in sight within 2 hexes;");
        (string text, var uses) = CorrectedPrompt.Apply("1 enemy unit within 2 hexes; 3 enemy units within 2 hexes; and 2 enemy units within 2 hexes.", [risk]);

        Assert.Equal("1 enemy unit in sight within 2 hexes; 3 enemy units in sight within 2 hexes; and 2 enemy units within 2 hexes.", text);
        Assert.Equal(2, uses["risk"]);
    }

    /// <summary>An exact phrase that is not in the text counts zero and changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A test that asserts the use of a phrase must see a missing one.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text is unchanged and the count is zero. A dollar sign in the replacement stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingPhraseCountsZero()
    {
        (string same, var none) = CorrectedPrompt.Apply("abc", [Phrase.Exact("xyz", "q")]);
        Assert.Equal("abc", same);
        Assert.Equal(0, none["xyz"]);
        Assert.Equal("a$b", CorrectedPrompt.Apply("a1b", [Phrase.Exact("1", "$")]).Text);
    }

    /// <summary>A section is removed to the next heading of the same level, and the last section to the end.</summary>
    /// <remarks>
    /// <para>Purpose: The Fortifications section is cut as the port's prompt lacks it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The other sections stay whole. A section at the end of the text leaves the text before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASectionIsRemovedWhereverItIs()
    {
        Assert.Equal(Prompt.Replace("## Fortifications\nline a\nline b\n\n", string.Empty, StringComparison.Ordinal), CorrectedPrompt.WithoutSection(Prompt, "## Fortifications"));
        Assert.Equal(Prompt[..(Prompt.IndexOf("## Last", StringComparison.Ordinal) - 1)], CorrectedPrompt.WithoutSection(Prompt, "## Last"));
        Assert.Throws<InvalidOperationException>(() => CorrectedPrompt.WithoutSection(Prompt, "## Missing"));
        Assert.Throws<InvalidOperationException>(() => CorrectedPrompt.WithoutSection(Prompt + "\n## Last\nagain", "## Last"));
    }

    /// <summary>The rows of a table are split off and its header and the text around it stay.</summary>
    /// <remarks>
    /// <para>Purpose: The Operation Options rows are compared apart from the rest.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The rows are returned in order. A table with no rows gives none and keeps the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATableIsSplitIntoItsRowsAndTheRest()
    {
        (string rest, var rows) = CorrectedPrompt.SplitTable(Prompt, "### Options");

        Assert.Equal(["| A | 1 enemy unit within 2 hexes; x |", "| B | 3 enemy units within 2 hexes; y |"], rows);
        Assert.Contains("| Hex | Risk |\n|---|---|\n\n## Last", rest, StringComparison.Ordinal);
        (string same, var none) = CorrectedPrompt.SplitTable("### T\n| H |\n|---|\n\nafter", "### T");
        Assert.Empty(none);
        Assert.Equal("### T\n| H |\n|---|\n\nafter", same);
        Assert.Throws<InvalidOperationException>(() => CorrectedPrompt.SplitTable("### T\nno table", "### T"));
    }

    /// <summary>One character that differs outside the cut table still makes the rest differ.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison of the rest must not hide an unrelated change.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The rests of two texts that differ outside the table are not equal, and equal when only a row differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACharacterOutsideTheTableIsStillReported()
    {
        string changedRow = Prompt.Replace("| A | 1 enemy", "| A | 9 enemy", StringComparison.Ordinal);
        string changedOutside = Prompt.Replace("intro", "intrp", StringComparison.Ordinal);

        Assert.Equal(CorrectedPrompt.SplitTable(Prompt, "### Options").Without, CorrectedPrompt.SplitTable(changedRow, "### Options").Without);
        Assert.NotEqual(CorrectedPrompt.SplitTable(Prompt, "### Options").Without, CorrectedPrompt.SplitTable(changedOutside, "### Options").Without);
    }
}
