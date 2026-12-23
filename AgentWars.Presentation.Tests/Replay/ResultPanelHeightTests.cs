using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the height that the replay's result list may take.</summary>
/// <remarks>
/// <para>Purpose: Proves that the list fills what the window leaves and never shrinks below its least height.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ResultPanelHeightTests
{
    /// <summary>The list takes the window less the bar, the gaps, the padding and the fixed parts.</summary>
    [Fact]
    public void TheListTakesWhatTheWindowLeaves() =>
        Assert.Equal(1080f - 40f - 24f - 28f - 120f, ResultPanelHeight.Max(1080f, 40f, 12f, 14f, 120f));

    /// <summary>A window too short for anything still leaves the least height.</summary>
    [Fact]
    public void AShortWindowLeavesTheLeastHeight() =>
        Assert.Equal(ResultPanelHeight.Least, ResultPanelHeight.Max(200f, 40f, 12f, 14f, 120f));
}
