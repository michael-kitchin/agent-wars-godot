namespace AgentWars.Presentation.Surface;

/// <summary>Finds where a ray meets a piece.</summary>
/// <remarks>
/// <para>Purpose: A press lands on the piece's visible solid: the upright cylinder of the stack, and the cylinders of its tabs, grown by the shape's scale about the underside.</para>
/// <para>When to use: For each piece under a press or the pointer. The nearer hit wins.</para>
/// <para>Expected outcome: The distance along the ray, or null when the ray misses.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PiecePick
{
    /// <summary>Gives the distance to the first hit on a piece.</summary>
    /// <param name="ray">The ray from the camera.</param>
    /// <param name="shape">The piece.</param>
    public static double? Hit(GroundRayStart ray, PieceShape shape)
    {
        double? nearest = Cylinder(ray, (shape.X, shape.Z), PieceGeometry.Radius * shape.Scale, (shape.Y, shape.Y + (PieceGeometry.StackHeight(shape.Layers) * shape.Scale)));
        if (shape.CountTab)
        {
            nearest = Nearer(nearest, Tab(ray, shape, PieceGeometry.CountTabCenter(shape.Layers)));
        }

        for (int index = 0; index < shape.MarkerTabs; index++)
        {
            nearest = Nearer(nearest, Tab(ray, shape, PieceGeometry.MarkerTabCenter(shape.Layers, index)));
        }

        return nearest;
    }

    /// <summary>The smaller of two distances, either of which may be missing.</summary>
    private static double? Nearer(double? first, double? second) => first is null || second < first ? second ?? first : first;

    /// <summary>The distance to a tab, placed by the piece's turn.</summary>
    private static double? Tab(GroundRayStart ray, PieceShape shape, (double X, double Y, double Z) local)
    {
        (double x, double z) = CameraPose.Rotate(local.X * shape.Scale, local.Z * shape.Scale, shape.YawDegrees);
        double middle = shape.Y + (local.Y * shape.Scale);
        double half = PieceGeometry.TabThickness * shape.Scale / 2.0;
        return Cylinder(ray, (shape.X + x, shape.Z + z), PieceGeometry.TabRadius * shape.Scale, (middle - half, middle + half));
    }

    /// <summary>The distance to an upright cylinder with closed ends.</summary>
    private static double? Cylinder(GroundRayStart ray, (double X, double Z) axis, double radius, (double Low, double High) heights)
    {
        double px = ray.OriginX - axis.X;
        double pz = ray.OriginZ - axis.Z;
        double a = (ray.DirectionX * ray.DirectionX) + (ray.DirectionZ * ray.DirectionZ);
        double b = 2.0 * ((px * ray.DirectionX) + (pz * ray.DirectionZ));
        double c = (px * px) + (pz * pz) - (radius * radius);

        // The span of the ray inside the endless cylinder, then cut to the span between the two ends.
        double enter = double.NegativeInfinity;
        double leave = double.PositiveInfinity;
        if (a > 1e-12)
        {
            double under = (b * b) - (4.0 * a * c);
            if (under < 0.0)
            {
                return null;
            }

            double root = Math.Sqrt(under);
            enter = (-b - root) / (2.0 * a);
            leave = (-b + root) / (2.0 * a);
        }
        else if (c > 0.0)
        {
            return null;
        }

        if (Math.Abs(ray.DirectionY) > 1e-12)
        {
            double first = (heights.Low - ray.OriginY) / ray.DirectionY;
            double second = (heights.High - ray.OriginY) / ray.DirectionY;
            enter = Math.Max(enter, Math.Min(first, second));
            leave = Math.Min(leave, Math.Max(first, second));
        }
        else if (ray.OriginY < heights.Low || ray.OriginY > heights.High)
        {
            return null;
        }

        if (leave < enter || leave < 0.0)
        {
            return null;
        }

        double length = Math.Sqrt(a + (ray.DirectionY * ray.DirectionY));
        return Math.Max(0.0, enter) * length;
    }
}
