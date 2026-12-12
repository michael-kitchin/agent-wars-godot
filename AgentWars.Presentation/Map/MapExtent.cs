using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Map;

/// <summary>Works out the extent of a set of hexes on a flat map, across the 180 degree meridian.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>mapExtent.ts</c>: the shortest longitude span of a set of cell centers, the bounding box of their outlines, and the reference longitude of a battle.</para>
/// <para>When to use: When fitting a camera to a loaded map or a battle.</para>
/// <para>Expected outcome: Each function returns null where the reference does. These are display math, so they never log.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapExtent
{
    /// <summary>Finds the shortest longitude span that holds all the given longitudes.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>longitudeIntervalFromCenters</c>. It cuts the circle at the largest gap, and keeps the reference's strict greater-than, so a tie picks the same side.</para>
    /// <para>When to use: With the longitudes of cell centers.</para>
    /// <para>Expected outcome: The span, or null when no longitude is finite.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="longitudes">The longitudes, in degrees.</param>
    public static LongitudeInterval? IntervalFromCenters(IEnumerable<double> longitudes)
    {
        double[] sorted = [.. longitudes.Where(double.IsFinite).Order()];
        if (sorted.Length == 0)
        {
            return null;
        }

        double largestGap = sorted[0] + 360 - sorted[^1];
        double west = sorted[0];
        double east = sorted[^1];
        for (int index = 0; index < sorted.Length - 1; index++)
        {
            double gap = sorted[index + 1] - sorted[index];
            if (gap > largestGap)
            {
                largestGap = gap;
                west = sorted[index + 1];
                east = sorted[index] + 360;
            }
        }

        return new LongitudeInterval(west, east, (west + east) / 2, east > 180 || west < -180);
    }

    /// <summary>Finds the bounding box of the outlines of some hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>mapExtentBoxForHexes</c>. Each vertex is aligned to its cell, then to the interval's reference, and latitudes are clamped to the Web Mercator limit.</para>
    /// <para>When to use: After <see cref="IntervalFromCenters"/>, with the same cells.</para>
    /// <para>Expected outcome: The box, null when the interval is null, and the whole Web Mercator band when there are no cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="interval">The longitude span of the cells, or null.</param>
    /// <param name="cells">The cells.</param>
    public static MapExtentBox? BoxForHexes(LongitudeInterval? interval, IEnumerable<HexCell> cells)
    {
        if (interval is not LongitudeInterval span)
        {
            return null;
        }

        double south = 90;
        double north = -90;
        double west = span.West;
        double east = span.East;
        foreach (HexCell cell in cells)
        {
            double centerLongitude = HexGrid.Center(cell).Longitude;
            foreach (LatLng vertex in HexGrid.Boundary(cell))
            {
                double alignedToCell = WebMercator.AlignLongitude(vertex.Longitude, centerLongitude);
                double aligned = WebMercator.AlignLongitude(alignedToCell, span.ReferenceLongitude);
                double latitude = Math.Max(-WebMercator.MaxAbsLatitude, Math.Min(WebMercator.MaxAbsLatitude, vertex.Latitude));
                south = Math.Min(south, latitude);
                north = Math.Max(north, latitude);
                west = Math.Min(west, aligned);
                east = Math.Max(east, aligned);
            }
        }

        if (south > north)
        {
            south = -WebMercator.MaxAbsLatitude;
            north = WebMercator.MaxAbsLatitude;
        }

        return new MapExtentBox(south, west, north, east, span.ReferenceLongitude);
    }

    /// <summary>Finds the longitude to draw a battle around.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>battleDrawReferenceLng</c>. A battle footprint that straddles 180 degrees stays in one short span, and is moved into the loaded region's frame when there is one.</para>
    /// <para>When to use: When a battle opens.</para>
    /// <para>Expected outcome: The reference longitude, or null for an empty footprint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The battle's cells.</param>
    /// <param name="regionalLongitude">The reference longitude of the loaded regional map, or null on the global map.</param>
    public static double? BattleReferenceLongitude(IEnumerable<HexCell> cells, double? regionalLongitude)
    {
        LongitudeInterval? interval = IntervalFromCenters(cells.Select(cell => HexGrid.Center(cell).Longitude));
        return interval is not LongitudeInterval span
            ? null
            : regionalLongitude is double regional ? WebMercator.AlignLongitude(span.ReferenceLongitude, regional) : span.ReferenceLongitude;
    }
}
