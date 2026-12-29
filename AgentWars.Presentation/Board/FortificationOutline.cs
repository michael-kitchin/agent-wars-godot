using System.Collections.Immutable;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>The fortification level of a hex, and the corners of its outline.</summary>
/// <remarks>
/// <para>Purpose: The level and the edge finder port the reference's <c>fortificationTickGeometry.ts</c>, so a hex has the level that the reference draws as ticks on each edge, and <see cref="FortificationWalls"/> stands its walls on the same corners.</para>
/// <para>When to use: When the marks of a board are made, and when a wall's parts are worked out from a hex's boundary points in a plane.</para>
/// <para>Expected outcome: A level from the share that is fortified, and the edges of a boundary. Points grow right and down, as on a screen, so a clockwise ring has a positive area.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FortificationOutline
{
    /// <summary>The highest fortification level.</summary>
    /// <remarks>
    /// <para>Purpose: A fully fortified hex has it.</para>
    /// <para>When to use: When clamping a share.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxLevel = 4;

    /// <summary>The distance below which two boundary points are one corner.</summary>
    /// <remarks>
    /// <para>Purpose: A ring that repeats its first point would invent a zero-length edge.</para>
    /// <para>When to use: By <see cref="Edges"/>.</para>
    /// <para>Expected outcome: 0.5 units of the plane.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double DuplicateDistance = 0.5;

    /// <summary>Gives the fortification level of a partly fortified hex.</summary>
    /// <remarks>
    /// <para>Purpose: 1 at 1 to 25 percent of the intact city, 2 at 26 to 50, 3 at 51 to 75 and 4 above.</para>
    /// <para>When to use: When a board's marks are made.</para>
    /// <para>Expected outcome: 0 to <see cref="MaxLevel"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fortified">How many of the hex's city cells are fortified.</param>
    /// <param name="intactCityCells">How many city cells the hex had at the start.</param>
    public static int Level(int fortified, int intactCityCells)
    {
        if (fortified <= 0)
        {
            return 0;
        }

        int intact = Math.Max(intactCityCells, fortified);
        int level = (int)Math.Ceiling((double)MaxLevel * fortified / intact);
        return Math.Min(MaxLevel, Math.Max(1, level));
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

}
