using System.Collections.Immutable;
using Godot;
using GodotArray = Godot.Collections.Array;

namespace AgentWars.Godot.Terrain;

/// <summary>Builds the flat ribbons and arrowheads that lines on the ground are drawn with.</summary>
/// <remarks>
/// <para>Purpose: One place for the mesh code that the route of the map proof and the order lines of a match share. A ribbon follows points that already lie on the ground, and carries the length along the line in the first texture coordinate, so a shader can draw dashes from it.</para>
/// <para>When to use: When a line layer builds its meshes, and never every frame.</para>
/// <para>Expected outcome: Meshes in world space, to be added to a terrain column. Each needs its own custom bounding box.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RibbonMeshes
{
    /// <summary>Gives the bounding box of a line, with a margin.</summary>
    /// <remarks>
    /// <para>Purpose: A mesh whose points are far from its origin needs its own box, or the engine may cull it.</para>
    /// <para>When to use: For each ribbon and arrow.</para>
    /// <para>Expected outcome: A box that holds the points with 3 units to spare.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points of the line.</param>
    public static Aabb Box(ImmutableArray<(double X, double Y, double Z)> points)
    {
        var low = new Vector3((float)points.Min(p => p.X) - 3f, (float)points.Min(p => p.Y) - 3f, (float)points.Min(p => p.Z) - 3f);
        var high = new Vector3((float)points.Max(p => p.X) + 3f, (float)points.Max(p => p.Y) + 3f, (float)points.Max(p => p.Z) + 3f);
        return new Aabb(low, high - low);
    }

    /// <summary>Builds a ribbon along a line.</summary>
    /// <remarks>
    /// <para>Purpose: Two vertices at each point, a half width to either side, joined into triangles. The first texture coordinate is the length along the line from its start.</para>
    /// <para>When to use: For a line of at least two points.</para>
    /// <para>Expected outcome: A mesh of triangles lying flat at the points' heights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points of the line, on the ground.</param>
    /// <param name="halfWidth">Half the width of the ribbon in world units.</param>
    public static ArrayMesh Ribbon(ImmutableArray<(double X, double Y, double Z)> points, double halfWidth)
    {
        var vertices = new Vector3[points.Length * 2];
        var uvs = new Vector2[points.Length * 2];
        double along = 0.0;
        for (int index = 0; index < points.Length; index++)
        {
            (double dx, double dz) = Direction(points, index);
            (double x, double y, double z) = points[index];
            if (index > 0)
            {
                along += Math.Sqrt(Math.Pow(x - points[index - 1].X, 2) + Math.Pow(z - points[index - 1].Z, 2));
            }

            vertices[index * 2] = new Vector3((float)(x - (dz * halfWidth)), (float)y, (float)(z + (dx * halfWidth)));
            vertices[(index * 2) + 1] = new Vector3((float)(x + (dz * halfWidth)), (float)y, (float)(z - (dx * halfWidth)));
            uvs[index * 2] = new Vector2((float)along, 0f);
            uvs[(index * 2) + 1] = new Vector2((float)along, 1f);
        }

        var indices = new int[(points.Length - 1) * 6];
        for (int index = 0; index < points.Length - 1; index++)
        {
            int at = index * 6;
            int a = index * 2;
            (indices[at], indices[at + 1], indices[at + 2], indices[at + 3], indices[at + 4], indices[at + 5]) = (a, a + 1, a + 2, a + 1, a + 3, a + 2);
        }

        return Surface(vertices, indices, uvs);
    }

    /// <summary>Builds an arrowhead at the end of a line.</summary>
    /// <remarks>
    /// <para>Purpose: A triangle that points along the last segment. Its first texture coordinate is zero, so a dash shader leaves it solid.</para>
    /// <para>When to use: For the last part of a line that ends in an arrow.</para>
    /// <para>Expected outcome: One triangle with its tip beyond the last point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points of the line.</param>
    /// <param name="length">How far the tip lies beyond the last point.</param>
    /// <param name="halfWidth">Half the width of the base.</param>
    public static ArrayMesh Arrow(ImmutableArray<(double X, double Y, double Z)> points, double length, double halfWidth)
    {
        (double dx, double dz) = Direction(points, points.Length - 1);
        (double x, double y, double z) = points[^1];
        var vertices = new Vector3[]
        {
            new((float)(x + (dx * length)), (float)y, (float)(z + (dz * length))),
            new((float)(x - (dz * halfWidth)), (float)y, (float)(z + (dx * halfWidth))),
            new((float)(x + (dz * halfWidth)), (float)y, (float)(z - (dx * halfWidth))),
        };
        return Surface(vertices, [0, 1, 2], [Vector2.Zero, Vector2.Zero, Vector2.Zero]);
    }

    /// <summary>Gives the unit direction of a line at a point.</summary>
    /// <remarks>
    /// <para>Purpose: Points from the point before to the point after, so a ribbon's width follows bends.</para>
    /// <para>When to use: For each vertex pair of a ribbon and for an arrow.</para>
    /// <para>Expected outcome: A unit vector in the ground plane, or east for a point with no length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points of the line.</param>
    /// <param name="index">The index of the point.</param>
    private static (double X, double Z) Direction(ImmutableArray<(double X, double Y, double Z)> points, int index)
    {
        (double X, double Y, double Z) before = points[Math.Max(index - 1, 0)];
        (double X, double Y, double Z) after = points[Math.Min(index + 1, points.Length - 1)];
        double dx = after.X - before.X;
        double dz = after.Z - before.Z;
        double length = Math.Sqrt((dx * dx) + (dz * dz));
        return length < 1e-9 ? (1.0, 0.0) : (dx / length, dz / length);
    }

    /// <summary>Makes a mesh from vertices, triangles and texture coordinates.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the ribbon and the arrow.</para>
    /// <para>When to use: By the builders above.</para>
    /// <para>Expected outcome: A mesh with one triangle surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="vertices">The vertices.</param>
    /// <param name="indices">The triangle indices.</param>
    /// <param name="uvs">The texture coordinates, one for each vertex.</param>
    private static ArrayMesh Surface(Vector3[] vertices, int[] indices, Vector2[] uvs)
    {
        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new GodotArray();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
