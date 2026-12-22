namespace AgentWars.Core.Tests.Support;

/// <summary>Tests the list of differences that a parity test checks in both directions.</summary>
/// <remarks>
/// <para>Purpose: Proves that the check accepts exactly the listed differences and names a wrong one.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Equal lists pass, and every other pairing fails with the right message.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NamedDifferencesTests
{
    private static readonly NamedDifference First = new("the first bug", "port 12, reference 9");

    /// <summary>Equal lists pass.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the check is silent when every found text is listed once.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: No exception, in any order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EqualListsPass()
    {
        NamedDifference second = new("the second bug", "port 1, reference 2");
        NamedDifferences.Check(["port 1, reference 2", "port 12, reference 9"], First, second);
        NamedDifferences.Check([]);
    }

    /// <summary>A difference that is not listed fails.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a regression can't hide among the listed cases.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The failure names the unexplained text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnexplainedDifferenceFails()
    {
        Exception? error = Record.Exception(() => NamedDifferences.Check(["port 12, reference 9", "port 3, reference 4"], First));
        Assert.NotNull(error);
        Assert.Contains("Not explained by any corrected bug: port 3, reference 4", error.Message, StringComparison.Ordinal);
    }

    /// <summary>A listed difference that is gone fails and names its bug.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a fix can't stop explaining a case without the list noticing.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The failure says "No longer differs" with the bug.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AListedDifferenceThatIsGoneFails()
    {
        Exception? error = Record.Exception(() => NamedDifferences.Check([], First));
        Assert.NotNull(error);
        Assert.Contains("No longer differs: port 12, reference 9 (the first bug)", error.Message, StringComparison.Ordinal);
    }

    /// <summary>The same text twice is not the same as once.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the comparison counts, in both directions.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Two found for one listed fails as unexplained, and one found for two listed fails as gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSameTextTwiceIsNotTheSameAsOnce()
    {
        Exception? tooMany = Record.Exception(() => NamedDifferences.Check([First.Text, First.Text], First));
        Assert.NotNull(tooMany);
        Assert.Contains("Not explained", tooMany.Message, StringComparison.Ordinal);
        Exception? tooFew = Record.Exception(() => NamedDifferences.Check([First.Text], First, First));
        Assert.NotNull(tooFew);
        Assert.Contains("No longer differs", tooFew.Message, StringComparison.Ordinal);
    }

    /// <summary>The message lists at most 20 whole texts and the total.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a long list is cut in the message and not in the comparison.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The total names 25 and 20 texts are listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMessageIsCutAtTwentyButHoldsTheTotal()
    {
        string[] found = [.. Enumerable.Range(0, 25).Select(i => $"difference number {i}")];
        Exception? error = Record.Exception(() => NamedDifferences.Check(found));
        Assert.NotNull(error);
        Assert.Contains("25 in all", error.Message, StringComparison.Ordinal);
        Assert.Contains("difference number 19", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("difference number 20", error.Message, StringComparison.Ordinal);
    }
}
