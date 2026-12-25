using AgentWars.Presentation.Build;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Tests the rules of the Build tab's footer.</summary>
/// <remarks>
/// <para>Purpose: The two buttons must never differ in width.</para>
/// <para>When to use: After a change to the footer.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildTabFooterTests
{
    /// <summary>The wider of the two decides, whichever it is.</summary>
    [Theory]
    [InlineData(80, 120, 120)]
    [InlineData(120, 80, 120)]
    [InlineData(90, 90, 90)]
    public void TheWiderDecides(double first, double second, double expected) => Assert.Equal(expected, BuildTabFooter.SharedWidth(first, second));

    /// <summary>A small, negative or missing width gives the button floor.</summary>
    [Theory]
    [InlineData(1, 2)]
    [InlineData(-5, double.NaN)]
    public void TheFloorHolds(double first, double second) => Assert.Equal(ChromeMetrics.ButtonSide, BuildTabFooter.SharedWidth(first, second));
}
