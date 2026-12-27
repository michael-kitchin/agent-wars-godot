using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Builds the low models of the terrain hints in code.</summary>
/// <remarks>
/// <para>Purpose: Each <see cref="HintKind"/> gets one mesh with flat normals, its main size as 1 and its base on y = 0, so a multimesh scales it to the size of each instance. No asset file is needed. A tree is a short trunk of 5 sides under two stacked cones of 6 sides, a dune a low two-sided ridge, a rock a squashed uneven double pyramid, a grass tuft three thin leaning blades, an ice floe a flat six-sided slab with an uneven top, a reed five thin blades and a block a plain box.</para>
/// <para>When to use: Ask for the mesh of a kind once when the hint layer is built.</para>
/// <para>Expected outcome: A mesh of triangles with outward flat normals. The blades are flat and are drawn from both sides by the shader.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HintMeshes
{
    /// <summary>Builds the mesh of a kind.</summary>
    /// <remarks>
    /// <para>Purpose: The one entry point of the class.</para>
    /// <para>When to use: Once for each kind that has instances.</para>
    /// <para>Expected outcome: A new mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The hint.</param>
    public static ArrayMesh Of(HintKind kind)
    {
        List<Vector3> triangles = [];
        switch (kind)
        {
            case HintKind.Tree:
                Frustum(triangles, 5, 0f, 0.06f, 0.3f, 0.05f);
                Frustum(triangles, 6, 0.15f, 0.36f, 0.75f, 0f);
                Frustum(triangles, 6, 0.45f, 0.26f, 1f, 0f);
                break;
            case HintKind.Dune:
                Dune(triangles);
                break;
            case HintKind.Rock:
                Rock(triangles);
                break;
            case HintKind.GrassTuft:
                Blades(triangles, 3, 0.1f, 0.09f, 0.25f);
                break;
            case HintKind.IceFloe:
                Floe(triangles);
                break;
            case HintKind.Block:
                Block(triangles);
                break;
            case HintKind.Rubble:
                Rubble(triangles);
                break;
            default:
                Blades(triangles, 5, 0.12f, 0.07f, 0.1f);
                break;
        }

        return ToMesh(triangles);
    }

    /// <summary>Adds a box one unit across and one unit high, with its base on y = 0.</summary>
    /// <remarks>
    /// <para>Purpose: The urban block. The layer scales it to 0.28 units across and the spot's height.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Ten triangles, with every face winding so that its normal points outward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">The list to add to.</param>
    private static void Block(List<Vector3> triangles)
    {
        const float half = 0.5f;
        Vector3[] bottom = [new(-half, 0f, -half), new(half, 0f, -half), new(half, 0f, half), new(-half, 0f, half)];
        Vector3[] top = [.. bottom.Select(corner => corner + Vector3.Up)];
        for (int side = 0; side < 4; side++)
        {
            int next = (side + 1) % 4;
            Vector3 outward = (bottom[side] + bottom[next]) / 2f;
            Quad(triangles, bottom[side], bottom[next], top[next], top[side], outward);
        }

        Quad(triangles, top[0], top[1], top[2], top[3], Vector3.Up);
    }

    /// <summary>Adds the broken pieces of a fallen block: a heap of eight slabs, each tilted and turned differently.</summary>
    /// <remarks>
    /// <para>Purpose: The rubble of a lost city, one unit across and at most one unit high, with its base near y = 0, so the layer scales it like a block but much lower.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Sixty triangles, every face winding outward from its slab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">The list to add to.</param>
    private static void Rubble(List<Vector3> triangles)
    {
        // Center x, center z, width, depth, height, yaw, tilt, all in the unit footprint, so the heap reads as pieces and not as a box.
        (float X, float Z, float Width, float Depth, float Height, float Yaw, float Tilt)[] pieces =
        [
            (-0.22f, -0.18f, 0.5f, 0.34f, 0.7f, 0.5f, 0.35f),
            (0.2f, -0.2f, 0.34f, 0.3f, 0.45f, -0.7f, -0.3f),
            (0.05f, 0.12f, 0.42f, 0.28f, 1.0f, 1.1f, 0.25f),
            (-0.25f, 0.25f, 0.3f, 0.3f, 0.4f, 0.2f, -0.4f),
            (0.27f, 0.26f, 0.32f, 0.22f, 0.6f, -0.3f, 0.45f),
            (-0.05f, -0.32f, 0.3f, 0.22f, 0.35f, 0.9f, 0.4f),
            (-0.34f, 0.04f, 0.24f, 0.28f, 0.55f, -1.2f, -0.35f),
            (0.3f, 0.02f, 0.26f, 0.24f, 0.5f, 0.3f, -0.45f),
        ];
        foreach ((float x, float z, float width, float depth, float height, float yaw, float tilt) in pieces)
        {
            Basis turn = Basis.Identity.Rotated(Vector3.Up, yaw) * Basis.Identity.Rotated(Vector3.Right, tilt);
            Slab(triangles, new Vector3(x, height / 2f * 0.9f, z), new Vector3(width, height, depth), turn);
        }
    }

    /// <summary>Adds a box of any size and turn.</summary>
    /// <remarks>
    /// <para>Purpose: A piece of rubble is a box that is not upright, which <see cref="Quad"/> cannot wind because it looks only at the horizontal.</para>
    /// <para>When to use: By <see cref="Rubble"/>.</para>
    /// <para>Expected outcome: Twelve triangles, each face winding away from the box's middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">The list to add to.</param>
    /// <param name="center">The box's middle.</param>
    /// <param name="size">The box's width, height and depth before the turn.</param>
    /// <param name="turn">How the box is turned about its middle.</param>
    private static void Slab(List<Vector3> triangles, Vector3 center, Vector3 size, Basis turn)
    {
        Vector3 Corner(int sx, int sy, int sz) => center + (turn * new Vector3(sx * size.X / 2f, sy * size.Y / 2f, sz * size.Z / 2f));
        (int, int, int)[][] faces =
        [
            [(-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1)],
            [(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)],
            [(-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1)],
            [(1, -1, -1), (1, -1, 1), (1, 1, 1), (1, 1, -1)],
            [(-1, 1, -1), (1, 1, -1), (1, 1, 1), (-1, 1, 1)],
            [(-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)],
        ];
        foreach ((int, int, int)[] face in faces)
        {
            Vector3[] c = [.. face.Select(corner => Corner(corner.Item1, corner.Item2, corner.Item3))];
            Vector3 normal = (c[2] - c[0]).Cross(c[1] - c[0]);
            Vector3 middle = (c[0] + c[1] + c[2] + c[3]) / 4f;
            if (normal.Dot(middle - center) < 0f)
            {
                (c[1], c[3]) = (c[3], c[1]);
            }

            triangles.AddRange([c[0], c[1], c[2], c[0], c[2], c[3]]);
        }
    }

    /// <summary>Adds the two triangles of a quad so that its normal points the given way.</summary>
    /// <remarks>
    /// <para>Purpose: A front face winds clockwise, so the order of the corners is flipped when the first order would face inward.</para>
    /// <para>When to use: By <see cref="Block"/>.</para>
    /// <para>Expected outcome: Two triangles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">The list to add to.</param>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner, next to the first.</param>
    /// <param name="c">The third corner.</param>
    /// <param name="d">The fourth corner, next to the first and third.</param>
    /// <param name="outward">A direction that the face looks toward, from the box's middle line.</param>
    private static void Quad(List<Vector3> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
    {
        Vector3 normal = (c - a).Cross(b - a);
        Vector3 reference = outward == Vector3.Up ? Vector3.Up : new Vector3(outward.X, 0f, outward.Z);
        if (normal.Dot(reference) < 0f)
        {
            (b, d) = (d, b);
        }

        triangles.AddRange([a, b, c, a, c, d]);
    }

    /// <summary>Makes a mesh of flat triangles.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every triangle its own normal, which is what flat shading is. A triangle that winds clockwise seen from its normal's side is a front face.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: A mesh with three vertices for each triangle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">The corners, three for each triangle.</param>
    private static ArrayMesh ToMesh(List<Vector3> triangles)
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
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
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

    /// <summary>Adds a dune: a low ridge along X, 1 long, 0.375 wide and 0.075 high.</summary>
    /// <remarks>
    /// <para>Purpose: Six corners: a diamond on the ground and a ridge line above it.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Six faces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">Receives the corners.</param>
    private static void Dune(List<Vector3> triangles)
    {
        var west = new Vector3(-0.5f, 0f, 0f);
        var south = new Vector3(0f, 0f, 0.19f);
        var east = new Vector3(0.5f, 0f, 0f);
        var north = new Vector3(0f, 0f, -0.19f);
        var ridgeWest = new Vector3(-0.25f, 0.075f, 0f);
        var ridgeEast = new Vector3(0.25f, 0.075f, 0f);
        var inside = new Vector3(0f, 0.02f, 0f);
        Outward(triangles, west, south, ridgeWest, inside);
        Outward(triangles, south, ridgeEast, ridgeWest, inside);
        Outward(triangles, south, east, ridgeEast, inside);
        Outward(triangles, east, north, ridgeEast, inside);
        Outward(triangles, north, ridgeWest, ridgeEast, inside);
        Outward(triangles, north, west, ridgeWest, inside);
    }

    /// <summary>Adds a rock: an uneven double pyramid, 1 across and 0.6 high.</summary>
    /// <remarks>
    /// <para>Purpose: Six corners around a ring that is uneven by fixed factors, an apex above and a point on the ground below.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Twelve faces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">Receives the corners.</param>
    private static void Rock(List<Vector3> triangles)
    {
        float[] radii = [0.5f, 0.4f, 0.55f, 0.45f, 0.5f, 0.38f];
        var top = new Vector3(0.05f, 0.6f, 0.02f);
        var bottom = new Vector3(0f, 0f, 0f);
        var inside = new Vector3(0f, 0.28f, 0f);
        for (int side = 0; side < 6; side++)
        {
            float a0 = side * Mathf.Tau / 6f;
            float a1 = (side + 1) * Mathf.Tau / 6f;
            int next = (side + 1) % 6;
            var ring0 = new Vector3(Mathf.Cos(a0) * radii[side], 0.25f, Mathf.Sin(a0) * radii[side]);
            var ring1 = new Vector3(Mathf.Cos(a1) * radii[next], 0.25f, Mathf.Sin(a1) * radii[next]);
            Outward(triangles, ring0, ring1, top, inside);
            Outward(triangles, ring0, ring1, bottom, inside);
        }
    }

    /// <summary>Adds an ice floe: a six-sided slab, 1 across, with an uneven top near 0.2 high.</summary>
    /// <remarks>
    /// <para>Purpose: Sides from the ground to a ring of uneven heights, and a top fanned from a middle point.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Eighteen faces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="triangles">Receives the corners.</param>
    private static void Floe(List<Vector3> triangles)
    {
        float[] heights = [0.2f, 0.17f, 0.23f, 0.19f, 0.22f, 0.16f];
        var middle = new Vector3(0f, 0.24f, 0f);
        var inside = new Vector3(0f, 0.08f, 0f);
        for (int side = 0; side < 6; side++)
        {
            float a0 = side * Mathf.Tau / 6f;
            float a1 = (side + 1) * Mathf.Tau / 6f;
            int next = (side + 1) % 6;
            var low0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
            var low1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);
            var high0 = new Vector3(low0.X, heights[side], low0.Z);
            var high1 = new Vector3(low1.X, heights[next], low1.Z);
            Outward(triangles, low0, low1, high1, inside);
            Outward(triangles, low0, high1, high0, inside);
            Outward(triangles, high0, high1, middle, inside);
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
    /// <param name="count">The number of blades.</param>
    /// <param name="ring">The radius of the ring that the bases stand on.</param>
    /// <param name="width">The width of a base.</param>
    /// <param name="lean">How far the tip leans outward.</param>
    private static void Blades(List<Vector3> triangles, int count, float ring, float width, float lean)
    {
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
}
