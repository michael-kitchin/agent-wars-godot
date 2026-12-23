using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.Text;

/// <summary>Tests <see cref="ProseList"/>.</summary>
/// <remarks>
/// <para>Purpose: The joins write model prompts and screens, so their text must not change.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Zero to three parts, blank hex codes and duplicates give the wanted text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ProseListTests
{
    /// <summary>The serial comma list writes zero to four parts.</summary>
    [Fact]
    public void ASerialCommaListWritesEveryLength()
    {
        Assert.Equal(string.Empty, ProseList.WithSerialComma([]));
        Assert.Equal("a", ProseList.WithSerialComma(["a"]));
        Assert.Equal("a and b", ProseList.WithSerialComma(["a", "b"]));
        Assert.Equal("a, b, and c", ProseList.WithSerialComma(["a", "b", "c"]));
        Assert.Equal("a, b, c, and d", ProseList.WithSerialComma(["a", "b", "c", "d"]));
    }

    /// <summary>The list with no serial comma writes zero to four parts.</summary>
    [Fact]
    public void AListWithoutASerialCommaWritesEveryLength()
    {
        Assert.Equal(string.Empty, ProseList.WithAnd([]));
        Assert.Equal("a", ProseList.WithAnd(["a"]));
        Assert.Equal("a and b", ProseList.WithAnd(["a", "b"]));
        Assert.Equal("a, b and c", ProseList.WithAnd(["a", "b", "c"]));
        Assert.Equal("a, b, c and d", ProseList.WithAnd(["a", "b", "c", "d"]));
    }

    /// <summary>A null list is refused.</summary>
    [Fact]
    public void ANullListIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => ProseList.WithSerialComma(null!));
        Assert.Throws<ArgumentNullException>(() => ProseList.WithAnd(null!));
        Assert.Throws<ArgumentNullException>(() => ProseList.Hexes(null!));
    }

    /// <summary>Hex codes are trimmed, distinct and in code unit order, and an unknown one comes last.</summary>
    [Fact]
    public void HexesAreSortedOnceAndAnUnknownOneComesLast()
    {
        Assert.Equal(string.Empty, ProseList.Hexes([]));
        Assert.Equal("an unidentified hex", ProseList.Hexes([null]));
        Assert.Equal("b, c, and an unidentified hex", ProseList.Hexes([" c", "b", null, "c ", "  "]));
        Assert.Equal("B and a", ProseList.Hexes(["a", "B", "a"]));
    }
}
