using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>The triangles of the deciduous tree: a round low-poly crown on a short dark trunk.</summary>
/// <remarks>
/// <para>Purpose: Tropical forests must read apart from the conical evergreens at a glance. The crown is an icosahedron, squashed to the cone's width of 0.36 and topping out at a height of 1 as the cone does, on a trunk of five sides that runs up into it.</para>
/// <para>When to use: Once, when the client builds the model's mesh.</para>
/// <para>Expected outcome: Three corners for each triangle, wound clockwise seen from outside, each with the share of the instance's color that it draws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DeciduousTreeMesh
{
    /// <summary>The share of the tree's color, in linear light, that the trunk draws.</summary>
    public const double TrunkShare = 0.35;

    /// <summary>The half width of the crown, the lowest cone's radius.</summary>
    private const double CrownRadius = 0.36;

    /// <summary>The half height of the crown, whose top is at 1.</summary>
    private const double CrownHalfHeight = 0.36;

    /// <summary>The height where the trunk ends, inside the crown.</summary>
    private const double TrunkTop = 0.34;

    /// <summary>The number of sides of the trunk.</summary>
    private const int TrunkSides = 5;

    /// <summary>Gives the corners of the model.</summary>
    /// <returns>Each corner with its share of the color.</returns>
    public static ImmutableArray<(HintPoint Point, double Share)> Corners()
    {
        List<(HintPoint, double)> corners = [];
        var middle = new HintPoint(0.0, TrunkTop / 2.0, 0.0);
        for (int side = 0; side < TrunkSides; side++)
        {
            HintPoint low0 = Ring(side, 0.07, 0.0);
            HintPoint low1 = Ring(side + 1, 0.07, 0.0);
            HintPoint high0 = Ring(side, 0.06, TrunkTop);
            HintPoint high1 = Ring(side + 1, 0.06, TrunkTop);
            Add(corners, (low0, low1, high1), middle, TrunkShare);
            Add(corners, (low0, high1, high0), middle, TrunkShare);
        }

        AddCrown(corners);
        return [.. corners];
    }

    /// <summary>Adds the twenty faces of the crown.</summary>
    /// <param name="corners">Receives the corners.</param>
    private static void AddCrown(List<(HintPoint, double)> corners)
    {
        double golden = (1.0 + Math.Sqrt(5.0)) / 2.0;
        double length = Math.Sqrt(1.0 + (golden * golden));
        var center = new HintPoint(0.0, 1.0 - CrownHalfHeight, 0.0);
        HintPoint At(double x, double y, double z) => center + new HintPoint(x / length * CrownRadius, y / golden * CrownHalfHeight, z / length * CrownRadius);
        HintPoint[] v =
        [
            At(-1, golden, 0), At(1, golden, 0), At(-1, -golden, 0), At(1, -golden, 0),
            At(0, -1, golden), At(0, 1, golden), At(0, -1, -golden), At(0, 1, -golden),
            At(golden, 0, -1), At(golden, 0, 1), At(-golden, 0, -1), At(-golden, 0, 1),
        ];
        (int, int, int)[] faces =
        [
            (0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11),
            (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
            (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
            (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1),
        ];
        foreach ((int a, int b, int c) in faces)
        {
            Add(corners, (v[a], v[b], v[c]), center, 1.0);
        }
    }

    /// <summary>Gives a corner of a ring of the trunk.</summary>
    /// <param name="side">The corner's number.</param>
    /// <param name="radius">The ring's radius.</param>
    /// <param name="height">The ring's height.</param>
    /// <returns>The point.</returns>
    private static HintPoint Ring(int side, double radius, double height)
    {
        double angle = side * Math.Tau / TrunkSides;
        return new HintPoint(Math.Cos(angle) * radius, height, Math.Sin(angle) * radius);
    }

    /// <summary>Adds a triangle wound to face away from a point inside the shape.</summary>
    /// <param name="corners">Receives the corners.</param>
    /// <param name="triangle">The three points.</param>
    /// <param name="inside">A point inside the shape.</param>
    /// <param name="share">The share of the color.</param>
    private static void Add(List<(HintPoint, double)> corners, (HintPoint A, HintPoint B, HintPoint C) triangle, HintPoint inside, double share)
    {
        (HintPoint a, HintPoint b, HintPoint c) = triangle;
        HintPoint normal = (b - a).Cross(c - a);
        bool facesOut = normal.Dot(((a + b + c) * (1.0 / 3.0)) - inside) >= 0.0;
        corners.Add((a, share));
        corners.Add((facesOut ? c : b, share));
        corners.Add((facesOut ? b : c, share));
    }
}
