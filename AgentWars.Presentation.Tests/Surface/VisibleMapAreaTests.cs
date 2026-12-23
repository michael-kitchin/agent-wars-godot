using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the rectangle that a dialog centers in.</summary>
/// <remarks>
/// <para>Purpose: Proves the area runs from the left edge to the console and from under the bar to the bottom, and never goes negative.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class VisibleMapAreaTests
{
    /// <summary>The area is what the console and the bar leave.</summary>
    [Fact]
    public void TheAreaIsWhatTheConsoleAndTheBarLeave() => Assert.Equal(new VisibleMapArea(0, 40, 1200, 680), VisibleMapArea.Of(1600, 720, 1200, 40));

    /// <summary>A console past the window or a bar taller than it leaves an empty area, not a negative one.</summary>
    [Fact]
    public void ATooLargeConsoleOrBarLeavesAnEmptyArea()
    {
        Assert.Equal(new VisibleMapArea(0, 40, 800, 680), VisibleMapArea.Of(800, 720, 1200, 40));
        Assert.Equal(new VisibleMapArea(0, 100, 500, 0), VisibleMapArea.Of(800, 100, 500, 300));
        Assert.Equal(new VisibleMapArea(0, 0, 0, 0), VisibleMapArea.Of(-5, -5, -5, -5));
    }
}
