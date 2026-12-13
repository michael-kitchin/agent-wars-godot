using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;
using GodotArray = Godot.Collections.Array;

namespace AgentWars.Godot.Terrain;

/// <summary>The city, airport and seaport marks, the rubble and the fortification ticks of a board.</summary>
/// <remarks>
/// <para>Purpose: Draws flat shapes that lie on the ground, so they follow its relief like <see cref="RouteLayer"/>: small squares for cities, triangles for airports and diamonds for seaports, in a row below each hex's coin, with a dark shape for each one lost, and inward ticks on every edge of a fortified hex in its controller's color. There is one mesh for each kind and terrain column.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Show"/> when a view arrives and <see cref="Refresh"/> after the relief changes.</para>
/// <para>Expected outcome: Marks lie on the ground and scroll with their terrain column.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MarkLayer : IGroundLayer
{
    /// <summary>The most shapes drawn for one kind in one hex.</summary>
    private const int MaxShapes = 6;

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

    /// <summary>The nodes made for the last build.</summary>
    private readonly List<MeshInstance3D> _nodes = [];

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
        Refresh(_terrain.Ground!);
    }

    /// <summary>Builds the meshes again on the current ground.</summary>
    /// <remarks>
    /// <para>Purpose: The marks lie on the ground, so a new relief needs new heights.</para>
    /// <para>When to use: After a view arrives and after the relief changes.</para>
    /// <para>Expected outcome: One mesh for each kind and column that has marks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground)
    {
        foreach (MeshInstance3D node in _nodes)
        {
            node.QueueFree();
        }

        _nodes.Clear();
        SurfaceFrame frame = ground.Surface.Frame;
        Dictionary<(int Column, string Kind), MarkMesh> meshes = [];
        foreach (HexMarks marks in _marks)
        {
            AddHex(meshes, ground, frame, marks);
        }

        foreach (((int column, string kind), MarkMesh mesh) in meshes.OrderBy(pair => pair.Key))
        {
            var node = new MeshInstance3D { Name = $"Marks{kind}{column}", Mesh = mesh.Build(), MaterialOverride = Material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _terrain.ColumnAt(column).AddChild(node);
            _nodes.Add(node);
        }
    }

    /// <summary>Adds the shapes and ticks of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lays the rows of shapes and the ticks out in world units.</para>
    /// <para>When to use: By <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: The hex's shapes are in the meshes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="meshes">The meshes by column and kind.</param>
    /// <param name="ground">The ground.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="marks">The hex's marks.</param>
    private static void AddHex(Dictionary<(int Column, string Kind), MarkMesh> meshes, DrawnGround ground, SurfaceFrame frame, HexMarks marks)
    {
        WorldPoint center = frame.WorldAt(HexGrid.Center(marks.Cell));
        int column = TerrainColumns.IndexOf(frame, center.X);
        PlanePoint[] ring = [.. HexGrid.Boundary(marks.Cell).Select(point => Aligned(frame.WorldAt(point), center, frame.WorldWidth))];
        double radius = ring.Average(point => Math.Sqrt(Math.Pow(point.X - center.X, 2) + Math.Pow(point.Y - center.Z, 2)));
        double size = Math.Clamp(radius * 0.09, 0.5, 1.3);
        MarkMesh Mesh(string kind)
        {
            if (!meshes.TryGetValue((column, kind), out MarkMesh? mesh))
            {
                mesh = new MarkMesh(ground);
                meshes[(column, kind)] = mesh;
            }

            return mesh;
        }

        (string Kind, int Start, int Now, Color Color, double Row, int Shape)[] rows =
        [
            ("city", marks.Start.UrbanCells, marks.Now.UrbanCells, new Color(0.96f, 0.96f, 0.92f), 0.50, 0),
            ("airport", marks.Start.Airports, marks.Now.Airports, new Color(0.62f, 0.82f, 1f), 0.64, 1),
            ("seaport", marks.Start.Seaports, marks.Now.Seaports, new Color(0.35f, 0.9f, 0.85f), 0.78, 2),
        ];
        foreach ((string kind, int start, int now, Color color, double row, int shape) in rows)
        {
            for (int index = 0; index < Math.Min(start, MaxShapes); index++)
            {
                double x = center.X + ((index - (Math.Min(start, MaxShapes) - 1) / 2.0) * size * 2.4);
                bool lost = index >= now;
                MarkMesh target = Mesh(lost ? "rubble" : kind);
                target.AddShape(shape, x, center.Z + (radius * row), size * 1.35, new Color(0.05f, 0.07f, 0.1f), 0.0);
                target.AddShape(shape, x, center.Z + (radius * row), size, lost ? new Color(0.55f, 0.25f, 0.2f) : color, 0.08);
            }
        }

        if (marks.TicksPerEdge > 0 && marks.Controller.Seat is not null)
        {
            Color tick = TokenLayer.ToColor(SeatPalettes.Of(marks.Controller).Bar);
            foreach (TickSegment segment in FortificationTicks.Segments(ring, ring.Length < 6 ? ring.Length : 6, marks.TicksPerEdge, Math.Max(radius * 0.18, 0.8)))
            {
                Mesh("ticks").AddLine(segment.From, segment.To, Math.Max(size * 0.5, 0.2), tick);
            }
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

    /// <summary>The triangles of one kind in one column.</summary>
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

        /// <summary>Adds a square, a triangle or a diamond.</summary>
        /// <remarks>
        /// <para>Purpose: The three shapes tell the kinds apart without color.</para>
        /// <para>When to use: For each city, airport or seaport.</para>
        /// <para>Expected outcome: Triangles in the mesh.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="shape">0 for a square, 1 for a triangle, 2 for a diamond.</param>
        /// <param name="x">The center X.</param>
        /// <param name="z">The center Z.</param>
        /// <param name="size">The half width.</param>
        /// <param name="color">The color.</param>
        /// <param name="lift">How far above the line of marks the triangle is raised, so an outline can lie under a shape.</param>
        public void AddShape(int shape, double x, double z, double size, Color color, double lift)
        {
            (double, double)[] corners = shape switch
            {
                0 => [(-size, -size), (size, -size), (size, size), (-size, size)],
                1 => [(0, -size * 1.2), (size * 1.1, size), (-size * 1.1, size)],
                _ => [(0, -size * 1.3), (size * 1.3, 0), (0, size * 1.3), (-size * 1.3, 0)],
            };
            for (int index = 1; index < corners.Length - 1; index++)
            {
                AddTriangle((x + corners[0].Item1, z + corners[0].Item2), (x + corners[index].Item1, z + corners[index].Item2), (x + corners[index + 1].Item1, z + corners[index + 1].Item2), color, lift);
            }
        }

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
            AddTriangle(a, b, c, color, 0.0);
            AddTriangle(a, c, d, color, 0.0);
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
            var arrays = new GodotArray();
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
        /// <param name="lift">How far above the line of marks the triangle is raised, so an outline can lie under a shape.</param>
        private void AddTriangle((double X, double Z) a, (double X, double Z) b, (double X, double Z) c, Color color, double lift)
        {
            foreach ((double x, double z) in new[] { a, b, c })
            {
                _vertices.Add(new Vector3((float)x, (float)(_ground.HeightAt(x, z) + Lift + lift), (float)z));
                _colors.Add(color);
            }
        }
    }
}
