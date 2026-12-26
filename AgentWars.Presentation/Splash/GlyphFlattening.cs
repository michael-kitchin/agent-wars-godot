using System.Collections.Immutable;

namespace AgentWars.Presentation.Splash;

/// <summary>Turns a glyph's contour with curves into straight segments.</summary>
/// <remarks>
/// <para>Purpose: A mesh needs polygons, and a font's outline holds conic and cubic curves.</para>
/// <para>When to use: On each contour before <see cref="ChamferedLetters.Build"/>.</para>
/// <para>Expected outcome: A closed polygon within the tolerance of the outline, with no repeated point.</para>
/// <para>Exceptions: <see cref="Flatten"/> refuses a tolerance of 0 or less.</para>
/// </remarks>
public static class GlyphFlattening
{
    /// <summary>The most times that a curve is halved, a guard against a tolerance far below the size of the outline.</summary>
    private const int MostHalvings = 16;

    /// <summary>Two points nearer than this are one.</summary>
    private const double Same = 1e-9;

    /// <summary>Flattens one contour.</summary>
    /// <remarks>
    /// <para>Purpose: Two conic points in a row have an implied on-curve point midway between them, as TrueType defines it.</para>
    /// <para>When to use: Once for each contour.</para>
    /// <para>Expected outcome: The polygon's corners in order. The closing point is not repeated.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a tolerance of 0 or less.</para>
    /// </remarks>
    /// <param name="contour">The contour.</param>
    /// <param name="tolerance">How far a segment may lie from its curve.</param>
    /// <returns>The polygon.</returns>
    public static ImmutableArray<(double X, double Y)> Flatten(GlyphContour contour, double tolerance)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tolerance);
        ImmutableArray<(double X, double Y, GlyphPointKind Kind)> points = WithImpliedPoints(contour.Points);
        int start = -1;
        for (int index = 0; index < points.Length && start < 0; index++)
        {
            start = points[index].Kind == GlyphPointKind.OnCurve ? index : -1;
        }

        if (start < 0)
        {
            return [];
        }

        var flat = new List<(double X, double Y)> { (points[start].X, points[start].Y) };
        var controls = new List<(double X, double Y)>(2);
        for (int step = 1; step <= points.Length; step++)
        {
            (double x, double y, GlyphPointKind kind) = points[(start + step) % points.Length];
            if (kind != GlyphPointKind.OnCurve)
            {
                controls.Add((x, y));
                continue;
            }

            AddSegment(flat, controls, (x, y), tolerance);
            controls.Clear();
        }

        return WithoutRepeats(flat);
    }

    /// <summary>Adds the point midway between two conic points that follow each other.</summary>
    /// <remarks>
    /// <para>Purpose: Makes every conic curve have one control point between two on-curve points.</para>
    /// <para>When to use: Before the contour is walked.</para>
    /// <para>Expected outcome: The same outline with the implied points written out, also across the closing edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The contour's points.</param>
    /// <returns>The points with the implied ones.</returns>
    private static ImmutableArray<(double X, double Y, GlyphPointKind Kind)> WithImpliedPoints(ImmutableArray<(double X, double Y, GlyphPointKind Kind)> points)
    {
        var all = ImmutableArray.CreateBuilder<(double X, double Y, GlyphPointKind Kind)>();
        for (int index = 0; index < points.Length; index++)
        {
            (double X, double Y, GlyphPointKind Kind) here = points[index];
            (double X, double Y, GlyphPointKind Kind) next = points[(index + 1) % points.Length];
            all.Add(here);
            if (here.Kind == GlyphPointKind.Conic && next.Kind == GlyphPointKind.Conic)
            {
                all.Add(((here.X + next.X) / 2.0, (here.Y + next.Y) / 2.0, GlyphPointKind.OnCurve));
            }
        }

        return all.ToImmutable();
    }

    /// <summary>Adds the points of one segment after its first.</summary>
    /// <remarks>
    /// <para>Purpose: A line, a conic or a cubic, by the number of control points. A conic is raised to the equal cubic, so one halving rule covers both.</para>
    /// <para>When to use: At each on-curve point of the walk.</para>
    /// <para>Expected outcome: The segment's points appended, ending at <paramref name="to"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flat">The polygon so far, ending where the segment starts.</param>
    /// <param name="controls">The control points between the two ends.</param>
    /// <param name="to">The segment's end.</param>
    /// <param name="tolerance">How far a segment may lie from its curve.</param>
    private static void AddSegment(List<(double X, double Y)> flat, List<(double X, double Y)> controls, (double X, double Y) to, double tolerance)
    {
        (double X, double Y) from = flat[^1];
        if (controls.Count == 0)
        {
            flat.Add(to);
        }
        else if (controls.Count == 1)
        {
            (double X, double Y) c = controls[0];
            (double X, double Y) first = (from.X + ((c.X - from.X) * 2.0 / 3.0), from.Y + ((c.Y - from.Y) * 2.0 / 3.0));
            (double X, double Y) second = (to.X + ((c.X - to.X) * 2.0 / 3.0), to.Y + ((c.Y - to.Y) * 2.0 / 3.0));
            Halve(flat, new Cubic(from, first, second, to), tolerance, 0);
        }
        else
        {
            Halve(flat, new Cubic(from, controls[0], controls[1], to), tolerance, 0);
        }
    }

    /// <summary>Halves a cubic curve until its control points are within the tolerance of its chord.</summary>
    /// <remarks>
    /// <para>Purpose: A curve lies inside the hull of its control points, so a near-straight one is a safe segment.</para>
    /// <para>When to use: For each curve.</para>
    /// <para>Expected outcome: Points on the curve appended, the start excluded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flat">The polygon so far.</param>
    /// <param name="curve">The curve.</param>
    /// <param name="tolerance">How far a segment may lie from its curve.</param>
    /// <param name="depth">The halvings so far.</param>
    private static void Halve(List<(double X, double Y)> flat, Cubic curve, double tolerance, int depth)
    {
        if (depth >= MostHalvings || (DistanceToChord(curve.First, curve) <= tolerance && DistanceToChord(curve.Second, curve) <= tolerance))
        {
            flat.Add(curve.To);
            return;
        }

        (double X, double Y) a = Middle(curve.From, curve.First);
        (double X, double Y) b = Middle(curve.First, curve.Second);
        (double X, double Y) c = Middle(curve.Second, curve.To);
        (double X, double Y) d = Middle(a, b);
        (double X, double Y) e = Middle(b, c);
        (double X, double Y) half = Middle(d, e);
        Halve(flat, new Cubic(curve.From, a, d, half), tolerance, depth + 1);
        Halve(flat, new Cubic(half, e, c, curve.To), tolerance, depth + 1);
    }

    /// <summary>Gets the distance from a point to the segment between a curve's ends.</summary>
    /// <remarks>
    /// <para>Purpose: The flatness test.</para>
    /// <para>When to use: By <see cref="Halve"/>.</para>
    /// <para>Expected outcome: The distance to the segment, not to its endless line, so a curve that folds back is halved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point.</param>
    /// <param name="curve">The curve.</param>
    /// <returns>The distance.</returns>
    private static double DistanceToChord((double X, double Y) point, Cubic curve)
    {
        double dx = curve.To.X - curve.From.X;
        double dy = curve.To.Y - curve.From.Y;
        double squared = (dx * dx) + (dy * dy);
        double along = squared < Same ? 0.0 : Math.Clamp((((point.X - curve.From.X) * dx) + ((point.Y - curve.From.Y) * dy)) / squared, 0.0, 1.0);
        double x = point.X - (curve.From.X + (along * dx));
        double y = point.Y - (curve.From.Y + (along * dy));
        return Math.Sqrt((x * x) + (y * y));
    }

    /// <summary>Gets the point midway between two points.</summary>
    /// <remarks>
    /// <para>Purpose: The step of the halving.</para>
    /// <para>When to use: By <see cref="Halve"/>.</para>
    /// <para>Expected outcome: The middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">One point.</param>
    /// <param name="b">The other.</param>
    /// <returns>The middle.</returns>
    private static (double X, double Y) Middle((double X, double Y) a, (double X, double Y) b) => ((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0);

    /// <summary>Drops points that repeat the one before them, and the closing repeat of the first.</summary>
    /// <remarks>
    /// <para>Purpose: A zero-length edge has no direction for a wall.</para>
    /// <para>When to use: Once the contour is walked.</para>
    /// <para>Expected outcome: The polygon without repeats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points.</param>
    /// <returns>The polygon.</returns>
    private static ImmutableArray<(double X, double Y)> WithoutRepeats(List<(double X, double Y)> points)
    {
        var kept = new List<(double X, double Y)>();
        foreach ((double X, double Y) point in points)
        {
            if (kept.Count == 0 || Math.Abs(kept[^1].X - point.X) > Same || Math.Abs(kept[^1].Y - point.Y) > Same)
            {
                kept.Add(point);
            }
        }

        while (kept.Count > 1 && Math.Abs(kept[^1].X - kept[0].X) <= Same && Math.Abs(kept[^1].Y - kept[0].Y) <= Same)
        {
            kept.RemoveAt(kept.Count - 1);
        }

        return [.. kept];
    }

    /// <summary>One cubic curve.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the halving within the argument limit.</para>
    /// <para>When to use: By <see cref="Halve"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="From">The start.</param>
    /// <param name="First">The first control point.</param>
    /// <param name="Second">The second control point.</param>
    /// <param name="To">The end.</param>
    private readonly record struct Cubic((double X, double Y) From, (double X, double Y) First, (double X, double Y) Second, (double X, double Y) To);
}
