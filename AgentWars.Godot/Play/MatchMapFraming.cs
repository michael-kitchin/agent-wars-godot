using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Fits the world map's camera to some hexes.</summary>
/// <remarks>
/// <para>Purpose: The part of the map's framing that is the same for units, a tab row's hex and a battle's hex.</para>
/// <para>When to use: By <see cref="MatchMap"/>.</para>
/// <para>Expected outcome: The rig glides to the fit that <see cref="UnitFits"/> gives for the hexes and the window.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MatchMapFraming
{
    /// <summary>Fits a rig to hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Asks <see cref="UnitFits"/> for the box around the hexes at the size of the window, and sends the rig there.</para>
    /// <para>When to use: When the map frames units, a tab row's hex or a battle's hex.</para>
    /// <para>Expected outcome: True when the rig was sent. False when there is no fit, because no hex lies on the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The camera rig.</param>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="cells">The hexes to fit.</param>
    /// <param name="keepZoom">Whether the rig keeps its distance.</param>
    public static bool Fit(CameraRig rig, SurfaceFrame frame, ImmutableArray<HexCell> cells, bool keepZoom)
    {
        Vector2 window = rig.GetViewport().GetVisibleRect().Size;
        if (UnitFits.Of(frame, cells, window.X, window.Y) is not { } fit)
        {
            return false;
        }

        rig.FitTo(fit, keepZoom);
        return true;
    }
}
