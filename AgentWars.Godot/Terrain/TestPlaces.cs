using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>The named places that a measurement can take the camera to.</summary>
/// <remarks>
/// <para>Purpose: Names a view and a ground point for the steep hex, the flat hex, the 180 degree meridian and the widest view.</para>
/// <para>When to use: When a measurement or a screen asks for one of those commands.</para>
/// <para>Expected outcome: A view name and a target, or null for another command.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TestPlaces
{
    /// <summary>Gives the camera view of a place command.</summary>
    /// <remarks>
    /// <para>Purpose: The steep and flat hexes use the close view, and the steep hex also has a closest view for the detail view, the meridian at 35 degrees north uses the middle view, and the middle and widest views look at the middle of the world.</para>
    /// <para>When to use: By <see cref="MapView"/> for a command that moves the camera.</para>
    /// <para>Expected outcome: The view name and the ground point, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="command">The command name.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="frame">The frame of the scene on screen.</param>
    public static (string View, (double X, double Z) Target)? Of(string command, GameMap map, SurfaceFrame frame)
    {
        (HexCell steep, HexCell flat) = SampleBoard.TestHexes(map);
        return command switch
        {
            "steep" => ("close", Ground(frame, HexGrid.Center(steep))),
            "steep-closest" => ("closest", Ground(frame, HexGrid.Center(steep))),
            "flat" => ("close", Ground(frame, HexGrid.Center(flat))),
            "meridian" => ("middle", Ground(frame, new LatLng(35.0, 180.0))),
            "middle" => ("middle", (0.0, 0.0)),
            "widest" => ("wide", (0.0, 0.0)),
            _ => null,
        };
    }

    /// <summary>Gives the ground point of a coordinate.</summary>
    /// <remarks>
    /// <para>Purpose: Converts through the frame.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: X and Z.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="place">The coordinate.</param>
    private static (double X, double Z) Ground(SurfaceFrame frame, LatLng place)
    {
        WorldPoint point = frame.WorldAt(place);
        return (point.X, point.Z);
    }
}
