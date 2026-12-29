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

    /// <summary>The optional wording of the reference's lists becomes the port's "Always send" sentences.</summary>
    /// <remarks>
    /// <para>Purpose: The five required lists are taught differently on purpose.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The air, missile and agreement paragraphs of the reference read as the port writes them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOptionalListsBecomeRequired()
    {
        const string Air = "Optional top-level air actions: airDrops[] entries use { \"unitId\" or \"unitIds\", \"destination\": \"<hex code>\" }.";
        const string Missile = "Optional top-level missile launches: each missile launches once and is spent.";
        const string Agreement = "Optional \"agreementDecisions\": for an agreement. Omit the array to record nothing.";
        Assert.Equal(
            "Top-level air actions: airDrops[] entries use { \"unitId\" or \"unitIds\", \"destination\": \"<hex code>\" }. Always send \"airStrikes\", as [] only when no air unit should strike. Always send \"ferryOrders\", as [] only when no air unit should ferry. Always send \"airDrops\", as [] only when no air unit should drop its infantry.",
            CorrectedPrompt.Translate(Air));
        Assert.Equal("Top-level missile launches: each missile launches once and is spent. Always send \"missileLaunches\", as [] only when no missile should launch.", CorrectedPrompt.Translate(Missile));
        Assert.Equal("\"agreementDecisions\": for an agreement. Always send \"agreementDecisions\", as [] only when you record no decision.", CorrectedPrompt.Translate(Agreement));
    }

    /// <summary>The Building cell of a reference row becomes the port's.</summary>
    /// <remarks>
    /// <para>Purpose: The table of controlled hexes is the one place where the port's Building cell differs from the reference's.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An empty queue that can build is idle, one that can build nothing is no, a queue blocked at cap is idle, a fortification counts only on an exposed hex, and queued and paused rows and other lines stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBuildingCellFollowsThePort()
    {
        string[] electron =
        [
            "| F5 | 170 | 0/170 | no | 0 | 0 | infantry, armor | — | yes |",
            "| F6 | 2 | 0/2 | no | 0 | 0 | — | — | yes |",
            "| F7 | 2 | 0/2 | no | 0 | 0 | fortification | — | yes |",
            "| F8 | 2 | 0/2 | yes | 0 | 0 | fortification | — | yes |",
            "| F9 | 2 | 0/2 | no | 0 | 0 | infantry | 1 armor (blocked: at cap) | yes |",
            "| FA | 2 | 0/2 | no | 0 | 0 | infantry | 1 infantry | yes |",
            "| FB | 2 | 0/2 | no | 0 | 0 | infantry | — | paused |",
            "the queue is — yes |",
        ];
        string[] port =
        [
            "| F5 | 170 | 0/170 | no | 0 | 0 | infantry, armor | — | idle |",
            "| F6 | 2 | 0/2 | no | 0 | 0 | — | — | no |",
            "| F7 | 2 | 0/2 | no | 0 | 0 | fortification | — | no |",
            "| F8 | 2 | 0/2 | yes | 0 | 0 | fortification | — | idle |",
            "| F9 | 2 | 0/2 | no | 0 | 0 | infantry | 1 armor (blocked: at cap) | idle |",
            "| FA | 2 | 0/2 | no | 0 | 0 | infantry | 1 infantry | yes |",
            "| FB | 2 | 0/2 | no | 0 | 0 | infantry | — | paused |",
            "the queue is — yes |",
        ];
        Assert.Equal(string.Join('\n', port), CorrectedPrompt.BuildingColumn(string.Join('\n', electron)));
    }
}
