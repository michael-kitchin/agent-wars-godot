using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Orders;

/// <summary>The two strokes of the X that marks a hex that cannot be ordered.</summary>
/// <remarks>
/// <para>Purpose: The reference draws a cross of 16 px on the hovered hex when any selected unit cannot take the order. A hex on the 3D map is about 60 px wide at its opening view, so each arm reaches a quarter of the hex's radius from its center.</para>
/// <para>When to use: By the order layer, once for the hex of <see cref="HoverRoute.InvalidAt"/>.</para>
/// <para>Expected outcome: Two strokes of two points, crossing at the hex's center, whose arms run diagonally north and south.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class InvalidCross
{
    /// <summary>How far each arm reaches, as a share of the hex's radius.</summary>
    public const double ArmShare = 0.25;

    /// <summary>Gives the strokes of the cross on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Works the strokes out in degrees, widening the longitude arms by the latitude so that they look square on the ground.</para>
    /// <para>When to use: When the hovered hex changes to one that cannot be ordered.</para>
    /// <para>Expected outcome: Two strokes of two points each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public static ImmutableArray<ImmutableArray<LatLng>> Strokes(HexCell cell)
    {
        LatLng center = HexGrid.Center(cell);
        double radius = HexGrid.Boundary(cell).Max(vertex => Math.Abs(vertex.Latitude - center.Latitude));
        double arm = radius * ArmShare;
        double cosine = Math.Max(Math.Cos(center.Latitude * Math.PI / 180.0), 0.05);
        double across = arm / cosine;
        LatLng At(double north, double east) => new(center.Latitude + north, center.Longitude + east);
        return
        [
            [At(-arm, -across), At(arm, across)],
            [At(-arm, across), At(arm, -across)],
        ];
    }
}
