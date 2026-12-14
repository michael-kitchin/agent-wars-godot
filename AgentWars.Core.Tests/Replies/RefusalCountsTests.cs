using AgentWars.Core.Replies;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Tests the log text that counts refused rows.</summary>
/// <remarks>
/// <para>Purpose: Proves that each cause gets its word and that nothing a model wrote can reach the log through a reason.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RefusalCountsTests
{
    /// <summary>Counts reasons of several causes.</summary>
    /// <remarks>
    /// <para>Purpose: The log should say why rows were refused.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The causes in a fixed order, each with its count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReasonsAreCountedByCause()
    {
        Assert.Equal(
            "memory 1, duplicate 2, unknown unit 1, out of range 1, too far 1, other 1",
            RefusalCounts.Text(["Infantry 1 -> 8f: Invalid distance", "Duplicate order for Infantry 1", "Duplicate ranged for Infantry 2", "Unit not found: x", "Ranged Armor 1 -> 8f: Target out of range", "Memory plan: too long", "Something else"]));
    }

    /// <summary>Counts a reason that quotes the model.</summary>
    /// <remarks>
    /// <para>Purpose: A model chooses its memory keys and can make up unit IDs.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The quoted words are not in the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingTheModelWroteIsInTheText()
    {
        string text = RefusalCounts.Text(["Memory secret-plan: too long", "Unit not found: secret-unit", "secret words"]);

        Assert.DoesNotContain("secret", text, StringComparison.Ordinal);
        Assert.Equal("memory 1, unknown unit 1, other 1", text);
    }

    /// <summary>Counts no reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Most replies have no refused row.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The word none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoReasonsAreNone() => Assert.Equal("none", RefusalCounts.Text([]));
}
