using System.Collections.Immutable;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>Works out the inward ticks that mark a fortified hex.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>fortificationTickGeometry.ts</c>, so a fortified hex shows the same ticks.</para>
/// <para>When to use: When the mark layer builds a hex's ticks, from the hex's boundary points in a plane.</para>
/// <para>Expected outcome: A count of ticks per edge from the share that is fortified, and the tick segments for a boundary. Points grow right and down, as on a screen, so a clockwise ring has a positive area.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FortificationTicks
{
    /// <summary>The most ticks that one edge shows.</summary>
    /// <remarks>
    /// <para>Purpose: A fully fortified hex uses this many on every side.</para>
    /// <para>When to use: When clamping a share.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxPerEdge = 4;

    /// <summary>The distance below which two boundary points are one corner.</summary>
    /// <remarks>
    /// <para>Purpose: A ring that repeats its first point would invent a zero-length edge.</para>
    /// <para>When to use: By <see cref="Edges"/>.</para>
    /// <para>Expected outcome: 0.5 units of the plane.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double DuplicateDistance = 0.5;

    /// <summary>Gives the number of ticks on each edge of a partly fortified hex.</summary>
    /// <remarks>
    /// <para>Purpose: One tick at 1 to 25 percent of the intact city, two at 26 to 50, three at 51 to 75 and four above.</para>
    /// <para>When to use: Once per fortified hex when the board is built.</para>
    /// <para>Expected outcome: 0 when nothing is fortified, else a value from 1 to 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fortified">How many of the hex's city cells are fortified.</param>
    /// <param name="intactCityCells">How many city cells the hex had at the start.</param>
    public static int PerEdge(int fortified, int intactCityCells)
    {
        if (fortified <= 0)
        {
            return 0;
        }

        int intact = Math.Max(intactCityCells, fortified);
        int ticks = (int)Math.Ceiling((double)MaxPerEdge * fortified / intact);
        return Math.Min(MaxPerEdge, Math.Max(1, ticks));
    }

    /// <summary>Splits a boundary into the edges between its sharpest corners.</summary>
    /// <remarks>
    /// <para>Purpose: A projected hex ring can hold extra points along an edge, so the real corners are the points where the ring turns most.</para>
    /// <para>When to use: By <see cref="Segments"/>.</para>
    /// <para>Expected outcome: Clockwise edges, each from one chosen corner to the next, starting from the northernmost corner (westernmost on a tie). Empty for fewer than three points or no corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The boundary ring.</param>
    /// <param name="cornerCount">How many corners to keep, 6 for a hex and 5 for a pentagon.</param>
    public static ImmutableArray<ImmutableArray<PlanePoint>> Edges(IEnumerable<PlanePoint> points, int cornerCount)
    {
        List<PlanePoint> ring = DropDuplicates(points);
        if (ring.Count < 3)
        {
            return [];
        }

        if (SignedArea(ring) < 0)
        {
            ring.Reverse();
        }

        int count = ring.Count;
        (int Index, double Angle)[] ranked = [.. Enumerable.Range(0, count).Select(index => (index, TurnAngle(ring[(index - 1 + count) % count], ring[index], ring[(index + 1) % count])))];
        Array.Sort(ranked, (left, right) => right.Angle != left.Angle ? right.Angle.CompareTo(left.Angle) : left.Index.CompareTo(right.Index));
        int[] chosen = [.. ranked.Take(Math.Min(Math.Max(0, cornerCount), count)).Select(entry => entry.Index).Order()];
        if (chosen.Length == 0)
        {
            return [];
        }

        int start = 0;
        for (int slot = 1; slot < chosen.Length; slot++)
        {
            PlanePoint point = ring[chosen[slot]];
            PlanePoint best = ring[chosen[start]];
            if (point.Y < best.Y || (point.Y == best.Y && point.X < best.X))
            {
                start = slot;
            }
        }

        int[] ordered = [.. chosen.Skip(start), .. chosen.Take(start)];
        ImmutableArray<ImmutableArray<PlanePoint>>.Builder edges = ImmutableArray.CreateBuilder<ImmutableArray<PlanePoint>>();
        for (int slot = 0; slot < ordered.Length; slot++)
        {
            int to = ordered[(slot + 1) % ordered.Length];
            List<PlanePoint> edge = [];
            int index = ordered[slot];
            while (true)
            {
                edge.Add(ring[index]);
                if (index == to || edge.Count > count)
                {
                    break;
                }

                index = (index + 1) % count;
            }

            edges.Add([.. edge]);
        }

        return edges.ToImmutable();
    }

    /// <summary>Places the ticks along every edge of a boundary.</summary>
    /// <remarks>
    /// <para>Purpose: Evenly spaced ticks on each edge, each pointing toward the middle of the corners.</para>
    /// <para>When to use: When the mark layer builds the ticks of one fortified hex.</para>
    /// <para>Expected outcome: One segment for each tick of each edge, or none when the count is 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The boundary ring.</param>
    /// <param name="cornerCount">How many corners the hex has.</param>
    /// <param name="ticksPerEdge">Ticks on each edge, clamped to 0 to 4.</param>
    /// <param name="tickLength">The length of each tick, in the plane's units.</param>
    public static ImmutableArray<TickSegment> Segments(IEnumerable<PlanePoint> points, int cornerCount, int ticksPerEdge, double tickLength)
    {
        int tickCount = Math.Min(MaxPerEdge, Math.Max(0, ticksPerEdge));
        if (tickCount == 0)
        {
            return [];
        }

        ImmutableArray<ImmutableArray<PlanePoint>> edges = Edges(points, cornerCount);
        if (edges.IsEmpty)
        {
            return [];
        }

        PlanePoint center = new(edges.Average(edge => edge[0].X), edges.Average(edge => edge[0].Y));
        ImmutableArray<TickSegment>.Builder segments = ImmutableArray.CreateBuilder<TickSegment>();
        foreach (ImmutableArray<PlanePoint> edge in edges)
        {
            double length = PolylineLength(edge);
            if (length <= 0)
            {
                continue;
            }

            for (int tick = 1; tick <= tickCount; tick++)
            {
                if (PointAlong(edge, length * tick / (tickCount + 1)) is not { } at)
                {
                    continue;
                }

                PlanePoint inward = InwardNormal(at.Dx, at.Dy, at.Point, center);
                segments.Add(new TickSegment(at.Point, new PlanePoint(at.Point.X + (inward.X * tickLength), at.Point.Y + (inward.Y * tickLength))));
            }
        }

        return segments.ToImmutable();
    }

    /// <summary>Drops points that repeat their neighbor.</summary>
    /// <remarks>
    /// <para>Purpose: A repeated closing point would invent a zero-length edge.</para>
    /// <para>When to use: First step of <see cref="Edges"/>.</para>
    /// <para>Expected outcome: A list whose neighbors, and last and first points, are at least <see cref="DuplicateDistance"/> apart.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The boundary ring.</param>
    private static List<PlanePoint> DropDuplicates(IEnumerable<PlanePoint> points)
    {
        List<PlanePoint> kept = [];
        foreach (PlanePoint point in points)
        {
            if (kept.Count > 0 && Distance(kept[^1], point) < DuplicateDistance)
            {
                continue;
            }

            kept.Add(point);
        }

        if (kept.Count > 1 && Distance(kept[0], kept[^1]) < DuplicateDistance)
        {
            kept.RemoveAt(kept.Count - 1);
        }

        return kept;
    }

    /// <summary>Gives twice the signed area of a ring.</summary>
    /// <remarks>
    /// <para>Purpose: A positive value on a plane that grows right and down means the ring runs clockwise.</para>
    /// <para>When to use: By <see cref="Edges"/>.</para>
    /// <para>Expected outcome: The shoelace sum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ring">The ring.</param>
    private static double SignedArea(List<PlanePoint> ring)
    {
        double sum = 0;
        for (int index = 0; index < ring.Count; index++)
        {
            PlanePoint current = ring[index];
            PlanePoint next = ring[(index + 1) % ring.Count];
            sum += (current.X * next.Y) - (next.X * current.Y);
        }

        return sum;
    }

    /// <summary>Gives the size of the turn at a corner.</summary>
    /// <remarks>
    /// <para>Purpose: The corners of a hex are the points where the ring turns most.</para>
    /// <para>When to use: By <see cref="Edges"/>, for each point.</para>
    /// <para>Expected outcome: An angle from 0 to pi.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previous">The point before.</param>
    /// <param name="current">The corner.</param>
    /// <param name="next">The point after.</param>
    private static double TurnAngle(PlanePoint previous, PlanePoint current, PlanePoint next)
    {
        double ax = current.X - previous.X;
        double ay = current.Y - previous.Y;
        double bx = next.X - current.X;
        double by = next.Y - current.Y;
        return Math.Abs(Math.Atan2((ax * by) - (ay * bx), (ax * bx) + (ay * by)));
    }

    /// <summary>Gives the distance between two points.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the duplicate test and the edge lengths.</para>
    /// <para>When to use: By the methods of this class.</para>
    /// <para>Expected outcome: The straight distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">One point.</param>
    /// <param name="to">The other point.</param>
    private static double Distance(PlanePoint from, PlanePoint to) => Math.Sqrt(Math.Pow(to.X - from.X, 2) + Math.Pow(to.Y - from.Y, 2));

    /// <summary>Gives the length of a polyline.</summary>
    /// <remarks>
    /// <para>Purpose: Ticks are spread by the share of an edge's length.</para>
    /// <para>When to use: By <see cref="Segments"/>.</para>
    /// <para>Expected outcome: The sum of the segment lengths.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The polyline.</param>
    private static double PolylineLength(ImmutableArray<PlanePoint> points)
    {
        double length = 0;
        for (int index = 1; index < points.Length; index++)
        {
            length += Distance(points[index - 1], points[index]);
        }

        return length;
    }

    /// <summary>Finds the point at a distance along a polyline, with the direction of its segment.</summary>
    /// <remarks>
    /// <para>Purpose: A tick starts at a share of its edge's length.</para>
    /// <para>When to use: By <see cref="Segments"/>.</para>
    /// <para>Expected outcome: The point and the segment's direction, or null when the polyline has no length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The polyline.</param>
    /// <param name="distanceAlong">The distance from its start.</param>
    private static (PlanePoint Point, double Dx, double Dy)? PointAlong(ImmutableArray<PlanePoint> points, double distanceAlong)
    {
        double remaining = distanceAlong;
        for (int index = 1; index < points.Length; index++)
        {
            PlanePoint from = points[index - 1];
            PlanePoint to = points[index];
            double span = Distance(from, to);
            if (span <= 0)
            {
                continue;
            }

            if (remaining <= span || index == points.Length - 1)
            {
                double share = Math.Min(1, remaining / span);
                return (new PlanePoint(from.X + ((to.X - from.X) * share), from.Y + ((to.Y - from.Y) * share)), to.X - from.X, to.Y - from.Y);
            }

            remaining -= span;
        }

        return null;
    }

    /// <summary>Gives the unit normal of a segment that points toward a center.</summary>
    /// <remarks>
    /// <para>Purpose: Ticks point inward.</para>
    /// <para>When to use: By <see cref="Segments"/>.</para>
    /// <para>Expected outcome: A unit vector on the center's side of the segment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dx">The segment's horizontal direction.</param>
    /// <param name="dy">The segment's vertical direction.</param>
    /// <param name="origin">A point on the segment.</param>
    /// <param name="center">The point that the normal should face.</param>
    private static PlanePoint InwardNormal(double dx, double dy, PlanePoint origin, PlanePoint center)
    {
        double span = Math.Sqrt((dx * dx) + (dy * dy));
        span = span == 0 ? 1 : span;
        double x = -dy / span;
        double y = dx / span;
        return (x * (center.X - origin.X)) + (y * (center.Y - origin.Y)) < 0 ? new PlanePoint(-x, -y) : new PlanePoint(x, y);
    }
}
