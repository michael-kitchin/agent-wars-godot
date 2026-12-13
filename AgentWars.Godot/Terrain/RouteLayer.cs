using System.Collections.Immutable;
using AgentWars.Presentation.Surface;
using Godot;
using GodotArray = Godot.Collections.Array;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws a route as flat ribbons that follow the ground.</summary>
/// <remarks>
/// <para>Purpose: Each part of the route, from <see cref="RouteLine"/>, is a flat ribbon that is a child of its terrain column, with an arrowhead in the last column, so that the route moves with the ground under it. The whole route is never moved as one piece: a route a quarter of the world long would jump while one of its ends is in view.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Build"/>, and again after the relief changes, because the ribbons follow the drawn heights.</para>
/// <para>Expected outcome: A ribbon about 0.8 units wide lifted 0.4 units above the ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class RouteLayer : Node
{
    /// <summary>The half width of a ribbon.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the ribbon's width.</para>
    /// <para>When to use: By <see cref="RibbonMesh"/>.</para>
    /// <para>Expected outcome: 0.4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double HalfWidth = 0.4;

    /// <summary>The nodes made by the last build.</summary>
    /// <remarks>
    /// <para>Purpose: Freed when the route is built again.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Empty before the first build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<MeshInstance3D> _nodes = [];

    /// <summary>The material of the ribbons.</summary>
    /// <remarks>
    /// <para>Purpose: Unshaded and visible from both sides.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A teal color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly StandardMaterial3D _material = new()
    {
        AlbedoColor = new Color(0.08f, 0.72f, 0.65f),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    /// <summary>Builds or rebuilds the ribbons.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the old ribbons and makes one for each part.</para>
    /// <para>When to use: After the terrain is built and after the relief changes.</para>
    /// <para>Expected outcome: Ribbons under the columns, and an arrowhead after the last part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain view.</param>
    /// <param name="parts">The route's parts for the current ground.</param>
    public void Build(TerrainView terrain, ImmutableArray<RoutePart> parts)
    {
        foreach (MeshInstance3D node in _nodes)
        {
            node.QueueFree();
        }

        _nodes.Clear();
        for (int index = 0; index < parts.Length; index++)
        {
            RoutePart part = parts[index];
            var ribbon = new MeshInstance3D { Name = $"Route{index}", Mesh = RibbonMesh(part.Points), MaterialOverride = _material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            ribbon.CustomAabb = Box(part.Points);
            terrain.ColumnAt(part.Column).AddChild(ribbon);
            _nodes.Add(ribbon);
            if (index == parts.Length - 1)
            {
                var arrow = new MeshInstance3D { Name = "RouteArrow", Mesh = ArrowMesh(part.Points), MaterialOverride = _material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                arrow.CustomAabb = Box(part.Points);
                terrain.ColumnAt(part.Column).AddChild(arrow);
                _nodes.Add(arrow);
            }
        }
    }

    /// <summary>Gives a box that holds a part's points, grown by 3 units.</summary>
    /// <remarks>
    /// <para>Purpose: The custom box of a ribbon, so that it is not culled.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points.</param>
    private static Aabb Box(ImmutableArray<(double X, double Y, double Z)> points)
    {
        var low = new Vector3((float)points.Min(p => p.X) - 3f, (float)points.Min(p => p.Y) - 3f, (float)points.Min(p => p.Z) - 3f);
        var high = new Vector3((float)points.Max(p => p.X) + 3f, (float)points.Max(p => p.Y) + 3f, (float)points.Max(p => p.Z) + 3f);
        return new Aabb(low, high - low);
    }

    /// <summary>Makes the strip of triangles along a part.</summary>
    /// <remarks>
    /// <para>Purpose: Two vertices for each point, to the left and right of the direction of travel.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A mesh with one surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points.</param>
    private static ArrayMesh RibbonMesh(ImmutableArray<(double X, double Y, double Z)> points)
    {
        var vertices = new Vector3[points.Length * 2];
        for (int index = 0; index < points.Length; index++)
        {
            (double dx, double dz) = Direction(points, index);
            (double x, double y, double z) = points[index];
            vertices[index * 2] = new Vector3((float)(x - (dz * HalfWidth)), (float)y, (float)(z + (dx * HalfWidth)));
            vertices[(index * 2) + 1] = new Vector3((float)(x + (dz * HalfWidth)), (float)y, (float)(z - (dx * HalfWidth)));
        }

        var indices = new int[(points.Length - 1) * 6];
        for (int index = 0; index < points.Length - 1; index++)
        {
            int at = index * 6;
            int a = index * 2;
            (indices[at], indices[at + 1], indices[at + 2], indices[at + 3], indices[at + 4], indices[at + 5]) = (a, a + 1, a + 2, a + 1, a + 3, a + 2);
        }

        return Surface(vertices, indices);
    }

    /// <summary>Makes the arrowhead at the end of a part.</summary>
    /// <remarks>
    /// <para>Purpose: Shows which way the route goes.</para>
    /// <para>When to use: By <see cref="Build"/>, for the last part.</para>
    /// <para>Expected outcome: One triangle that points along the last piece.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points of the last part.</param>
    private static ArrayMesh ArrowMesh(ImmutableArray<(double X, double Y, double Z)> points)
    {
        (double dx, double dz) = Direction(points, points.Length - 1);
        (double x, double y, double z) = points[^1];
        var vertices = new Vector3[]
        {
            new((float)(x + (dx * 1.6)), (float)y, (float)(z + (dz * 1.6))),
            new((float)(x - (dz * 0.9)), (float)y, (float)(z + (dx * 0.9))),
            new((float)(x + (dz * 0.9)), (float)y, (float)(z - (dx * 0.9))),
        };
        return Surface(vertices, [0, 1, 2]);
    }

    /// <summary>Gives the direction of travel at a point.</summary>
    /// <remarks>
    /// <para>Purpose: The unit vector in X and Z from the previous to the next point.</para>
    /// <para>When to use: By the mesh builders.</para>
    /// <para>Expected outcome: A unit vector, or (1, 0) when the points coincide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points.</param>
    /// <param name="index">The point's index.</param>
    private static (double X, double Z) Direction(ImmutableArray<(double X, double Y, double Z)> points, int index)
    {
        (double X, double Y, double Z) before = points[Math.Max(index - 1, 0)];
        (double X, double Y, double Z) after = points[Math.Min(index + 1, points.Length - 1)];
        double dx = after.X - before.X;
        double dz = after.Z - before.Z;
        double length = Math.Sqrt((dx * dx) + (dz * dz));
        return length < 1e-9 ? (1.0, 0.0) : (dx / length, dz / length);
    }

    /// <summary>Wraps vertices and indices into a mesh.</summary>
    /// <remarks>
    /// <para>Purpose: One engine call for both builders.</para>
    /// <para>When to use: By the mesh builders.</para>
    /// <para>Expected outcome: A mesh with one surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="vertices">The vertices.</param>
    /// <param name="indices">The triangle indices.</param>
    private static ArrayMesh Surface(Vector3[] vertices, int[] indices)
    {
        var arrays = new GodotArray();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
