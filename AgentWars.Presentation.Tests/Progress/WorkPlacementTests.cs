using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Progress;

/// <summary>Tests where a bar or a spinner of machine work stands.</summary>
/// <remarks>
/// <para>Purpose: Work over the map must sit in the middle of the visible map, whatever the console and the top bar take.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WorkPlacementTests
{
    /// <summary>A box is centered across and up and down in an area that starts below a bar.</summary>
    /// <remarks>
    /// <para>Purpose: The visible map starts at the bar's bottom, not at the window's top.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The corner is half the free room in from each edge of the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABoxIsCenteredInTheVisibleMap()
    {
        VisibleMapArea area = VisibleMapArea.Of(1600, 900, 1200, 44);
        (double left, double top) = WorkPlacement.Center(area, 240, 10);
        Assert.Equal(480d, left);
        Assert.Equal(44 + ((856 - 10) / 2d), top);
    }

    /// <summary>A box larger than the area keeps to the area's corner.</summary>
    /// <remarks>
    /// <para>Purpose: A tiny map never pushes the box left of or above the area.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The area's own corner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABoxLargerThanTheAreaKeepsToItsCorner()
    {
        var area = new VisibleMapArea(10, 50, 100, 20);
        Assert.Equal((10d, 50d), WorkPlacement.Center(area, 240, 32));
    }
}
