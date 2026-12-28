using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Fits the world map's camera to some hexes.</summary>
/// <remarks>
/// <para>Purpose: The part of the map's framing that is the same for units, a tab row's hex and a battle's hex.</para>
/// <para>When to use: By <see cref="MatchMap"/>.</para>
/// <para>Expected outcome: The rig glides to the pose that shows the box that <see cref="UnitFits"/> gives for the hexes, inside the open part of the window.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MatchMapFraming
{
    /// <summary>The pixels kept free between a fitted box and the edges of the open part of the window.</summary>
    /// <remarks>
    /// <para>Purpose: The reference fits its box with a padding of 2 pixels.</para>
    /// <para>When to use: By <see cref="AreaOf"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float EdgePixels = 2f;

    /// <summary>Fits a rig to hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Asks <see cref="UnitFits"/> for the box around the hexes, padded by whole hexes, and sends the rig to the pose that shows it inside the part of the window that the top bar and the console leave open.</para>
    /// <para>When to use: When the map frames units, a tab row's hex or a battle's hex.</para>
    /// <para>Expected outcome: True when the rig was sent. False when there is no fit, because no hex lies on the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The camera rig.</param>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="cells">The hexes to fit.</param>
    /// <param name="padHexes">The hexes of ground to show beyond them on each side.</param>
    /// <param name="keepZoom">Whether the rig keeps its distance.</param>
    /// <param name="shift">Half the width that the console covers at the window's right, in pixels.</param>
    public static bool Fit(CameraRig rig, SurfaceFrame frame, ImmutableArray<HexCell> cells, int padHexes, bool keepZoom, float shift)
    {
        if (UnitFits.Of(frame, cells, padHexes) is not { } fit)
        {
            return false;
        }

        rig.FitTo(fit, AreaOf(rig, shift), keepZoom);
        return true;
    }

    /// <summary>Gives the part of the window that the map shows unhidden.</summary>
    /// <remarks>
    /// <para>Purpose: The top bar covers the top of the window and the console its right side, so a fit inside the whole window would put units under them.</para>
    /// <para>When to use: By <see cref="Fit"/>.</para>
    /// <para>Expected outcome: The window below the bar and left of the console, less 2 pixels on each side, with the panels that float over the map, such as the minimap, as its covered parts (<see cref="MapCovers"/>).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The camera rig.</param>
    /// <param name="shift">Half the width that the console covers, in pixels.</param>
    private static VisibleMapArea AreaOf(CameraRig rig, float shift)
    {
        Vector2 window = rig.GetViewport().GetVisibleRect().Size;
        VisibleMapArea open = VisibleMapArea.Of(window.X, window.Y, window.X - (2f * Math.Max(0f, shift)), TopBar.BarHeight);
        return new VisibleMapArea(open.Left + EdgePixels, open.Top + EdgePixels, Math.Max(1.0, open.Width - (2f * EdgePixels)), Math.Max(1.0, open.Height - (2f * EdgePixels))) { Covered = MapCovers.Of(rig) };
    }

    /// <summary>Points the camera at the seat's opening units, or at a named hex.</summary>
    /// <remarks>
    /// <para>Purpose: The map opens near the seat's own units. A named hex wins. The reference centers the mean of the player's opening units, which lie in the home region. An observer's opening view frames every unit, as the turn's frame does (<see cref="OpenOnUnits"/>).</para>
    /// <para>When to use: Once, with the first view.</para>
    /// <para>Expected outcome: The console's shift that the view already allows for, 0 for a view centered in the whole window, when the rig was configured. Null when there is no hex to open on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The camera rig.</param>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="board">The board.</param>
    /// <param name="look">The named hex, or null.</param>
    /// <param name="pose">The view name and the rotation in degrees that the rig is configured with, and the console's present shift in pixels.</param>
    public static float? Open(CameraRig rig, SurfaceFrame frame, MapBoard board, HexCell? look, (string View, double Turn, float Shift) pose)
    {
        if (look is null && board.IsObserving && string.Equals(pose.View, "start", StringComparison.Ordinal) && OpenOnUnits(rig, frame, board, (pose.Turn, pose.Shift)))
        {
            // The fit already leaves the console's part of the window out, so its shift counts as made.
            return pose.Shift;
        }

        ImmutableArray<HexCell> focus = MapFraming.OpeningFocus(board);
        WorldPoint point;
        if (look is HexCell named)
        {
            point = frame.WorldAt(HexGrid.Center(named));
        }
        else if (!focus.IsDefaultOrEmpty && MapFraming.MeanOf(focus) is { } mean)
        {
            point = frame.WorldAt(mean);
        }
        else
        {
            return null;
        }

        rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, pose.View, (point.X, point.Z), pose.Turn);
        return 0f;
    }

    /// <summary>Opens an observer's view on the box around every unit, at once.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens an observer on the whole map, where every unit is in view. The global map here never shows the whole world at once, and its middle at the widest zoom cut off sides that started far apart, so the opening fits the units, as the frame of each turn does, and stands there without a glide.</para>
    /// <para>When to use: By <see cref="Open"/>, for an observer with no named hex and no other view.</para>
    /// <para>Expected outcome: True when the camera was configured on the units' box and placed on its fit. False when no unit is on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The camera rig.</param>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="board">The board.</param>
    /// <param name="at">The rotation in degrees and the console's shift in pixels.</param>
    private static bool OpenOnUnits(CameraRig rig, SurfaceFrame frame, MapBoard board, (double Turn, float Shift) at)
    {
        if (UnitFits.Of(frame, [.. board.Piles.Select(pile => pile.Cell)], MapFraming.PadHexes) is not { } fit)
        {
            return false;
        }

        rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, "start", (fit.X, fit.Z), at.Turn);
        Vector2 window = rig.GetViewport().GetVisibleRect().Size;
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, window.X / Math.Max(1f, window.Y));
        if (OutlineFit.PoseFor(fit.Outline, fit.Cells, at.Turn, (window.X, window.Y), AreaOf(rig, at.Shift), limits) is { } fitted)
        {
            rig.Restore(rig.Capture() with { Pose = fitted });
        }

        return true;
    }
}
