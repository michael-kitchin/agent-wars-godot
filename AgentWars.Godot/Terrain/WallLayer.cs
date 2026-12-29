using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The fortification walls of a board.</summary>
/// <remarks>
/// <para>Purpose: Stands a wall (<see cref="FortificationWalls"/>) on every fortified hex or battle cell, with sides in its controller's color and cream caps that take no snow. The walls are lit, cast shadows, follow the ground's relief and draw over the clouds. They take no click. Airports, seaports and cities are drawn by <see cref="InfraLayer"/>. There is one mesh for each terrain column, with one surface for the caps and one for the sides of each color.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Show(MapBoard)"/> when a view arrives and <see cref="Refresh"/> after the relief changes.</para>
/// <para>Expected outcome: Walls stand on the ground and scroll with their terrain column.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class WallLayer : IGroundLayer
{
    /// <summary>The terrain that the walls stand on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The paints, made once for each color.</summary>
    private readonly Dictionary<ModelPaint, ShaderMaterial> _paints = [];

    /// <summary>The marks of the last view.</summary>
    private IReadOnlyList<HexMarks> _marks = [];

    /// <summary>The nodes made for the last build, by terrain column.</summary>
    private readonly Dictionary<int, MeshInstance3D> _nodes = [];

    /// <summary>The marks that each column's node was built from, by column.</summary>
    private readonly Dictionary<int, List<HexMarks>> _built = [];

    /// <summary>Joins the layer to a terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Meshes become children of the terrain's columns, and their paints take its weather.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: An empty layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    public WallLayer(TerrainView terrain) => _terrain = terrain;

    /// <summary>Draws the walls of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the meshes of the last view.</para>
    /// <para>When to use: When a new view arrives.</para>
    /// <para>Expected outcome: The walls of the board stand on the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public void Show(MapBoard board) => Show(board.Marks);

    /// <summary>Shows walls that the caller worked out.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has no <see cref="MapBoard"/>, so its scene gives the rows of <c>BattleGround.Walls</c> directly. The layer builds only the columns whose rows changed.</para>
    /// <para>When to use: When a battle opens and when a view changes a fortified cell.</para>
    /// <para>Expected outcome: The walls of the rows are drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="marks">The rows to draw.</param>
    public void Show(IReadOnlyList<HexMarks> marks)
    {
        _marks = marks;
        Rebuild(_terrain.Ground!, false);
    }

    /// <summary>Builds the meshes again on the current ground.</summary>
    /// <remarks>
    /// <para>Purpose: The walls stand on the ground, so a new relief needs new heights.</para>
    /// <para>When to use: After the relief changes.</para>
    /// <para>Expected outcome: One mesh for each column that has a wall.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground) => Rebuild(ground, true);

    /// <summary>Builds the meshes of the columns whose walls changed.</summary>
    /// <remarks>
    /// <para>Purpose: A new turn rarely changes a fortification, so a column whose marks are the same as the last build's keeps its mesh, and the turn change does not rebuild every mesh.</para>
    /// <para>When to use: By <see cref="Show(IReadOnlyList{HexMarks})"/> and <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: A mesh for each column that has walls, and none for a column that has none.</para>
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
            if (marks.FortificationLevel <= 0)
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

            var node = new MeshInstance3D { Name = $"Walls{column}", Mesh = MeshOf(ground, list), CastShadow = GeometryInstance3D.ShadowCastingSetting.On };
            _terrain.ColumnAt(column).AddChild(node);
            _nodes[column] = node;
            _built[column] = list;
        }
    }

    /// <summary>Makes the mesh of the walls of one column.</summary>
    /// <remarks>
    /// <para>Purpose: A paint has one color, so the sides of each controller's color are a surface of their own, and all caps share one.</para>
    /// <para>When to use: By <see cref="Rebuild"/>.</para>
    /// <para>Expected outcome: The mesh, with a paint on every surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="list">The fortified hexes of the column.</param>
    private ArrayMesh MeshOf(DrawnGround ground, List<HexMarks> list)
    {
        SurfaceFrame frame = ground.Surface.Frame;
        List<Vector3> caps = [];
        Dictionary<RgbColor, List<Vector3>> sides = [];
        foreach (HexMarks marks in list)
        {
            if (!sides.TryGetValue(marks.WallColor, out List<Vector3>? colored))
            {
                colored = [];
                sides[marks.WallColor] = colored;
            }

            WorldPoint center = frame.WorldAt(HexGrid.Center(marks.Cell));
            PlanePoint[] ring = [.. HexGrid.Boundary(marks.Cell).Select(point => Aligned(frame.WorldAt(point), center, frame.WorldWidth))];
            foreach (WallPart part in FortificationWalls.Parts(ring, FortificationWalls.CornerCount(marks.Cell), marks.FortificationLevel))
            {
                WallSolid solid = WallMesh.Of(part, ground.HeightAt);
                caps.AddRange(solid.Caps.Select(ToVector));
                colored.AddRange(solid.Sides.Select(ToVector));
            }
        }

        var mesh = new ArrayMesh();
        Add(mesh, caps, PaintOf(WallDimensions.CapColor, snow: false));
        foreach ((RgbColor color, List<Vector3> triangles) in sides)
        {
            Add(mesh, triangles, PaintOf(color, snow: true));
        }

        return mesh;
    }

    /// <summary>Adds a painted surface to a mesh, or nothing when it has no triangles.</summary>
    /// <param name="mesh">The mesh.</param>
    /// <param name="triangles">Three corners for each triangle.</param>
    /// <param name="paint">The surface's material.</param>
    private static void Add(ArrayMesh mesh, List<Vector3> triangles, ShaderMaterial paint)
    {
        if (triangles.Count == 0)
        {
            return;
        }

        HintMeshes.AddSurface(mesh, triangles);
        mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, paint);
    }

    /// <summary>Gives the paint of one color.</summary>
    /// <param name="color">The color.</param>
    /// <param name="snow">Whether snow lies on it.</param>
    private ShaderMaterial PaintOf(RgbColor color, bool snow)
    {
        var key = new ModelPaint(TokenLayer.ToColor(color), UnitPieceKit.Roughness, UnitPieceKit.Metallic, MapDrawOrder.FortificationWalls, PieceRim.None, snow);
        if (!_paints.TryGetValue(key, out ShaderMaterial? material))
        {
            material = key.Make(_terrain.Weather);
            _paints[key] = material;
        }

        return material;
    }

    /// <summary>Gives a point as the engine's vector.</summary>
    /// <param name="point">The point.</param>
    private static Vector3 ToVector(HintPoint point) => new((float)point.X, (float)point.Y, (float)point.Z);

    /// <summary>Shifts a boundary point to the side of the hex's center that is nearest.</summary>
    /// <remarks>
    /// <para>Purpose: A hex on the 180th meridian has corners on both edges of the map.</para>
    /// <para>When to use: By <see cref="MeshOf"/>.</para>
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
}
