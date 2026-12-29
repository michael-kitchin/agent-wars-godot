using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Walks the corners of a model as it is drawn, over the water of a surface.</summary>
/// <remarks>
/// <para>Purpose: The water tests of hints, blocks and heaps check the same thing: the share of water under each corner of the mesh, turned and scaled as the client draws it.</para>
/// <para>When to use: In tests that say that no model stands on water.</para>
/// <para>Expected outcome: The water share at each corner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ModelCorners
{
    /// <summary>Gives the water share under each corner of a model.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each spot.</para>
    /// <para>Expected outcome: One share for each corner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="spot">The spot.</param>
    /// <param name="scale">The world units that one unit of the mesh covers on the ground.</param>
    /// <param name="corners">The corners in the mesh's own units.</param>
    public static IEnumerable<int> WaterUnder(MapSurface surface, HintSpot spot, double scale, IEnumerable<HintPoint> corners)
    {
        SurfaceFrame frame = surface.Frame;
        foreach (HintPoint corner in corners)
        {
            (double across, double along) = (corner.X * spot.StretchX, corner.Z * spot.StretchZ);
            double x = spot.Point.X + (scale * ((across * Math.Cos(spot.Yaw)) + (along * Math.Sin(spot.Yaw))));
            double z = spot.Point.Z + (scale * ((along * Math.Cos(spot.Yaw)) - (across * Math.Sin(spot.Yaw))));
            TexelPoint texel = frame.TexelAt(frame.LatLngAtWorld(x, z));
            yield return surface.WaterAt((int)Math.Floor(texel.Column), (int)Math.Floor(texel.Row));
        }
    }
}
