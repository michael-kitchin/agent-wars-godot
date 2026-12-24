using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Puts the new-game preview's map name and its bar in the middle of the map's area.</summary>
/// <remarks>
/// <para>Purpose: While the preview loads, the name of the map and its bar stand together in the middle of the map's whole area, the window under the top bar, because the map fills that area and the setup panel only floats over it.</para>
/// <para>When to use: Each frame that the name shows, by the new-game screen.</para>
/// <para>Expected outcome: The name and the bar are one group, centered across and up and down, that follows the window when it changes size.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbyPreviewPlace
{
    /// <summary>The width of the name and the bar, in pixels.</summary>
    private const float GroupWidth = 300f;

    /// <summary>The height of the bar, in pixels.</summary>
    private const float BarHeight = 10f;

    /// <summary>The space between the name and the bar, in pixels.</summary>
    private const float Gap = 8f;

    /// <summary>Places the group.</summary>
    /// <param name="name">The map's name.</param>
    /// <param name="bar">The bar under it.</param>
    /// <param name="window">The window's size.</param>
    public static void Place(Control name, Control bar, Vector2 window)
    {
        float nameHeight = name.GetCombinedMinimumSize().Y;
        var area = VisibleMapArea.Of(window.X, window.Y, window.X, TopBar.BarHeight);
        (double left, double top) = WorkPlacement.Center(area, GroupWidth, nameHeight + Gap + BarHeight);
        name.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        name.Position = new Vector2((float)left, (float)top);
        name.Size = new Vector2(GroupWidth, nameHeight);
        bar.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        bar.Position = new Vector2((float)left, (float)top + nameHeight + Gap);
        bar.Size = new Vector2(GroupWidth, BarHeight);
    }
}
