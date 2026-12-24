using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Turns places on a drawn map into points on the screen.</summary>
/// <remarks>
/// <para>Purpose: The world map and the battle map both hang dice chips under a coin, and both need the same screen point for it.</para>
/// <para>When to use: By the map that owns a <see cref="MapScene"/> and a <see cref="CameraRig"/>, when a playback asks where a coin is.</para>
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

    /// <summary>Gives the screen point under the coin of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A coin rises on a stem, so the hex's center on the ground is not under it on the screen. The coin's height and size come from the coin code.</para>
    /// <para>When to use: Each frame that a chip shows.</para>
    /// <para>Expected outcome: The point, or null when the cell is behind the camera. It is the same whether or not the hex holds a coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The drawn map.</param>
    /// <param name="rig">The camera that looks at it.</param>
    /// <param name="cell">The cell.</param>
    public static Vector2? CoinBottomOf(MapScene scene, CameraRig rig, HexCell cell)
    {
        SurfaceFrame frame = scene.Ground.Surface.Frame;
        WorldPoint at = frame.WorldAt(HexGrid.Center(cell));
        Node3D column = scene.Terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X));
        var middle = new Vector3((float)at.X, (float)TokenStem.MiddleHeight(scene.Ground, at.X, at.Z), (float)at.Z);
        return rig.ScreenOf(column.ToGlobal(middle) - (rig.Up * (float)TokenStem.DrawnRadius));
    }
}
