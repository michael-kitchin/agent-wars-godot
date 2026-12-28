using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Turns places on a drawn map into points on the screen.</summary>
/// <remarks>
/// <para>Purpose: The world map and the battle map both hang dice chips under a piece, and both need the same screen point for it.</para>
/// <para>When to use: By the map that owns a <see cref="MapScene"/> and a <see cref="CameraRig"/>, when a playback asks where a piece is.</para>
/// <para>Expected outcome: A viewport position, or null when the point is behind the camera.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MapScreenPoints
{
    /// <summary>Gives the screen point of a cell's center on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Build markers and the documentation pictures follow a hex on either map. The point is on the copy of the terrain that is nearest the camera.</para>
    /// <para>When to use: Each frame that something follows a hex.</para>
    /// <para>Expected outcome: The point, or null when the cell is behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The drawn map.</param>
    /// <param name="rig">The camera that looks at it.</param>
    /// <param name="cell">The cell.</param>
    public static Vector2? GroundOf(MapScene scene, CameraRig rig, HexCell cell)
    {
        SurfaceFrame frame = scene.Ground.Surface.Frame;
        WorldPoint at = frame.WorldAt(HexGrid.Center(cell));
        Node3D column = scene.Terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X));
        var local = new Vector3((float)at.X, (float)scene.Ground.HeightAt(at.X, at.Z), (float)at.Z);
        return rig.ScreenOf(column.ToGlobal(local));
    }

    /// <summary>Gives the screen point under the piece of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A piece hovers over its hex, so the hex's center on the ground is not under it on the screen. This is the near edge of its underside, where the stack callout and the dice chips hang.</para>
    /// <para>When to use: Each frame that a chip shows.</para>
    /// <para>Expected outcome: The point, or null when the cell is behind the camera. It is the same whether or not the hex holds a piece.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The drawn map.</param>
    /// <param name="rig">The camera that looks at it.</param>
    /// <param name="cell">The cell.</param>
    public static Vector2? PieceBottomOf(MapScene scene, CameraRig rig, HexCell cell)
    {
        (Node3D column, Vector3 underside) = UndersideOf(scene, cell);

        // The camera's up leans away from the viewer, so the level part of it, turned back, points at the camera.
        Vector3 toward = -new Vector3(rig.Up.X, 0f, rig.Up.Z).Normalized();
        return rig.ScreenOf(column.ToGlobal(underside) + (toward * (float)(PieceGeometry.Radius * PieceGeometry.ScaleAt(rig.Pose.Distance))));
    }

    /// <summary>Gives a screen point inside the piece of a cell, whatever its height.</summary>
    /// <remarks>
    /// <para>Purpose: A staged click must land on the piece.</para>
    /// <para>When to use: By the documentation pictures.</para>
    /// <para>Expected outcome: The point at the middle of the lowest layer, or null when the cell is behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The drawn map.</param>
    /// <param name="rig">The camera that looks at it.</param>
    /// <param name="cell">The cell.</param>
    public static Vector2? PieceMiddleOf(MapScene scene, CameraRig rig, HexCell cell)
    {
        (Node3D column, Vector3 underside) = UndersideOf(scene, cell);
        return rig.ScreenOf(column.ToGlobal(underside + new Vector3(0f, (float)(PieceGeometry.LayerThickness * PieceGeometry.ScaleAt(rig.Pose.Distance)) / 2f, 0f)));
    }

    /// <summary>The underside of a resting piece of a cell, in the coordinates of its column.</summary>
    private static (Node3D Column, Vector3 Underside) UndersideOf(MapScene scene, HexCell cell)
    {
        SurfaceFrame frame = scene.Ground.Surface.Frame;
        WorldPoint at = frame.WorldAt(HexGrid.Center(cell));
        Node3D column = scene.Terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X));
        double height = PieceGeometry.UndersideHeight(scene.Ground.HeightAt(at.X, at.Z));
        return (column, new Vector3((float)at.X, (float)height, (float)at.Z));
    }
}
