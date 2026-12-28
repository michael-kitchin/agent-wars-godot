using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>What the camera must show to frame a set of units: an outline on the ground and its middle.</summary>
/// <remarks>
/// <para>Purpose: The reference's automatic frame fits the box around the units' hexes, padded and kept inside the map. The camera works in world units, so this is that box as points on the ground, which <see cref="OutlineFit"/> projects through the tilted camera.</para>
/// <para>When to use: Built by <see cref="UnitFits.Of"/> and given to the camera rig, which sets the target and the distance.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The world X of the box's middle.</param>
/// <param name="Z">The world Z of the box's middle.</param>
/// <param name="Outline">The box's corners and the middles of its edges on the ground, unwrapped around the middle.</param>
/// <param name="Cells">The centers of the hexes themselves, unwrapped the same way, which a view too small for the box keeps in sight first.</param>
public sealed record UnitFit(double X, double Z, ImmutableArray<WorldPoint> Outline, ImmutableArray<WorldPoint> Cells);

/// <summary>Builds the <see cref="UnitFit"/> of a set of hexes.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's unit frame: the box of the whole unit hexes over the narrowest run of longitude, padded by whole hexes, clamped to the map.</para>
/// <para>When to use: When an observer's next turn or beat starts by itself, when Follow units frames the units, and when the camera goes to a few hexes.</para>
/// <para>Expected outcome: A fit, or null when no box can be built.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitFits
{
    /// <summary>Works out the fit of some hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The hexes' box comes from <see cref="MapExtent.BoxForHexes"/>, which takes the hexes' corners over the narrowest run of longitude, as the reference's <c>unitVertexBox</c> does. <see cref="MapFraming.UnitFrameBox"/> pads and clamps it, and the map's frame turns it into points on the ground.</para>
    /// <para>When to use: At each frame of units or hexes.</para>
    /// <para>Expected outcome: The box's middle and outline on the ground, and the hexes' centers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The map's frame.</param>
    /// <param name="cells">The hexes that hold units.</param>
    /// <param name="padHexes">The hexes of ground to show beyond the hexes on each side.</param>
    public static UnitFit? Of(SurfaceFrame frame, IReadOnlyCollection<HexCell> cells, int padHexes)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(cells);
        if (cells.Count == 0 || MapExtent.BoxForHexes(MapExtent.IntervalFromCenters(cells.Select(cell => HexGrid.Center(cell).Longitude)), cells) is not { } hexes)
        {
            return null;
        }

        var unit = new LatLngBox(hexes.South, hexes.West, hexes.North, hexes.East);
        double middleLongitude = (unit.West + unit.East) / 2.0;
        HexSteps? steps = MapFraming.StepsOf(cells.OrderBy(cell => Math.Abs(WebMercator.AlignLongitude(HexGrid.Center(cell).Longitude, middleLongitude) - middleLongitude)).First());
        LatLngBox? framed = MapFraming.UnitFrameBox(unit, steps ?? new HexSteps(0, 0), padHexes, LimitAround(frame, middleLongitude));
        if (framed is not { } box)
        {
            return null;
        }

        double middleLatitude = (box.South + box.North) / 2.0;
        middleLongitude = (box.West + box.East) / 2.0;
        WorldPoint middle = frame.WorldAt(new LatLng(middleLatitude, middleLongitude));
        ImmutableArray<WorldPoint>.Builder outline = ImmutableArray.CreateBuilder<WorldPoint>(8);
        foreach (double latitude in new[] { box.North, middleLatitude, box.South })
        {
            foreach (double longitude in new[] { box.West, middleLongitude, box.East })
            {
                if (latitude != middleLatitude || longitude != middleLongitude)
                {
                    outline.Add(Unwrapped(frame, new LatLng(latitude, longitude), middle.X, longitude - middleLongitude));
                }
            }
        }

        ImmutableArray<WorldPoint> centers = [.. cells.Distinct().Select(cell => HexGrid.Center(cell)).Select(center => Unwrapped(frame, center, middle.X, WebMercator.AlignLongitude(center.Longitude, middleLongitude) - middleLongitude))];
        return new UnitFit(middle.X, middle.Z, outline.ToImmutable(), centers);
    }

    /// <summary>Gives a point on the ground, on the side of the middle that its longitude says.</summary>
    /// <remarks>
    /// <para>Purpose: A box on a map that wraps may be wider than half the world, so the nearest copy of a corner is not always the right one. The corner goes on the side, and at the distance, that its longitude from the middle gives.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The world point, shifted by whole world widths on a map that wraps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The map's frame.</param>
    /// <param name="point">The point.</param>
    /// <param name="middleX">The world X of the box's middle.</param>
    /// <param name="degreesFromMiddle">The point's longitude less the middle's.</param>
    private static WorldPoint Unwrapped(SurfaceFrame frame, LatLng point, double middleX, double degreesFromMiddle)
    {
        WorldPoint world = frame.WorldAt(point);
        if (!frame.Wraps)
        {
            return world;
        }

        double expected = middleX + (frame.WorldWidth * degreesFromMiddle / 360.0);
        return world with { X = world.X + (Math.Round((expected - world.X) / frame.WorldWidth) * frame.WorldWidth) };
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
        double reference = (west + east) / 2.0;
        double shift = WebMercator.AlignLongitude(reference, middleLongitude) - reference;
        return new LatLngBox(Math.Min(south, north), Math.Min(west, east) + shift, Math.Max(south, north), Math.Max(west, east) + shift);
    }
}
