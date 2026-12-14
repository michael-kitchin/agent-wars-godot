using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>What the camera must show to frame a set of units: a middle and a size on the ground.</summary>
/// <remarks>
/// <para>Purpose: The reference's automatic frame fits the box around the units, padded by three hexes and kept inside the map. The camera works in world units, so this is that box as the ground's middle, width and depth.</para>
/// <para>When to use: Built by <see cref="UnitFits.Of"/> and given to the camera rig, which sets the distance.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The world X of the middle.</param>
/// <param name="Z">The world Z of the middle.</param>
/// <param name="Width">The box's width in world units.</param>
/// <param name="Depth">The box's depth in world units.</param>
public readonly record struct UnitFit(double X, double Z, double Width, double Depth);

/// <summary>Builds the <see cref="UnitFit"/> of a set of hexes.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's unit frame: the box of the unit hexes, padded by three hexes along the window's longer side, clamped to the map.</para>
/// <para>When to use: When an observer's next turn starts by itself and the camera frames the units.</para>
/// <para>Expected outcome: A fit, or null when no box can be built.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitFits
{
    /// <summary>Works out the fit of some hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The units' box comes from <see cref="MapFraming.BoxOf"/>, is padded and clamped by <see cref="MapFraming.UnitFrameBox"/>, and is turned into ground units through the map's frame.</para>
    /// <para>When to use: At each automatic frame.</para>
    /// <para>Expected outcome: The middle, width and depth on the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The map's frame.</param>
    /// <param name="cells">The hexes that hold units.</param>
    /// <param name="panelWidth">The window's width in pixels.</param>
    /// <param name="panelHeight">The window's height in pixels.</param>
    public static UnitFit? Of(SurfaceFrame frame, IReadOnlyCollection<HexCell> cells, double panelWidth, double panelHeight)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(cells);
        if (MapFraming.BoxOf(cells) is not { } unit)
        {
            return null;
        }

        double middleLongitude = (unit.West + unit.East) / 2.0;
        HexSteps? steps = MapFraming.StepsOf(cells.OrderBy(cell => Math.Abs(HexGrid.Center(cell).Longitude - middleLongitude)).First());
        LatLngBox limit = LimitAround(frame, middleLongitude);
        LatLngBox? framed = steps is { } found ? MapFraming.UnitFrameBox(unit, found, panelWidth, panelHeight, limit) : unit;
        if (framed is not { } box)
        {
            return null;
        }

        double middleLatitude = (box.South + box.North) / 2.0;
        middleLongitude = (box.West + box.East) / 2.0;
        WorldPoint middle = frame.WorldAt(new LatLng(middleLatitude, middleLongitude));
        double width = frame.Wraps
            ? frame.WorldWidth * (box.East - box.West) / 360.0
            : Math.Abs(frame.WorldAt(new LatLng(middleLatitude, box.East)).X - frame.WorldAt(new LatLng(middleLatitude, box.West)).X);
        double depth = Math.Abs(frame.WorldAt(new LatLng(box.North, middleLongitude)).Z - frame.WorldAt(new LatLng(box.South, middleLongitude)).Z);
        return new UnitFit(middle.X, middle.Z, width, depth);
    }

    /// <summary>Gives the box that the fitted view may not leave.</summary>
    /// <remarks>
    /// <para>Purpose: A map that wraps is limited in latitude only, a full turn wide around the units. Any other map is limited to its own extent.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: A box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The map's frame.</param>
    /// <param name="middleLongitude">The longitude of the units' middle.</param>
    private static LatLngBox LimitAround(SurfaceFrame frame, double middleLongitude)
    {
        double halfDepth = frame.WorldDepth / 2.0;
        double halfWidth = frame.WorldWidth / 2.0;
        double south = frame.LatLngAtWorld(0.0, -halfDepth).Latitude;
        double north = frame.LatLngAtWorld(0.0, halfDepth).Latitude;
        if (frame.Wraps)
        {
            return new LatLngBox(Math.Min(south, north), middleLongitude - 180.0, Math.Max(south, north), middleLongitude + 180.0);
        }

        double west = frame.LatLngAtWorld(-halfWidth, 0.0).Longitude;
        double east = frame.LatLngAtWorld(halfWidth, 0.0).Longitude;
        return new LatLngBox(Math.Min(south, north), Math.Min(west, east), Math.Max(south, north), Math.Max(west, east));
    }
}
