using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>The triangles of the terrain models that carry lines.</summary>
/// <remarks>
/// <para>Purpose: The lines follow a model's real edges, which are found from its triangles (<see cref="HintEdges"/>), so both live here.</para>
/// <para>When to use: Once for each kind, when the client builds its mesh.</para>
/// <para>Expected outcome: Three corners for each triangle, wound clockwise seen from outside, as the engine's front faces are. Each model has its main size as 1 and its base near y = 0.</para>
/// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a kind without lines.</para>
/// </remarks>
public static class HintMeshData
{
    /// <summary>The farthest that any corner of a heap lies from its middle along the ground, as a share of its size.</summary>
    /// <remarks>
    /// <para>Purpose: A heap may spill a little past its block's square onto a neighbor, which reads as scattered debris, and this limit keeps a shape from growing much past that.</para>
    /// <para>When to use: When a heap shape is written or changed.</para>
    /// <para>Expected outcome: 0.70.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RubbleReach = 0.70;

    /// <summary>The number of heap shapes.</summary>
    /// <remarks>
    /// <para>Purpose: A <c>MultiMesh</c> instance cannot carry its own corners, so heaps differ by taking one of a few meshes.</para>
    /// <para>When to use: When a heap picks its shape, and when every shape is walked.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int RubbleVariants = 4;

    /// <summary>The pieces of each heap of rubble: center x and z, width, depth, height, yaw and tilt, all in the unit footprint, so it reads as pieces and not as a box.</summary>
    private static readonly (double X, double Z, double Width, double Depth, double Height, double Yaw, double Tilt)[][] Shapes =
    [
        // A rounded pile.
        [
            (-0.22, -0.18, 0.5, 0.34, 0.7, 0.5, 0.35),
            (0.2, -0.2, 0.34, 0.3, 0.45, -0.7, -0.3),
            (0.05, 0.12, 0.42, 0.28, 1.0, 1.1, 0.25),
            (-0.25, 0.25, 0.3, 0.3, 0.4, 0.2, -0.4),
            (0.27, 0.26, 0.32, 0.22, 0.6, -0.3, 0.45),
            (-0.05, -0.32, 0.3, 0.22, 0.35, 0.9, 0.4),
            (-0.34, 0.04, 0.24, 0.28, 0.55, -1.2, -0.35),
            (0.3, 0.02, 0.26, 0.24, 0.5, 0.3, -0.45),
        ],
        // A tall slab that leans over low pieces.
        [
            (0.0, 0.0, 0.5, 0.16, 0.95, 0.4, 0.55),
            (-0.24, -0.16, 0.36, 0.3, 0.25, 0.9, 0.2),
            (0.26, -0.14, 0.3, 0.26, 0.3, -0.5, -0.25),
            (0.2, 0.26, 0.34, 0.26, 0.22, 0.2, 0.3),
            (-0.22, 0.24, 0.3, 0.28, 0.28, -1.0, -0.2),
            (0.02, -0.34, 0.26, 0.2, 0.2, 0.6, 0.3),
            (-0.36, 0.04, 0.2, 0.24, 0.24, 0.1, -0.3),
        ],
        // A long, low spill.
        [
            (-0.4, -0.04, 0.28, 0.3, 0.35, 0.3, 0.25),
            (-0.2, 0.1, 0.34, 0.26, 0.45, -0.6, -0.3),
            (0.0, -0.08, 0.32, 0.32, 0.55, 1.0, 0.3),
            (0.2, 0.08, 0.3, 0.26, 0.4, 0.5, -0.25),
            (0.4, -0.02, 0.26, 0.24, 0.3, -0.4, 0.35),
            (-0.08, 0.24, 0.22, 0.18, 0.25, 0.8, -0.3),
            (0.12, -0.26, 0.22, 0.18, 0.22, -0.9, 0.3),
            (0.34, 0.18, 0.16, 0.16, 0.2, 0.2, 0.2),
            (-0.32, -0.2, 0.18, 0.16, 0.18, 1.3, -0.2),
        ],
        // Two clusters.
        [
            (-0.26, -0.22, 0.44, 0.34, 0.75, 0.7, 0.3),
            (-0.34, 0.04, 0.26, 0.22, 0.35, -0.5, -0.35),
            (-0.06, -0.34, 0.24, 0.2, 0.3, 0.2, 0.4),
            (0.24, 0.2, 0.42, 0.36, 0.6, -0.8, -0.3),
            (0.34, -0.04, 0.24, 0.24, 0.35, 0.4, 0.35),
            (0.04, 0.32, 0.26, 0.2, 0.28, 1.1, -0.4),
        ],
    ];

    /// <summary>The share of a stepped block's height that its full lower part takes.</summary>
    public const double StepHeight = 0.72;

    /// <summary>The share of the footprint, each way, that a stepped block's upper part takes.</summary>
    public const double StepShare = 0.62;

    /// <summary>The variant of <see cref="HintKind.Block"/> that has a stepped top, and 0 is the plain box.</summary>
    public const int SteppedVariant = 1;

    /// <summary>Gives the triangles of a high block: a full box with a narrower one on top, as tall as a plain block in all.</summary>
    /// <returns>The triangles, in the unit box's frame.</returns>
    public static ImmutableArray<HintPoint> SteppedBlock()
    {
        List<HintPoint> triangles = [];
        Box(triangles, new HintPoint(0.0, StepHeight / 2.0, 0.0), new HintPoint(1.0, StepHeight, 1.0), (0.0, 0.0), bottom: false);
        Box(triangles, new HintPoint(0.0, (1.0 + StepHeight) / 2.0, 0.0), new HintPoint(StepShare, 1.0 - StepHeight, StepShare), (0.0, 0.0), bottom: false);
        return [.. triangles];
    }

    /// <summary>Gives the triangles of one heap shape.</summary>
    /// <param name="variant">The shape, from 0 to <see cref="RubbleVariants"/> less one.</param>
    public static ImmutableArray<HintPoint> Rubble(int variant)
    {
        List<HintPoint> triangles = [];
        foreach ((double x, double z, double width, double depth, double height, double yaw, double tilt) in Shapes[variant])
        {
            Box(triangles, new HintPoint(x, height / 2.0 * 0.9, z), new HintPoint(width, height, depth), (tilt, yaw), bottom: true);
        }

        return [.. triangles];
    }

    /// <summary>Gives the triangles of a lined kind (<see cref="HintKinds.ShadesSides"/>).</summary>
    /// <param name="kind">The kind.</param>
    public static ImmutableArray<HintPoint> Of(HintKind kind)
    {
        List<HintPoint> triangles = [];
        switch (kind)
        {
            case HintKind.Block:
                Box(triangles, new HintPoint(0.0, 0.5, 0.0), new HintPoint(1.0, 1.0, 1.0), (0.0, 0.0), bottom: false);
                break;
            case HintKind.Rubble:
                return Rubble(0);
            case HintKind.Dune:
                Dune(triangles);
                break;
            case HintKind.Rock:
                Rock(triangles);
                break;
            case HintKind.IceFloe:
                Floe(triangles);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind has no lines.");
        }

        return [.. triangles];
    }

    /// <summary>Adds a box, tilted and turned about its center, two triangles to a face.</summary>
    private static void Box(List<HintPoint> triangles, HintPoint center, HintPoint size, (double Tilt, double Yaw) turn, bool bottom)
    {
        HintPoint Corner(int x, int y, int z) => center + new HintPoint(x * size.X / 2.0, y * size.Y / 2.0, z * size.Z / 2.0).Turned(turn.Tilt, turn.Yaw);
        (int, int, int)[][] faces =
        [
            [(-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1)],
            [(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)],
            [(-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1)],
            [(1, -1, -1), (1, -1, 1), (1, 1, 1), (1, 1, -1)],
            [(-1, 1, -1), (1, 1, -1), (1, 1, 1), (-1, 1, 1)],
            [(-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)],
        ];
        foreach ((int, int, int)[] face in faces.Take(bottom ? 6 : 5))
        {
            HintPoint[] c = [.. face.Select(corner => Corner(corner.Item1, corner.Item2, corner.Item3))];
            Outward(triangles, (c[0], c[1], c[2]), center);
            Outward(triangles, (c[0], c[2], c[3]), center);
        }
    }

    /// <summary>Adds a triangle wound to face away from a point inside the shape.</summary>
    private static void Outward(List<HintPoint> triangles, (HintPoint A, HintPoint B, HintPoint C) corners, HintPoint inside)
    {
        (HintPoint a, HintPoint b, HintPoint c) = corners;
        HintPoint normal = (b - a).Cross(c - a);
        bool facesOut = normal.Dot(((a + b + c) * (1.0 / 3.0)) - inside) >= 0.0;
        triangles.Add(a);
        triangles.Add(facesOut ? c : b);
        triangles.Add(facesOut ? b : c);
    }

    /// <summary>Adds a low two-sided ridge.</summary>
    private static void Dune(List<HintPoint> triangles)
    {
        var west = new HintPoint(-0.5, 0.0, 0.0);
        var south = new HintPoint(0.0, 0.0, 0.19);
        var east = new HintPoint(0.5, 0.0, 0.0);
        var north = new HintPoint(0.0, 0.0, -0.19);
        var ridgeWest = new HintPoint(-0.25, 0.075, 0.0);
        var ridgeEast = new HintPoint(0.25, 0.075, 0.0);
        var inside = new HintPoint(0.0, 0.02, 0.0);
        Outward(triangles, (west, south, ridgeWest), inside);
        Outward(triangles, (south, ridgeEast, ridgeWest), inside);
        Outward(triangles, (south, east, ridgeEast), inside);
        Outward(triangles, (east, north, ridgeEast), inside);
        Outward(triangles, (north, ridgeWest, ridgeEast), inside);
        Outward(triangles, (north, west, ridgeWest), inside);
    }

    /// <summary>Adds a squashed, uneven double pyramid.</summary>
    private static void Rock(List<HintPoint> triangles)
    {
        double[] radii = [0.5, 0.4, 0.55, 0.45, 0.5, 0.38];
        var top = new HintPoint(0.05, 0.6, 0.02);
        var bottom = new HintPoint(0.0, 0.0, 0.0);
        var inside = new HintPoint(0.0, 0.28, 0.0);
        for (int side = 0; side < 6; side++)
        {
            HintPoint ring0 = Round(side, radii[side], 0.25);
            HintPoint ring1 = Round(side + 1, radii[(side + 1) % 6], 0.25);
            Outward(triangles, (ring0, ring1, top), inside);
            Outward(triangles, (ring0, ring1, bottom), inside);
        }
    }

    /// <summary>Adds a flat six-sided slab with an uneven top.</summary>
    private static void Floe(List<HintPoint> triangles)
    {
        double[] heights = [0.2, 0.17, 0.23, 0.19, 0.22, 0.16];
        var middle = new HintPoint(0.0, 0.24, 0.0);
        var inside = new HintPoint(0.0, 0.08, 0.0);
        for (int side = 0; side < 6; side++)
        {
            HintPoint low0 = Round(side, 0.5, 0.0);
            HintPoint low1 = Round(side + 1, 0.5, 0.0);
            HintPoint high0 = low0 with { Y = heights[side] };
            HintPoint high1 = low1 with { Y = heights[(side + 1) % 6] };
            Outward(triangles, (low0, low1, high1), inside);
            Outward(triangles, (low0, high1, high0), inside);
            Outward(triangles, (high0, high1, middle), inside);
        }
    }

    /// <summary>A point on a circle of six about the up axis.</summary>
    private static HintPoint Round(int side, double radius, double height)
    {
        double angle = side * Math.Tau / 6.0;
        return new HintPoint(Math.Cos(angle) * radius, height, Math.Sin(angle) * radius);
    }
}
