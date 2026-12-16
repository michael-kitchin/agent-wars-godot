using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>Lifts a route line into the arc of a flight.</summary>
/// <remarks>
/// <para>Purpose: Flights, strikes and missiles leave the ground. Their lines rise in a parabola over the straight chord from the first point to the last, and their coins follow the same curve. Ground routes keep the relief. The ends do not move, and no point ever lies below the ground.</para>
/// <para>When to use: When a flight's line is built, and when a flying coin is placed.</para>
/// <para>Expected outcome: The same points with the heights raised. The peak is 0.22 of the chord, between 4 and 24 world units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FlightArc
{
    /// <summary>The share of the chord that the peak is.</summary>
    public const double PeakShare = 0.22;

    /// <summary>The lowest peak, in world units.</summary>
    public const double MinPeak = 4.0;

    /// <summary>The highest peak, in world units.</summary>
    public const double MaxPeak = 24.0;

    /// <summary>Gives the peak height for a chord.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the line and the coin.</para>
    /// <para>When to use: By <see cref="Raise"/> and <see cref="HeightAt"/>.</para>
    /// <para>Expected outcome: A number from <see cref="MinPeak"/> to <see cref="MaxPeak"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chord">The straight distance from the start to the end in the XZ plane.</param>
    public static double PeakOf(double chord) => Math.Clamp(PeakShare * chord, MinPeak, MaxPeak);

    /// <summary>Gives the height of the arc above its chord.</summary>
    /// <remarks>
    /// <para>Purpose: A flying coin lifts by this much over the straight line between its ground points.</para>
    /// <para>When to use: When a flying coin is placed.</para>
    /// <para>Expected outcome: 0 at both ends and the peak at the middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fraction">How far along the flight, from 0 to 1.</param>
    /// <param name="chord">The straight distance from the start to the end in the XZ plane.</param>
    public static double HeightAt(double fraction, double chord)
    {
        double s = Math.Clamp(fraction, 0.0, 1.0);
        return PeakOf(chord) * 4.0 * s * (1.0 - s);
    }

    /// <summary>Gives the straight distance of a route from its first point to its last.</summary>
    /// <remarks>
    /// <para>Purpose: The chord of the arc, true across the wrapping seam.</para>
    /// <para>When to use: By <see cref="Raise"/>, and by callers that place coins along the same route.</para>
    /// <para>Expected outcome: The distance in the XZ plane, 0 for no parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The route's parts.</param>
    /// <param name="worldWidth">The world's width.</param>
    public static double ChordOf(ImmutableArray<RoutePart> parts, double worldWidth)
    {
        if (parts.IsDefaultOrEmpty)
        {
            return 0.0;
        }

        RoutePart first = parts[0];
        RoutePart last = parts[^1];
        (double X, double Y, double Z) start = first.Points[0];
        (double X, double Y, double Z) end = last.Points[^1];
        double dx = (end.X + (last.WidthsFromHome * worldWidth)) - (start.X + (first.WidthsFromHome * worldWidth));
        double dz = end.Z - start.Z;
        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    /// <summary>Gives the straight distance between two hexes' centers on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The chord of a flying coin's arc, which is the chord of the line that <see cref="Raise"/> lifts. Across the wrapping seam it takes the shorter way round.</para>
    /// <para>When to use: When a flying coin is placed.</para>
    /// <para>Expected outcome: The distance in the XZ plane.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="from">The hex that the flight starts in.</param>
    /// <param name="to">The hex that it ends in.</param>
    public static double ChordBetween(SurfaceFrame frame, AgentWars.Core.Geometry.HexCell from, AgentWars.Core.Geometry.HexCell to)
    {
        ArgumentNullException.ThrowIfNull(frame);
        WorldPoint start = frame.WorldAt(AgentWars.Core.Geometry.HexGrid.Center(from));
        WorldPoint end = frame.WorldAt(AgentWars.Core.Geometry.HexGrid.Center(to));
        double dx = end.X - start.X;
        if (frame.Wraps)
        {
            dx -= Math.Round(dx / frame.WorldWidth) * frame.WorldWidth;
        }

        double dz = end.Z - start.Z;
        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    /// <summary>Raises a route into an arc.</summary>
    /// <remarks>
    /// <para>Purpose: Each point's height becomes the larger of the arc's and its own ground height, where the arc runs from the first point's height to the last point's, with the parabola over it.</para>
    /// <para>When to use: For flight lines, after <see cref="RouteLine.Build(DrawnGround, IReadOnlyList{AgentWars.Core.Geometry.HexCell})"/>.</para>
    /// <para>Expected outcome: The same parts and points. The first and last points keep their heights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The route's parts.</param>
    /// <param name="worldWidth">The world's width, which puts a part's X back where the line really is.</param>
    public static ImmutableArray<RoutePart> Raise(ImmutableArray<RoutePart> parts, double worldWidth)
    {
        double chord = ChordOf(parts, worldWidth);
        if (chord <= 0.0)
        {
            return parts;
        }

        double total = 0.0;
        double previousX = 0.0;
        double previousZ = 0.0;
        bool started = false;
        foreach (RoutePart part in parts)
        {
            foreach ((double x, _, double z) in part.Points)
            {
                double ux = x + (part.WidthsFromHome * worldWidth);
                if (started)
                {
                    total += Math.Sqrt(Math.Pow(ux - previousX, 2) + Math.Pow(z - previousZ, 2));
                }

                (previousX, previousZ, started) = (ux, z, true);
            }
        }

        if (total <= 0.0)
        {
            return parts;
        }

        double y0 = parts[0].Points[0].Y;
        double y1 = parts[^1].Points[^1].Y;
        double peak = PeakOf(chord);
        double along = 0.0;
        started = false;
        ImmutableArray<RoutePart>.Builder raised = ImmutableArray.CreateBuilder<RoutePart>(parts.Length);
        foreach (RoutePart part in parts)
        {
            ImmutableArray<(double X, double Y, double Z)>.Builder points = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>(part.Points.Length);
            foreach ((double x, double y, double z) in part.Points)
            {
                double ux = x + (part.WidthsFromHome * worldWidth);
                if (started)
                {
                    along += Math.Sqrt(Math.Pow(ux - previousX, 2) + Math.Pow(z - previousZ, 2));
                }

                (previousX, previousZ, started) = (ux, z, true);
                double s = Math.Clamp(along / total, 0.0, 1.0);
                double arc = y0 + ((y1 - y0) * s) + (peak * 4.0 * s * (1.0 - s));
                points.Add((x, Math.Max(arc, y), z));
            }

            raised.Add(part with { Points = points.MoveToImmutable() });
        }

        return raised.MoveToImmutable();
    }
}
