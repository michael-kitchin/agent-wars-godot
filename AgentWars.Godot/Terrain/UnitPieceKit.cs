using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The shared meshes, materials and symbol pictures of hovering pieces.</summary>
/// <remarks>
/// <para>Purpose: Makes one mesh for each shape and one material for each color, so a view with hundreds of pieces creates no new resource.</para>
/// <para>When to use: One kit for a layer of pieces.</para>
/// <para>Expected outcome: The same object for the same shape, color and opacity.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UnitPieceKit
{
    /// <summary>The roughness of the painted surface.</summary>
    internal const float Roughness = 0.5f;

    /// <summary>The metalness of the painted surface.</summary>
    internal const float Metallic = 0.05f;

    /// <summary>The bodies by number of layers, made when first needed.</summary>
    private readonly ArrayMesh?[] _layers = new ArrayMesh?[PieceGeometry.MaxLayers];

    /// <summary>The lit materials by color, opacity and draw priority.</summary>
    private readonly Dictionary<ModelPaint, ShaderMaterial> _paints = [];

    /// <summary>The crack meshes by level, pattern, place and shade.</summary>
    private readonly Dictionary<(CrackLevel Level, int Variant, bool IsTop, bool Pale), ArrayMesh> _cracks = [];

    private readonly Dictionary<float, ShaderMaterial> _selectionPaints = [];

    private readonly WeatherUniforms? _weather;

    /// <summary>Makes a kit whose paints take the given weather.</summary>
    /// <param name="weather">The map's weather, or null for pieces that take none, such as wrecks.</param>
    public UnitPieceKit(WeatherUniforms? weather = null) => _weather = weather;

    /// <summary>The symbol materials by picture, color, opacity and direction.</summary>
    private readonly Dictionary<(string, Color, float, bool), StandardMaterial3D> _symbols = [];

    /// <summary>The body of a tab.</summary>
    public ArrayMesh Tab { get; } = ToMesh(PieceMesh.Tab());

    /// <summary>The ring round a piece's top face.</summary>
    public ArrayMesh TopRing { get; } = RingMesh(PieceGeometry.RingCenter);

    /// <summary>The ring near a tab's edge.</summary>
    public ArrayMesh TabRing { get; } = RingMesh(PieceGeometry.TabRingCenter);

    /// <summary>The gold band of one selected layer.</summary>
    public ArrayMesh Band { get; } = ToMesh(PieceMesh.Band());

    /// <summary>The flat quad that carries a symbol.</summary>
    public QuadMesh Symbol { get; } = new() { Size = new Vector2((float)PieceGeometry.SymbolSquare, (float)PieceGeometry.SymbolSquare), Orientation = PlaneMesh.OrientationEnum.Y };

    /// <summary>The stalk, one unit tall, which a piece stretches to its height over the ground.</summary>
    public CylinderMesh Stalk { get; } = new() { TopRadius = (float)PieceGeometry.StalkRadius, BottomRadius = (float)PieceGeometry.StalkRadius, Height = 1f, RadialSegments = 10, Rings = 1 };

    /// <summary>The ball at the stalk's foot.</summary>
    public SphereMesh Foot { get; } = new() { Radius = (float)PieceGeometry.FootRadius, Height = (float)(2.0 * PieceGeometry.FootRadius), RadialSegments = 16, Rings = 8 };

    /// <summary>The thin outline at the rim of the player's piece under the pointer.</summary>
    public ArrayMesh HoverRing { get; } = BuildHoverRing();

    /// <summary>The unshaded material of the hover outline, which takes the mesh's own colors.</summary>
    public StandardMaterial3D HoverMaterial { get; } = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        RenderPriority = MapDrawOrder.PieceSymbols,
    };

    /// <summary>The ring that lies on the ground under a selected piece.</summary>
    public TorusMesh SelectionRing { get; } = new() { InnerRadius = (float)PieceGeometry.GroundRingInner, OuterRadius = (float)PieceGeometry.GroundRingOuter, Rings = 48, RingSegments = 8 };

    /// <summary>The gold of the selection ring, unlit and over the ground, so it stays readable under hills.</summary>
    public StandardMaterial3D SelectionMaterial { get; } = new()
    {
        AlbedoColor = TokenLayer.ToColor(ChromeColors.Selection),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        NoDepthTest = true,
        RenderPriority = MapDrawOrder.SelectionRings,
    };

    /// <summary>The soft round shadow of a piece, darkest at its middle and clear at its edge.</summary>
    public GradientTexture2D Shadow { get; } = MakeShadow();

    /// <summary>Gives the body of a piece of a number of layers.</summary>
    /// <param name="layers">From 1 to <see cref="PieceGeometry.MaxLayers"/>.</param>
    public ArrayMesh Layers(int layers) => _layers[layers - 1] ??= ToMesh(PieceMesh.Layers(layers));

    /// <summary>Makes the picture of the soft shadow.</summary>
    /// <remarks>
    /// <para>Purpose: The gradient is held until the texture has taken it.</para>
    /// <para>When to use: Once for each kit.</para>
    /// <para>Expected outcome: A radial picture, darkest at its middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static GradientTexture2D MakeShadow()
    {
        var gradient = new Gradient
        {
            InterpolationMode = Gradient.InterpolationModeEnum.Cubic,
            Offsets = [0f, 0.55f, 1f],
            Colors = [new Color(0f, 0f, 0f, (float)PieceGeometry.ShadowDarkness), new Color(0f, 0f, 0f, (float)(PieceGeometry.ShadowDarkness * 0.6)), new Color(0f, 0f, 0f, 0f)],
        };
        var texture = new GradientTexture2D
        {
            Width = 128,
            Height = 128,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
            Gradient = gradient,
        };
        GC.KeepAlive(gradient);
        return texture;
    }

    /// <summary>The dark or the pale mesh of a cracked disk.</summary>
    /// <remarks>
    /// <para>Purpose: Each is built once.</para>
    /// <para>When to use: By a damaged piece.</para>
    /// <para>Expected outcome: The mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">Light or heavy.</param>
    /// <param name="variant">The pattern.</param>
    /// <param name="isTop">Whether the disk is the top one.</param>
    /// <param name="pale">Whether it is the pale edge.</param>
    public ArrayMesh Crack(CrackLevel level, int variant, bool isTop, bool pale)
    {
        var key = (level, variant, isTop, pale);
        if (!_cracks.TryGetValue(key, out ArrayMesh? mesh))
        {
            mesh = ToMesh(CrackMesh.Of(level, variant, isTop, pale));
            _cracks[key] = mesh;
        }

        return mesh;
    }

    /// <summary>Gives the cached paint of a body, a tab, a stalk or a foot.</summary>
    /// <param name="color">The color.</param>
    /// <param name="alpha">The opacity.</param>
    /// <param name="rim">Where snow may lie on its top.</param>
    public ShaderMaterial Paint(RgbColor color, float alpha, PieceRim rim) => Paint(color, alpha, MapDrawOrder.PieceBodies, rim);

    /// <summary>Gives the cached paint of a ring on a top face.</summary>
    /// <param name="color">The color.</param>
    /// <param name="alpha">The opacity.</param>
    /// <param name="rim">Where snow may lie on it.</param>
    public ShaderMaterial RingPaint(RgbColor color, float alpha, PieceRim rim) => Paint(color, alpha, MapDrawOrder.PieceSymbols, rim);

    /// <summary>Gives the cached gold paint of a selection, which takes no weather so that snow never covers it.</summary>
    /// <param name="alpha">The opacity.</param>
    public ShaderMaterial SelectionRingPaint(float alpha)
    {
        if (!_selectionPaints.TryGetValue(alpha, out ShaderMaterial? material))
        {
            material = new ModelPaint(new Color(TokenLayer.ToColor(ChromeColors.Selection), alpha), Roughness, Metallic, MapDrawOrder.PieceSymbols, PieceRim.None).Make(null);
            _selectionPaints[alpha] = material;
        }

        return material;
    }

    /// <summary>Gives the lit material of a unit symbol.</summary>
    /// <remarks>
    /// <para>Purpose: The picture from <c>Assets/Units</c>, tinted and lit like the face it lies on.</para>
    /// <para>When to use: When a piece takes its look.</para>
    /// <para>Expected outcome: A material. A mirrored one flips the picture, not the quad, so the light falls on it the same way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The picture's name.</param>
    /// <param name="color">The tint.</param>
    /// <param name="alpha">How opaque it is.</param>
    /// <param name="mirror">Whether the picture faces the other way.</param>
    public StandardMaterial3D SymbolOf(string name, RgbColor color, float alpha, bool mirror)
    {
        var key = (name, TokenLayer.ToColor(color), alpha, mirror);
        if (!_symbols.TryGetValue(key, out StandardMaterial3D? material))
        {
            material = new StandardMaterial3D
            {
                AlbedoTexture = KeptResources.Load<Texture2D>($"res://Assets/Units/{name}.svg"),
                AlbedoColor = new Color(TokenLayer.ToColor(color), alpha),
                Roughness = Roughness,
                Metallic = Metallic,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
                RenderPriority = MapDrawOrder.PieceSymbols,
                Uv1Scale = new Vector3(mirror ? -1f : 1f, 1f, 1f),
                Uv1Offset = new Vector3(mirror ? 1f : 0f, 0f, 0f),
            };
            _symbols[key] = material;
        }

        return material;
    }

    /// <summary>Gives the cached paint for a color, an opacity, a priority and a rim.</summary>
    /// <param name="color">The color.</param>
    /// <param name="alpha">The opacity.</param>
    /// <param name="priority">The draw priority.</param>
    /// <param name="rim">Where snow may lie.</param>
    private ShaderMaterial Paint(RgbColor color, float alpha, int priority, PieceRim rim)
    {
        var key = new ModelPaint(new Color(TokenLayer.ToColor(color), alpha), Roughness, Metallic, priority, rim);
        if (!_paints.TryGetValue(key, out ShaderMaterial? material))
        {
            material = key.Make(_weather);
            _paints[key] = material;
        }

        return material;
    }

    /// <summary>A ring of the width of the top face's ring round a center line.</summary>
    private static ArrayMesh RingMesh(double center) =>
        ToMesh(PieceMesh.Ring(center - (PieceGeometry.RingWidth / 2.0), center + (PieceGeometry.RingWidth / 2.0)));

    /// <summary>Turns a mesh without an engine type into the engine's.</summary>
    private static ArrayMesh ToMesh(PieceMeshData data)
    {
        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = data.Positions.Select(point => new Vector3((float)point.X, (float)point.Y, (float)point.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = data.Normals.Select(normal => new Vector3((float)normal.X, (float)normal.Y, (float)normal.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = data.Indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>Builds the hover outline: a dark hairline inside a gold band, at the rim of the top face.</summary>
    private static ArrayMesh BuildHoverRing()
    {
        const int segments = PieceMesh.Segments;
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var indices = new List<int>();
        (double Inner, double Outer, Color Color)[] bands =
        [
            (HoverOutline.DarkInner, HoverOutline.DarkOuter, new Color(TokenLayer.ToColor(HoverOutline.Dark), (float)HoverOutline.DarkAlpha)),
            (HoverOutline.DarkOuter, HoverOutline.LightOuter, TokenLayer.ToColor(HoverOutline.Light)),
        ];
        foreach ((double inner, double outer, Color color) in bands)
        {
            int first = vertices.Count;
            for (int index = 0; index < segments; index++)
            {
                double angle = index * 2.0 * Math.PI / segments;
                vertices.Add(new Vector3((float)(inner * PieceGeometry.Radius * Math.Cos(angle)), 0f, (float)(inner * PieceGeometry.Radius * Math.Sin(angle))));
                vertices.Add(new Vector3((float)(outer * PieceGeometry.Radius * Math.Cos(angle)), 0f, (float)(outer * PieceGeometry.Radius * Math.Sin(angle))));
                colors.Add(color);
                colors.Add(color);
            }

            for (int index = 0; index < segments; index++)
            {
                int next = (index + 1) % segments;
                int a = first + (index * 2);
                int c = first + (next * 2);
                indices.AddRange([a, a + 1, c, a + 1, c + 1, c]);
            }
        }

        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
