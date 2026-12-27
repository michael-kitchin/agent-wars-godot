using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>Which edges of a model's triangles are drawn as lines, and how bright each is.</summary>
/// <remarks>
/// <para>Purpose: Each real edge of a terrain model carries a thin line, half as bright as the darker face beside it, so the models read apart from each other and from the ground. The diagonal of a flat face is not an edge.</para>
/// <para>When to use: Once for each lined kind, when the client builds its mesh.</para>
/// <para>Expected outcome: One value for each corner of each triangle: the share of the model's color of the edge opposite that corner, or 0 where that edge is not real.</para>
/// <para>Exceptions: <see cref="ArgumentException"/> when the corners are not a whole number of triangles.</para>
/// </remarks>
public static class HintEdges
{
    /// <summary>How bright a side is against a top, before the sun lights them. It is <c>side_shade</c> of the hint shader.</summary>
    public const double SideShare = 0.5;

    /// <summary>How bright a line is against the darker face beside it.</summary>
    public const double LineShare = 0.5;

    /// <summary>Above this dot product two faces are one flat face.</summary>
    private const double Flat = 0.999;

    /// <summary>The share of the model's color that a face is drawn in, by the rule of the hint shader: 1 on a top, <see cref="SideShare"/> on a side.</summary>
    /// <param name="normalY">The up part of the face's normal, at length 1.</param>
    public static double FaceShare(double normalY)
    {
        double t = Math.Clamp((Math.Abs(normalY) - 0.45) / (0.65 - 0.45), 0.0, 1.0);
        double side = 1.0 - (t * t * (3.0 - (2.0 * t)));
        return 1.0 + ((SideShare - 1.0) * side);
    }

    /// <summary>The normal of one triangle, facing out of a model whose front faces wind clockwise.</summary>
    /// <param name="triangles">The corners, three to a triangle.</param>
    /// <param name="first">The index of the triangle's first corner.</param>
    public static HintPoint NormalOf(ImmutableArray<HintPoint> triangles, int first) =>
        (triangles[first + 2] - triangles[first]).Cross(triangles[first + 1] - triangles[first]).Normalized();

    /// <summary>Gives the line brightness of every triangle's three edges.</summary>
    /// <param name="triangles">The corners, three to a triangle.</param>
    public static ImmutableArray<double> Of(ImmutableArray<HintPoint> triangles)
    {
        if (triangles.Length % 3 != 0)
        {
            throw new ArgumentException("Corners come three to a triangle.", nameof(triangles));
        }

        var faces = new Dictionary<(HintPoint, HintPoint), List<HintPoint>>();
        for (int corner = 0; corner < triangles.Length; corner++)
        {
            (HintPoint, HintPoint) edge = Opposite(triangles, corner);
            if (!faces.TryGetValue(edge, out List<HintPoint>? normals))
            {
                faces[edge] = normals = [];
            }

            normals.Add(NormalOf(triangles, corner - (corner % 3)));
        }

        ImmutableArray<double>.Builder shares = ImmutableArray.CreateBuilder<double>(triangles.Length);
        for (int corner = 0; corner < triangles.Length; corner++)
        {
            List<HintPoint> normals = faces[Opposite(triangles, corner)];
            bool flat = normals.Count == 2 && normals[0].Dot(normals[1]) > Flat;
            shares.Add(flat ? 0.0 : LineShare * normals.Min(normal => FaceShare(normal.Y)));
        }

        return shares.MoveToImmutable();
    }

    /// <summary>The edge opposite a corner, the same whichever of its two triangles names it.</summary>
    private static (HintPoint, HintPoint) Opposite(ImmutableArray<HintPoint> triangles, int corner)
    {
        int first = corner - (corner % 3);
        HintPoint a = Rounded(triangles[first + ((corner + 1) % 3)]);
        HintPoint b = Rounded(triangles[first + ((corner + 2) % 3)]);
        return (a.X, a.Y, a.Z).CompareTo((b.X, b.Y, b.Z)) <= 0 ? (a, b) : (b, a);
    }

    /// <summary>A corner to a millionth, so that the same corner worked out twice is one.</summary>
    private static HintPoint Rounded(HintPoint point) => new(Math.Round(point.X, 6), Math.Round(point.Y, 6), Math.Round(point.Z, 6));
}
