using System.Collections.Immutable;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Builds the low models of the terrain hints in code.</summary>
/// <remarks>
/// <para>Purpose: Each <see cref="HintKind"/> gets one mesh with flat normals, its main size as 1 and its base on y = 0, so a multimesh scales it to the size of each instance. No asset file is needed. An evergreen tree is a short trunk of 5 sides under two stacked cones of 6 sides, a deciduous tree a round crown on a darker trunk (<see cref="DeciduousTreeMesh"/>), a dune a low two-sided ridge, a rock a squashed uneven double pyramid, a grass tuft three thin leaning blades, an ice floe a flat six-sided slab with an uneven top, a reed five thin blades and a block a plain box, or a box with a narrower one on top for a city's high blocks. The kinds with sides are built in Presentation (<see cref="HintMeshData"/>) and carry the data of their lines.</para>
/// <para>When to use: Ask for the mesh of a kind once when the hint layer is built.</para>
/// <para>Expected outcome: A mesh of triangles with outward flat normals. The blades are flat and are drawn from both sides by the shader.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HintMeshes
{
    /// <summary>Builds the mesh of a kind.</summary>
    /// <remarks>
    /// <para>Purpose: The one entry point of the class.</para>
    /// <para>When to use: Once for each kind and heap shape that has instances.</para>
    /// <para>Expected outcome: A new mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The hint.</param>
    /// <param name="variant">The heap shape of rubble, or for a block <see cref="HintMeshData.SteppedVariant"/> for a stepped top. Other kinds have one shape.</param>
    public static ArrayMesh Of(HintKind kind, int variant = 0)
    {
        if (HintKinds.ShadesSides(kind))
        {
            if (kind == HintKind.Block && variant == HintMeshData.SteppedVariant)
            {
                return Lined(HintMeshData.SteppedBlock());
            }

            return Lined(kind == HintKind.Rubble ? HintMeshData.Rubble(variant) : HintMeshData.Of(kind));
        }

        if (kind == HintKind.DeciduousTree)
        {
            return Deciduous();
        }

        List<Vector3> triangles = [];
        switch (kind)
        {
            case HintKind.Tree:
                foreach ((int sides, float low, float lowRadius, float high, float highRadius) in HintPlantShapes.Evergreen)
                {
                    Frustum(triangles, sides, low, lowRadius, high, highRadius);
                }

                break;
            case HintKind.GrassTuft:
                Blades(triangles, HintPlantShapes.Grass);
                break;
            default:
                Blades(triangles, HintPlantShapes.Reed);
                break;
        }

        return ToMesh(triangles);
    }

    /// <summary>Makes the deciduous tree's mesh, whose vertex colors darken the trunk.</summary>
    /// <remarks>
    /// <para>Purpose: The instance color tints the whole model, and the vertex color scales it, so the trunk stays darker than the crown.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: A mesh with flat normals and a color for each corner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The mesh.</returns>
    private static ArrayMesh Deciduous()
    {
        ImmutableArray<(HintPoint Point, double Share)> corners = DeciduousTreeMesh.Corners();
        List<Vector3> triangles = [.. corners.Select(corner => new Vector3((float)corner.Point.X, (float)corner.Point.Y, (float)corner.Point.Z))];
        return ToMesh(triangles, [.. corners.Select(corner => new Color((float)corner.Share, (float)corner.Share, (float)corner.Share))]);
    }

    /// <summary>Makes a mesh of one flat-shaded surface.</summary>
    /// <param name="triangles">Three corners for each triangle.</param>
    /// <param name="colors">A color for each corner, or null.</param>
    private static ArrayMesh ToMesh(List<Vector3> triangles, Color[]? colors = null)
    {
        var mesh = new ArrayMesh();
        AddSurface(mesh, triangles, colors);
        return mesh;
    }

    /// <summary>Adds a flat-shaded surface to a mesh.</summary>
    /// <remarks>
    /// <para>Purpose: The hint models and the fortification walls give each triangle its own normal.</para>
    /// <para>When to use: Once for each surface of a mesh.</para>
    /// <para>Expected outcome: The mesh has one more surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh.</param>
    /// <param name="triangles">Three corners for each triangle, wound clockwise seen from outside.</param>
    /// <param name="colors">A color for each corner, or null.</param>
    public static void AddSurface(ArrayMesh mesh, List<Vector3> triangles, Color[]? colors = null)
    {
        var normals = new Vector3[triangles.Count];
        for (int index = 0; index < triangles.Count; index += 3)
        {
            Vector3 normal = (triangles[index + 2] - triangles[index]).Cross(triangles[index + 1] - triangles[index]).Normalized();
            normals[index] = normal;
            normals[index + 1] = normal;
            normals[index + 2] = normal;
        }

        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = triangles.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        if (colors is not null)
        {
            arrays[(int)Mesh.ArrayType.Color] = colors;
        }

        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
    }

    /// <summary>Adds a triangle whose normal points away from a point inside the shape.</summary>
    /// <remarks>
    /// <para>Purpose: Saves working out each winding by hand. The engine's front faces wind clockwise, so an outward face is added clockwise, and <see cref="ToMesh"/> takes its normal from that winding.</para>
    /// <para>When to use: By the shapes that are closed.</para>
    /// <para>Expected outcome: Three corners added, in the order that faces outward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">Receives the corners.</param>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner.</param>
    /// <param name="c">The third corner.</param>
    /// <param name="inside">A point inside the shape.</param>
    private static void Outward(List<Vector3> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
    {
        Vector3 normal = (b - a).Cross(c - a);
        bool facesOut = normal.Dot(((a + b + c) / 3f) - inside) >= 0f;
        triangles.Add(a);
        triangles.Add(facesOut ? c : b);
        triangles.Add(facesOut ? b : c);
    }

    /// <summary>Adds the side of a cone or a cylinder.</summary>
    /// <remarks>
    /// <para>Purpose: A prism or cone from one ring to another. A top radius of 0 makes a point.</para>
    /// <para>When to use: By the tree.</para>
    /// <para>Expected outcome: Triangles around the axis.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">Receives the corners.</param>
    /// <param name="sides">The number of sides.</param>
    /// <param name="y0">The height of the lower ring.</param>
    /// <param name="r0">The radius of the lower ring.</param>
    /// <param name="y1">The height of the upper ring.</param>
    /// <param name="r1">The radius of the upper ring.</param>
    private static void Frustum(List<Vector3> triangles, int sides, float y0, float r0, float y1, float r1)
    {
        var inside = new Vector3(0f, (y0 + y1) / 2f, 0f);
        for (int side = 0; side < sides; side++)
        {
            float a0 = side * Mathf.Tau / sides;
            float a1 = (side + 1) * Mathf.Tau / sides;
            var low0 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
            var low1 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
            var high0 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
            var high1 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
            Outward(triangles, low0, low1, high1, inside);
            if (r1 > 0f)
            {
                Outward(triangles, low0, high1, high0, inside);
            }
        }
    }

    /// <summary>Adds thin blades that lean outward.</summary>
    /// <remarks>
    /// <para>Purpose: Each blade is a triangle from a base of the given width on a small ring to a tip 1 high that leans outward. The shader draws both sides.</para>
    /// <para>When to use: By the grass tuft and the reed.</para>
    /// <para>Expected outcome: One triangle for each blade.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">Receives the corners.</param>
    /// <param name="blades">The count, the ring's radius, a base's width and the lean of a tip.</param>
    private static void Blades(List<Vector3> triangles, (int Count, float Ring, float Width, float Lean) blades)
    {
        (int count, float ring, float width, float lean) = blades;
        for (int blade = 0; blade < count; blade++)
        {
            float angle = blade * Mathf.Tau / count;
            var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var across = new Vector3(-outward.Z, 0f, outward.X);
            Vector3 foot = outward * ring;
            triangles.Add(foot - (across * width / 2f));
            triangles.Add(foot + (across * width / 2f));
            triangles.Add(foot + (outward * lean) + new Vector3(0f, 1f, 0f));
        }
    }

    /// <summary>Makes the mesh of a model with lines: its flat faces, and on each corner what the line shader needs.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the barycentric coordinate of each corner and the brightness of the three edges (<see cref="HintEdges"/>).</para>
    /// <para>When to use: For the kinds of <see cref="HintKinds.ShadesSides"/>.</para>
    /// <para>Expected outcome: A surface with two custom arrays of three numbers for each corner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="corners">The corners, three to a triangle.</param>
    private static ArrayMesh Lined(ImmutableArray<HintPoint> corners)
    {
        ImmutableArray<double> shares = HintEdges.Of(corners);
        var vertices = new Vector3[corners.Length];
        var normals = new Vector3[corners.Length];
        float[] barycentric = new float[corners.Length * 3];
        float[] edges = new float[corners.Length * 3];
        for (int index = 0; index < corners.Length; index++)
        {
            int first = index - (index % 3);
            HintPoint normal = HintEdges.NormalOf(corners, first);
            vertices[index] = new Vector3((float)corners[index].X, (float)corners[index].Y, (float)corners[index].Z);
            normals[index] = new Vector3((float)normal.X, (float)normal.Y, (float)normal.Z);
            barycentric[(index * 3) + (index % 3)] = 1f;
            for (int edge = 0; edge < 3; edge++)
            {
                edges[(index * 3) + edge] = (float)shares[first + edge];
            }
        }

        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Custom0] = barycentric;
        arrays[(int)Mesh.ArrayType.Custom1] = edges;
        long three = (long)Mesh.ArrayCustomFormat.RgbFloat;
        var format = (Mesh.ArrayFormat)((three << (int)Mesh.ArrayFormat.FormatCustom0Shift) | (three << (int)Mesh.ArrayFormat.FormatCustom1Shift));
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: format);
        return mesh;
    }
}
