using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.Text;

/// <summary>Tests <see cref="OrdinalSuffix"/>.</summary>
/// <remarks>
/// <para>Purpose: Days and places are written with the suffix, so the teens must stay "th".</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The suffix is right for the first numbers, the teens and the hundreds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrdinalSuffixTests
{
    /// <summary>Each number gets its suffix.</summary>
    /// <param name="number">The number.</param>
    /// <param name="suffix">The wanted suffix.</param>
    [Theory]
    [InlineData(0, "th")]
    [InlineData(1, "st")]
    [InlineData(2, "nd")]
    [InlineData(3, "rd")]
    [InlineData(4, "th")]
    [InlineData(11, "th")]
    [InlineData(12, "th")]
    [InlineData(13, "th")]
    [InlineData(21, "st")]
    [InlineData(22, "nd")]
    [InlineData(23, "rd")]
    [InlineData(101, "st")]
    [InlineData(111, "th")]
    [InlineData(112, "th")]
    [InlineData(113, "th")]
    [InlineData(-1, "st")]
    [InlineData(-12, "th")]
    public void ANumberTakesItsSuffix(int number, string suffix) => Assert.Equal(suffix, OrdinalSuffix.Of(number));
}
