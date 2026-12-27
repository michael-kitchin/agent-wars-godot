using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests which corners the minimap's buttons round.</summary>
/// <remarks>
/// <para>Purpose: A button rounds only the corners that are also the panel's.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MinimapCornersTests
{
    /// <summary>Open, each button rounds its own corner, and the collapsed panel's button rounds all four.</summary>
    [Fact]
    public void EachButtonRoundsThePanelsCornerAndTheCollapsedOneAllFour()
    {
        Assert.Equal(PanelCorners.TopLeft, MinimapCorners.CollapseButton(collapsed: false));
        Assert.Equal(PanelCorners.All, MinimapCorners.CollapseButton(collapsed: true));
        Assert.Equal(PanelCorners.BottomLeft, MinimapCorners.LayerButton());
        Assert.Equal(6, MinimapCorners.PopupGap);
    }
}
