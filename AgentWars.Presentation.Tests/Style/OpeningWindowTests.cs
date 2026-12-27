using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Tests.Style;

/// <summary>Tests the window that the client opens.</summary>
/// <remarks>
/// <para>Purpose: The window must match the reference's on a common desktop and keep its smallest size on a small one.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpeningWindowTests
{
    /// <summary>The window covers three quarters of the work area, is centered and is never too small.</summary>
    /// <remarks>
    /// <para>Purpose: Checks a common desktop, one whose work area does not start at zero, and a small one.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The reference's numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left edge of the work area.</param>
    /// <param name="width">The width of the work area.</param>
    /// <param name="height">The height of the work area.</param>
    /// <param name="expected">The window as x, y, width and height.</param>
    [Theory]
    [InlineData(0, 1920, 1040, new[] { 240, 130, 1440, 780 })]
    [InlineData(100, 1920, 1040, new[] { 340, 130, 1440, 780 })]
    [InlineData(0, 1024, 700, new[] { 112, 50, 800, 600 })]
    [InlineData(0, 640, 480, new[] { 0, 0, 800, 600 })]
    public void TheWindowCoversThreeQuartersOfTheWorkArea(int left, int width, int height, int[] expected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        Assert.Equal(new OpeningWindow(expected[0], expected[1], expected[2], expected[3]), OpeningWindow.For(left, 0, width, height));
    }

    /// <summary>A window of a given size is centered, and stays on the work area's near edges when it is too large.</summary>
    /// <remarks>
    /// <para>Purpose: Checks a window that fits, on an offset work area, and one larger than it.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The middle of the area, or its top left corner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGivenSizeIsCentered()
    {
        Assert.Equal(new OpeningWindow(484, 236, 1152, 648), OpeningWindow.Centered(100, 40, 1920, 1040, 1152, 648));
        Assert.Equal(new OpeningWindow(100, 40, 1152, 648), OpeningWindow.Centered(100, 40, 800, 600, 1152, 648));
    }
}
