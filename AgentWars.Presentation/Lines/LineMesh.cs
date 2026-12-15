using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Lines;

/// <summary>Builds the ribbon of a tile.</summary>
/// <remarks>
/// <para>Purpose: Turns the pieces of a tile into points at most 0.3 units apart, lifted onto the ground, so that the ribbon follows the relief. The distance along the line goes on across a tile's edge, because every piece starts at its own distance.</para>
/// <para>When to use: On a worker, for each tile that comes near the camera.</para>
/// <para>Expected outcome: The arrays of <see cref="LineMeshData"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LineMesh
{
    /// <summary>The largest distance between two points of a ribbon, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: The relief changes over a distance of this order, so a ribbon with points farther apart would cut through hills.</para>
    /// <para>When to use: By <see cref="Build"/> and by tests.</para>
    /// <para>Expected outcome: 0.3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MaxSpacing = 0.3;

    /// <summary>How far above the ground a ribbon lies, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the ribbon off the ground, so it does not flicker where the two meet. The hex marks lie over it by the order of drawing, not by height.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 0.3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double Lift = 0.3;

    /// <summary>Builds the ribbon of one tile.</summary>
    /// <remarks>
    /// <para>Purpose: Subdivides each segment, finds each point's direction from its neighbors, and makes two vertices and a quad for each step.</para>
    /// <para>When to use: For each tile that is near the camera.</para>
    /// <para>Expected outcome: The arrays, with nothing for a tile with no pieces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground, for the heights.</param>
    /// <param name="tile">The tile.</param>
    public static LineMeshData Build(DrawnGround ground, LineTile tile)
    {
        List<float> positions = [];
        List<float> along = [];
        List<float> sides = [];
        List<float> directions = [];
        List<int> indices = [];
        List<int> counts = [];
        foreach (LinePiece piece in tile.Pieces)
        {
            List<(double X, double Z, double Along)> points = Dense(piece);
            if (points.Count < 2)
            {
                continue;
            }

            int first = positions.Count / 3;
            for (int index = 0; index < points.Count; index++)
            {
                (double x, double z, double distance) = points[index];
                (double dx, double dz) = Direction(points, index);
                float height = (float)(ground.HeightAt(x, z) + Lift);
                foreach (float side in new[] { -1f, 1f })
                {
                    positions.AddRange([(float)x, height, (float)z]);
                    along.Add((float)distance);
                    sides.Add(side);
                    directions.AddRange([(float)dx, (float)dz]);
                }
            }

            for (int index = 0; index < points.Count - 1; index++)
            {
                int a = first + (index * 2);
                indices.AddRange([a, a + 1, a + 2, a + 1, a + 3, a + 2]);
            }

            counts.Add(points.Count);
        }

        return new LineMeshData([.. positions], [.. along], [.. sides], [.. directions], [.. indices], [.. counts]);
    }

    /// <summary>Subdivides a piece into points at most <see cref="MaxSpacing"/> apart.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the ribbon enough points to follow the relief, with the distance along the line at each.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The piece's own points and the ones between them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="piece">The piece.</param>
    private static List<(double X, double Z, double Along)> Dense(LinePiece piece)
    {
        List<(double X, double Z, double Along)> points = [];
        double distance = piece.StartDistance;
        for (int index = 0; index < piece.Points.Length; index++)
        {
            WorldPoint point = piece.Points[index];
            if (index == 0)
            {
                points.Add((point.X, point.Z, distance));
                continue;
            }

            WorldPoint before = piece.Points[index - 1];
            double length = Math.Sqrt(Math.Pow(point.X - before.X, 2) + Math.Pow(point.Z - before.Z, 2));
            int steps = Math.Max(1, (int)Math.Ceiling(length / MaxSpacing));
            for (int step = 1; step <= steps; step++)
            {
                double fraction = (double)step / steps;
                double x = step == steps ? point.X : before.X + ((point.X - before.X) * fraction);
                double z = step == steps ? point.Z : before.Z + ((point.Z - before.Z) * fraction);
                points.Add((x, z, distance + (length * fraction)));
            }

            distance += length;
        }

        return points;
    }

    /// <summary>Gives the direction of the line at a point.</summary>
    /// <remarks>
    /// <para>Purpose: The direction before and after the point, added and made a unit vector, so that a corner has one direction for both of its sides.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A unit vector on the ground. A point that turns back on itself takes the direction after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points of the piece.</param>
    /// <param name="index">The point.</param>
    private static (double X, double Z) Direction(List<(double X, double Z, double Along)> points, int index)
    {
        (double inX, double inZ) = index > 0 ? Unit(points[index - 1], points[index]) : (0.0, 0.0);
        (double outX, double outZ) = index < points.Count - 1 ? Unit(points[index], points[index + 1]) : (0.0, 0.0);
        double x = inX + outX;
        double z = inZ + outZ;
        double length = Math.Sqrt((x * x) + (z * z));
        if (length < 1e-9)
        {
            return (outX != 0.0 || outZ != 0.0) ? (outX, outZ) : (inX, inZ);
        }

        return (x / length, z / length);
    }

    /// <summary>Gives the unit vector from one point to the next.</summary>
    /// <remarks>
    /// <para>Purpose: The direction of one step.</para>
    /// <para>When to use: By <see cref="Direction"/>.</para>
    /// <para>Expected outcome: A unit vector, or zero for two equal points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The first point.</param>
    /// <param name="to">The second point.</param>
    private static (double X, double Z) Unit((double X, double Z, double Along) from, (double X, double Z, double Along) to)
    {
        double dx = to.X - from.X;
        double dz = to.Z - from.Z;
        double length = Math.Sqrt((dx * dx) + (dz * dz));
        return length < 1e-12 ? (0.0, 0.0) : (dx / length, dz / length);
    }
}
