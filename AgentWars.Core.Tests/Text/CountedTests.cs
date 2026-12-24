using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.Text;

/// <summary>Tests <see cref="Counted"/>.</summary>
/// <remarks>
/// <para>Purpose: Prompts and screens count things with it, so one and every other number must pick the right word.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: One is singular and zero, two and a large number are plural.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CountedTests
{
    /// <summary>Each count gets its word and its digits.</summary>
    /// <param name="count">The count.</param>
    /// <param name="text">The wanted text.</param>
    [Theory]
    [InlineData(0, "0 hexes")]
    [InlineData(1, "1 hex")]
    [InlineData(2, "2 hexes")]
    [InlineData(1234567, "1234567 hexes")]
    public void ACountTakesItsWord(int count, string text) => Assert.Equal(text, Counted.Of(count, "hex", "hexes"));

    /// <summary>The word alone follows the same rule.</summary>
    [Fact]
    public void TheWordAloneFollowsTheRule()
    {
        Assert.Equal("unit", Counted.Word(1, "unit", "units"));
        Assert.Equal("units", Counted.Word(0, "unit", "units"));
        Assert.Equal("units", Counted.Word(-1, "unit", "units"));
    }
}
