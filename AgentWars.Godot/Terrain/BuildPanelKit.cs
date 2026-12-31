using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The meshes and materials that every build panel shares.</summary>
/// <remarks>
/// <para>Purpose: All panels are the same size, so one board mesh and one post mesh serve them, and a material is made once for each color.</para>
/// <para>When to use: One for each <see cref="BuildPanelLayer"/>.</para>
/// <para>Expected outcome: Meshes and cached materials.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BuildPanelKit
{
    /// <summary>The corners' radius as a share of the board's height.</summary>
    private const float CornerShare = 0.1f;

    /// <summary>The steps round one corner.</summary>
    private const int CornerSteps = 4;

    /// <summary>How far below the ground a post starts, so that it meets a slope.</summary>
    private const float PostDepth = 3f;

    /// <summary>The materials by color.</summary>
    private readonly Dictionary<Color, ShaderMaterial> _materials = [];

    private readonly WeatherUniforms? _weather;

    /// <summary>Makes a kit whose paints take the given weather.</summary>
    /// <param name="weather">The map's weather, or null for none.</param>
    public BuildPanelKit(WeatherUniforms? weather = null) => _weather = weather;

    /// <summary>The height of the middle of the board above the ground.</summary>
    public static float BoardHeight => (float)(PanelGeometry.Clearance + (PanelGeometry.Height * Math.Cos(PanelGeometry.LeanDegrees * Math.PI / 180.0) / 2.0));

    /// <summary>The height of a post's middle above the ground.</summary>
    public static float PostMiddle => (BoardHeight - PostDepth) / 2f;

    /// <summary>The bold font of the panels' text.</summary>
    public static Font TextFont => ChromeTheme.Bold;

    /// <summary>The board: surface 0 is the face, surface 1 the border, the sides and the back.</summary>
    public ArrayMesh Board { get; } = BuildBoard();

    /// <summary>A post, from below the ground to the middle of the board.</summary>
    public CylinderMesh Post { get; } = new()
    {
        TopRadius = (float)PanelGeometry.PostRadius,
        BottomRadius = (float)PanelGeometry.PostRadius,
        Height = BoardHeight + PostDepth,
        RadialSegments = 8,
        Rings = 1,
    };

    /// <summary>Gives the lit material of a color, which casts the sun's shadow and lies over the place names.</summary>
    /// <param name="color">The color.</param>
    public ShaderMaterial Paint(Color color)
    {
        if (!_materials.TryGetValue(color, out ShaderMaterial? material))
        {
            // Drawn with the transparent parts, as the pieces are, so that names and the selection ring, which have no depth test, lie under it.
            material = new ModelPaint(color, 0.6f, 0f, MapDrawOrder.PieceBodies, PieceRim.None).Make(_weather);
            _materials[color] = material;
        }

        return material;
    }

    /// <summary>The points round a rounded rectangle, counter-clockwise as seen from the front.</summary>
    private static List<(Vector2 At, Vector2 Out)> Outline(float width, float height, float radius)
    {
        List<(Vector2, Vector2)> points = [];
        Vector2[] corners = [new(1f, 1f), new(-1f, 1f), new(-1f, -1f), new(1f, -1f)];
        for (int corner = 0; corner < corners.Length; corner++)
        {
            var center = new Vector2(corners[corner].X * ((width / 2f) - radius), corners[corner].Y * ((height / 2f) - radius));
            for (int step = 0; step <= CornerSteps; step++)
            {
                float angle = Mathf.Pi / 2f * (corner + ((float)step / CornerSteps));
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                points.Add((center + (outward * radius), outward));
            }
        }

        return points;
    }

    /// <summary>Adds one corner of a triangle.</summary>
    private static void Put(SurfaceTool tool, Vector2 at, float z, Vector3 normal)
    {
        tool.SetNormal(normal);
        tool.AddVertex(new Vector3(at.X, at.Y, z));
    }

    /// <summary>Builds the board as a slab with rounded corners, with the face apart from the rest so it takes its own color.</summary>
    private static ArrayMesh BuildBoard()
    {
        float width = (float)PanelGeometry.Width;
        float height = (float)PanelGeometry.Height;
        float half = (float)PanelGeometry.Thickness / 2f;
        float border = height * (float)PanelGeometry.BorderShare;
        List<(Vector2 At, Vector2 Out)> outer = Outline(width, height, height * CornerShare);
        List<(Vector2 At, Vector2 Out)> inner = Outline(width - (2f * border), height - (2f * border), (height * CornerShare) - border);

        var face = new SurfaceTool();
        face.Begin(Mesh.PrimitiveType.Triangles);
        var rim = new SurfaceTool();
        rim.Begin(Mesh.PrimitiveType.Triangles);
        for (int index = 0; index < outer.Count; index++)
        {
            int next = (index + 1) % outer.Count;

            // Godot's front faces wind clockwise as seen from the side they face.
            Put(face, Vector2.Zero, half, Vector3.Back);
            Put(face, inner[next].At, half, Vector3.Back);
            Put(face, inner[index].At, half, Vector3.Back);

            foreach (Vector2 at in new[] { outer[index].At, inner[index].At, outer[next].At, inner[index].At, inner[next].At, outer[next].At })
            {
                Put(rim, at, half, Vector3.Back);
            }

            Put(rim, Vector2.Zero, -half, Vector3.Forward);
            Put(rim, outer[index].At, -half, Vector3.Forward);
            Put(rim, outer[next].At, -half, Vector3.Forward);

            var from = new Vector3(outer[index].Out.X, outer[index].Out.Y, 0f);
            var to = new Vector3(outer[next].Out.X, outer[next].Out.Y, 0f);
            Put(rim, outer[index].At, half, from);
            Put(rim, outer[next].At, half, to);
            Put(rim, outer[next].At, -half, to);
            Put(rim, outer[index].At, half, from);
            Put(rim, outer[next].At, -half, to);
            Put(rim, outer[index].At, -half, from);
        }

        ArrayMesh first = face.Commit();
        ArrayMesh board = rim.Commit(first);
        GC.KeepAlive(first);
        return board;
    }
}
