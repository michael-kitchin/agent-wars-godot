using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Map;

/// <summary>Longitude alignment for a flat Web Mercator map that crosses the 180 degree meridian.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>webMercator.ts</c>. A flat map cannot draw a shape that straddles 180 degrees unless its longitudes are shifted by whole turns to sit next to one reference longitude.</para>
/// <para>When to use: When drawing a hex outline, a route or a selection near the antimeridian.</para>
/// <para>Expected outcome: Longitudes shifted by multiples of 360 degrees, so every shape stays contiguous. A gap of exactly 180 degrees stays as it is. These are display math, so they never log.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WebMercator
{
    /// <summary>The largest latitude a Web Mercator map can show.</summary>
    /// <remarks>
    /// <para>Purpose: The value that the reference's maps already clamp to.</para>
    /// <para>When to use: When clamping a latitude for display.</para>
    /// <para>Expected outcome: 85.05112877980659.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MaxAbsLatitude = 85.05112877980659;

    /// <summary>Half a turn, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: The widest gap that stays as it is.</para>
    /// <para>When to use: By <see cref="AlignLongitude"/>.</para>
    /// <para>Expected outcome: 180.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double HalfTurn = 180;

    /// <summary>Shifts a longitude by whole turns until it is within 180 degrees of a reference.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>alignLongitudeToReference</c>.</para>
    /// <para>When to use: For each longitude that is drawn next to a reference.</para>
    /// <para>Expected outcome: A longitude that differs from the input by a multiple of 360 and lies within 180 of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="longitude">The longitude to shift.</param>
    /// <param name="reference">The reference longitude.</param>
    public static double AlignLongitude(double longitude, double reference)
    {
        double shifted = longitude;
        while (shifted - reference > HalfTurn)
        {
            shifted -= 360;
        }

        while (reference - shifted > HalfTurn)
        {
            shifted += 360;
        }

        return shifted;
    }

    /// <summary>Aligns a ring to its own center, then moves the whole ring next to a reference.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>alignRingToReference</c>. The ring moves as a whole, so it never spans the world.</para>
    /// <para>When to use: For hex outlines.</para>
    /// <para>Expected outcome: The ring's vertices in the same order. With no reference, the ring is only aligned to its center.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ring">The vertices, in degrees.</param>
    /// <param name="centerLongitude">The longitude of the ring's center.</param>
    /// <param name="referenceLongitude">The reference longitude, or null for none.</param>
    public static ImmutableArray<LatLng> AlignRing(IEnumerable<LatLng> ring, double centerLongitude, double? referenceLongitude)
    {
        double shift = referenceLongitude is double reference ? AlignLongitude(centerLongitude, reference) - centerLongitude : 0;
        return [.. ring.Select(point => new LatLng(point.Latitude, AlignLongitude(point.Longitude, centerLongitude) + shift))];
    }

    /// <summary>Aligns each point of a run to the one before it.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>alignLatLngRun</c>. A route that crosses 180 degrees stays connected.</para>
    /// <para>When to use: For routes and lines.</para>
    /// <para>Expected outcome: The points in the same order. The first one is aligned to the anchor, if there is one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points, in degrees.</param>
    /// <param name="anchorLongitude">The longitude the run should start near, or null for none.</param>
    public static ImmutableArray<LatLng> AlignRun(IEnumerable<LatLng> points, double? anchorLongitude)
    {
        List<LatLng> aligned = [];
        double? previous = anchorLongitude;
        foreach (LatLng point in points)
        {
            double longitude = previous is double before ? AlignLongitude(point.Longitude, before) : point.Longitude;
            aligned.Add(new LatLng(point.Latitude, longitude));
            previous = longitude;
        }

        return [.. aligned];
    }
}
