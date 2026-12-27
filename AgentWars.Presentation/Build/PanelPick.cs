using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Build;

/// <summary>Tells where a ray through the screen meets a panel's face.</summary>
/// <remarks>
/// <para>Purpose: A press belongs to the panel that is nearest along the ray, and only where the ray meets its face, so overlapping panels of neighboring hexes and the pieces in front of them are told apart.</para>
/// <para>When to use: By the panel layer for the pointer.</para>
/// <para>Expected outcome: The distance along the ray, or null when the ray misses the face.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PanelPick
{
    /// <summary>Gives the distance to a face.</summary>
    /// <param name="ray">The ray from the camera, with a direction of length 1.</param>
    /// <param name="corners">The face's four corners in order round it, as <see cref="PanelGeometry.FaceCorners"/> gives them.</param>
    public static double? Hit(GroundRayStart ray, ImmutableArray<(double X, double Y, double Z)> corners)
    {
        var origin = (ray.OriginX, ray.OriginY, ray.OriginZ);
        var direction = (ray.DirectionX, ray.DirectionY, ray.DirectionZ);

        // A face is a flat rectangle, so two triangles cover it.
        return Triangle(origin, direction, (corners[0], corners[1], corners[2])) ?? Triangle(origin, direction, (corners[0], corners[2], corners[3]));
    }

    /// <summary>The distance at which a ray passes through a triangle, or null.</summary>
    private static double? Triangle(
        (double X, double Y, double Z) origin,
        (double X, double Y, double Z) direction,
        ((double X, double Y, double Z) A, (double X, double Y, double Z) B, (double X, double Y, double Z) C) triangle)
    {
        var first = Minus(triangle.B, triangle.A);
        var second = Minus(triangle.C, triangle.A);
        var across = Cross(direction, second);
        double determinant = Dot(first, across);
        if (Math.Abs(determinant) < 1e-12)
        {
            return null;
        }

        var from = Minus(origin, triangle.A);
        double u = Dot(from, across) / determinant;
        var turned = Cross(from, first);
        double v = Dot(direction, turned) / determinant;
        double distance = Dot(second, turned) / determinant;
        return u >= 0.0 && v >= 0.0 && u + v <= 1.0 && distance >= 0.0 ? distance : null;
    }

    /// <summary>Subtracts one vector from another.</summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The vector taken away.</param>
    /// <returns>The difference.</returns>
    private static (double X, double Y, double Z) Minus((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    /// <summary>Gives the dot product of two vectors.</summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The product.</returns>
    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    /// <summary>Gives the cross product of two vectors.</summary>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    /// <returns>The product.</returns>
    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b) =>
        ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
}
