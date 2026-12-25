using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;
using GodotArray = Godot.Collections.Array;

namespace AgentWars.Godot.Terrain;

/// <summary>The fortification ticks of a board.</summary>
/// <remarks>
/// <para>Purpose: Draws inward ticks on every edge of a fortified hex in its controller's color, lying on the ground so they follow its relief like <see cref="RouteLayer"/>. Airports, seaports and cities are drawn by <see cref="InfraLayer"/>. There is one mesh for each terrain column.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Show"/> when a view arrives and <see cref="Refresh"/> after the relief changes.</para>
/// <para>Expected outcome: Ticks lie on the ground and scroll with their terrain column.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MarkLayer : IGroundLayer
{
    /// <summary>The height of a mark above the ground.</summary>
    private const double Lift = 0.12;

    /// <summary>The terrain that the marks lie on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The material shared by every mesh, which reads vertex colors.</summary>
    private static readonly StandardMaterial3D Material = new()
    {
        VertexColorUseAsAlbedo = true,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    /// <summary>The marks of the last view.</summary>
    private IReadOnlyList<HexMarks> _marks = [];

    /// <summary>The nodes made for the last build, by terrain column.</summary>
    private readonly Dictionary<int, MeshInstance3D> _nodes = [];

    /// <summary>The marks that each column's node was built from, by column.</summary>
    private readonly Dictionary<int, List<HexMarks>> _built = [];

    /// <summary>Joins the layer to a terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Meshes become children of the terrain's columns.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: An empty layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    public MarkLayer(TerrainView terrain) => _terrain = terrain;

    /// <summary>Draws the marks of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the meshes of the last view.</para>
    /// <para>When to use: When a new view arrives.</para>
    /// <para>Expected outcome: The marks of the board lie on the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public void Show(MapBoard board)
    {
        _marks = board.Marks;
        Rebuild(_terrain.Ground!, false);
    }

    /// <summary>Builds the meshes again on the current ground.</summary>
    /// <remarks>
    /// <para>Purpose: The marks lie on the ground, so a new relief needs new heights.</para>
    /// <para>When to use: After the relief changes.</para>
    /// <para>Expected outcome: One mesh for each column that has ticks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <summary>Shows ticks that the caller worked out.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has no <see cref="MapBoard"/>, so its scene gives the rows of <c>BattleGround.Ticks</c> directly. The layer builds only the columns whose rows changed.</para>
    /// <para>When to use: When a battle opens and when a view changes a fortified cell.</para>
    /// <para>Expected outcome: The ticks of the rows are drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="marks">The rows to draw.</param>
    public void Show(IReadOnlyList<HexMarks> marks)
    {
        _marks = marks;
        Rebuild(_terrain.Ground!, false);
    }

    public void Refresh(DrawnGround ground) => Rebuild(ground, true);

    /// <summary>Builds the meshes of the columns whose ticks changed.</summary>
    /// <remarks>
    /// <para>Purpose: A new turn rarely changes a fortification, so a column whose ticks are the same as the last build's keeps its mesh, and the turn change does not rebuild every mesh.</para>
    /// <para>When to use: By <see cref="Show"/> and <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: A mesh for each column that has ticks, and none for a column that has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="all">Whether to rebuild every column, as when the ground's heights changed.</param>
    private void Rebuild(DrawnGround ground, bool all)
    {
        SurfaceFrame frame = ground.Surface.Frame;
        Dictionary<int, List<HexMarks>> wanted = [];
        foreach (HexMarks marks in _marks)
        {
            if (marks.TicksPerEdge <= 0)
            {
                continue;
            }

            int column = TerrainColumns.IndexOf(frame, frame.WorldAt(HexGrid.Center(marks.Cell)).X);
            if (!wanted.TryGetValue(column, out List<HexMarks>? list))
            {
                list = [];
                wanted[column] = list;
            }

            list.Add(marks);
        }

        foreach (int column in _built.Keys.ToArray())
        {
            if (all || !wanted.TryGetValue(column, out List<HexMarks>? kept) || !kept.SequenceEqual(_built[column]))
            {
                _nodes[column].QueueFree();
                _nodes.Remove(column);
                _built.Remove(column);
            }
        }

        foreach ((int column, List<HexMarks> list) in wanted.OrderBy(pair => pair.Key))
        {
            if (_built.ContainsKey(column))
            {
                continue;
            }

            var mesh = new MarkMesh(ground);
            foreach (HexMarks marks in list)
            {
                AddHex(mesh, frame, marks);
            }

            var node = new MeshInstance3D { Name = $"Ticks{column}", Mesh = mesh.Build(), MaterialOverride = Material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _terrain.ColumnAt(column).AddChild(node);
            _nodes[column] = node;
            _built[column] = list;
        }
    }

    /// <summary>Adds the ticks of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lays the ticks out in world units.</para>
    /// <para>When to use: By <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: The hex's ticks are in its column's mesh. A hex without a fortification adds nothing, and one whose controller is unknown has gray ticks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh of the hex's column.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="marks">The hex's marks.</param>
    private static void AddHex(MarkMesh mesh, SurfaceFrame frame, HexMarks marks)
    {
        WorldPoint center = frame.WorldAt(HexGrid.Center(marks.Cell));
        PlanePoint[] ring = [.. HexGrid.Boundary(marks.Cell).Select(point => Aligned(frame.WorldAt(point), center, frame.WorldWidth))];
        double radius = ring.Average(point => Math.Sqrt(Math.Pow(point.X - center.X, 2) + Math.Pow(point.Y - center.Z, 2)));
        Color color = TokenLayer.ToColor(marks.TickColor);
        foreach (TickSegment segment in FortificationTicks.Segments(ring, Math.Min(ring.Length, 6), marks.TicksPerEdge, Math.Max(radius * 0.18, 0.8)))
        {
            mesh.AddLine(segment.From, segment.To, Math.Clamp(radius * 0.045, 0.25, 0.65), color);
        }
    }

    /// <summary>Shifts a boundary point to the side of the hex's center that is nearest.</summary>
    /// <remarks>
    /// <para>Purpose: A hex on the 180th meridian has corners on both edges of the map.</para>
    /// <para>When to use: By <see cref="AddHex"/>.</para>
    /// <para>Expected outcome: A point within half a map width of the center.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point.</param>
    /// <param name="center">The hex's center.</param>
    /// <param name="width">The world width of the map.</param>
    private static PlanePoint Aligned(WorldPoint point, WorldPoint center, double width)
    {
        double x = point.X;
        if (x - center.X > width / 2.0)
        {
            x -= width;
        }
        else if (center.X - x > width / 2.0)
        {
            x += width;
        }

        return new PlanePoint(x, point.Z);
    }

    /// <summary>The triangles of one column.</summary>
    /// <remarks>
    /// <para>Purpose: Collects flat shapes at ground height, then makes the mesh.</para>
    /// <para>When to use: Only by <see cref="MarkLayer"/>.</para>
    /// <para>Expected outcome: One <see cref="ArrayMesh"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class MarkMesh
    {
        /// <summary>The ground.</summary>
        private readonly DrawnGround _ground;

        /// <summary>The vertices.</summary>
        private readonly List<Vector3> _vertices = [];

        /// <summary>The vertex colors.</summary>
        private readonly List<Color> _colors = [];

        /// <summary>Starts an empty mesh.</summary>
        /// <remarks>
        /// <para>Purpose: Remembers the ground for heights.</para>
        /// <para>When to use: By <see cref="MarkLayer"/>.</para>
        /// <para>Expected outcome: An empty collection.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="ground">The ground.</param>
        public MarkMesh(DrawnGround ground) => _ground = ground;

        /// <summary>Adds a thin rectangle between two points.</summary>
        /// <remarks>
        /// <para>Purpose: A fortification tick.</para>
        /// <para>When to use: For each tick segment.</para>
        /// <para>Expected outcome: Two triangles in the mesh.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="from">The start.</param>
        /// <param name="to">The end.</param>
        /// <param name="width">The width.</param>
        /// <param name="color">The color.</param>
        public void AddLine(PlanePoint from, PlanePoint to, double width, Color color)
        {
            double dx = to.X - from.X;
            double dz = to.Y - from.Y;
            double length = Math.Sqrt((dx * dx) + (dz * dz));
            if (length < 1e-9)
            {
                return;
            }

            double nx = -dz / length * width / 2.0;
            double nz = dx / length * width / 2.0;
            (double, double) a = (from.X - nx, from.Y - nz);
            (double, double) b = (from.X + nx, from.Y + nz);
            (double, double) c = (to.X + nx, to.Y + nz);
            (double, double) d = (to.X - nx, to.Y - nz);
            AddTriangle(a, b, c, color);
            AddTriangle(a, c, d, color);
        }

        /// <summary>Makes the mesh.</summary>
        /// <remarks>
        /// <para>Purpose: One surface with vertex colors.</para>
        /// <para>When to use: Once all shapes are added.</para>
        /// <para>Expected outcome: An array mesh.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public ArrayMesh Build()
        {
            // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
            using var arrays = new GodotArray();
            arrays.Resize((int)global::Godot.Mesh.ArrayType.Max);
            arrays[(int)global::Godot.Mesh.ArrayType.Vertex] = _vertices.ToArray();
            arrays[(int)global::Godot.Mesh.ArrayType.Color] = _colors.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(global::Godot.Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }

        /// <summary>Adds one triangle at ground height.</summary>
        /// <remarks>
        /// <para>Purpose: Each corner gets its own height, so the shape follows the ground.</para>
        /// <para>When to use: By the shape methods.</para>
        /// <para>Expected outcome: Three vertices.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="a">The first corner.</param>
        /// <param name="b">The second corner.</param>
        /// <param name="c">The third corner.</param>
        /// <param name="color">The color.</param>
        private void AddTriangle((double X, double Z) a, (double X, double Z) b, (double X, double Z) c, Color color)
        {
            foreach ((double x, double z) in new[] { a, b, c })
            {
                _vertices.Add(new Vector3((float)x, (float)(_ground.HeightAt(x, z) + Lift), (float)z));
                _colors.Add(color);
            }
        }
    }
}
