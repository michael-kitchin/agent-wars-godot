using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>Measures how large a hex is drawn.</summary>
/// <remarks>
/// <para>Purpose: The marks on a hex and the switch to the close view both depend on the hex's drawn width, which the map's projection changes with latitude.</para>
/// <para>When to use: When something is sized or placed by the hex that it belongs to.</para>
/// <para>Expected outcome: The same measure everywhere.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HexSpan
{
    /// <summary>Measures a hex's width across its flats.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the mean distance of the corners, so a hex that the projection stretches still gets one number. A corner on the other side of the 180th meridian is brought back beside the center.</para>
    /// <para>When to use: Once for each hex that carries a mark, and once for the close view.</para>
    /// <para>Expected outcome: The center and the span, in world units.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null frame.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="cell">The hex.</param>
    public static (WorldPoint Center, double Span) Of(SurfaceFrame frame, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(frame);
        WorldPoint center = frame.WorldAt(HexGrid.Center(cell));
        ImmutableArray<LatLng> ring = HexGrid.Boundary(cell);
        double total = 0.0;
        foreach (LatLng corner in ring)
        {
            WorldPoint at = frame.WorldAt(corner);
            double dx = at.X - center.X;
            if (frame.Wraps)
            {
                dx -= Math.Round(dx / frame.WorldWidth) * frame.WorldWidth;
            }

            double dz = at.Z - center.Z;
            total += Math.Sqrt((dx * dx) + (dz * dz));
        }

        return (center, total / ring.Length * Math.Sqrt(3.0));
    }

    /// <summary>Measures the median span of a map's hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The detail view uses it when the middle of the view holds no hex of the map, and so the stretched hexes near the poles do not set the limits.</para>
    /// <para>When to use: Once when a map is built.</para>
    /// <para>Expected outcome: The span of the middle hex when ordered by span, or 0 for no cells.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null frame.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="cells">The hexes.</param>
    public static double Median(SurfaceFrame frame, IEnumerable<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(frame);
        double[] spans = [.. cells.Select(cell => Of(frame, cell).Span).Order()];
        return spans.Length == 0 ? 0.0 : spans[spans.Length / 2];
    }
}
