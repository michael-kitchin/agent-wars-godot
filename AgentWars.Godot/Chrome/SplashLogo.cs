using AgentWars.Presentation.Map;
using AgentWars.Presentation.Splash;
using AgentWars.Presentation.Style;
using Godot;
using Environment = Godot.Environment;

namespace AgentWars.Godot.Chrome;

/// <summary>The "AW" in a hexagon ring, drawn as side-lit 3D on the startup splash.</summary>
/// <remarks>
/// <para>Purpose: Draws the mark in a world of its own with a transparent ground, so the title backdrop's scene and camera are never touched and no square edge shows.</para>
/// <para>When to use: Inside a stretching <see cref="SubViewportContainer"/>, which gives it its size.</para>
/// <para>Expected outcome: A still picture of the yellow mark, lit from the left, with its extruded sides showing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class SplashLogo : SubViewport
{
    /// <summary>The font of the letters, a bundled file so every machine draws the same outlines.</summary>
    private const string FontPath = "res://Assets/Fonts/noto-sans-latin-600-normal.woff2";

    /// <summary>The distance from the ring's middle to an outer corner.</summary>
    private const double OuterRadius = 1.0;

    /// <summary>The width of the ring's band.</summary>
    private const double BandWidth = 0.16;

    /// <summary>The ring's thickness.</summary>
    private const double RingDepth = 0.18;

    /// <summary>The width and depth of the 45° bevel on the front edges.</summary>
    private const double ChamferWidth = 0.025;

    /// <summary>Builds the mark, its lights and its camera.</summary>
    /// <remarks>
    /// <para>Purpose: Everything is made here, so the viewport is complete when it enters the tree.</para>
    /// <para>When to use: Once, by the splash screen.</para>
    /// <para>Expected outcome: A finished scene with nothing that moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SplashLogo()
    {
        OwnWorld3D = true;
        TransparentBg = true;
        Msaa3D = Msaa.Msaa4X;
        AddChild(Mark());
        AddChild(Light(new Vector3(-3f, 1.6f, 2.2f), 1.8f));
        AddChild(Light(new Vector3(3f, 0.4f, 1.5f), 0.25f));
        AddChild(new WorldEnvironment { Environment = Ambient() });
        AddChild(new Camera3D { Fov = 30f, Position = new Vector3(0f, 0f, 4.6f), Current = true });
    }

    /// <summary>Makes the ring and the letters, turned so the extruded sides catch the light.</summary>
    /// <remarks>
    /// <para>Purpose: Both share one material in the icon's yellow.</para>
    /// <para>When to use: While the viewport is built.</para>
    /// <para>Expected outcome: A node with two meshes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The mark.</returns>
    private static Node3D Mark()
    {
        var material = new StandardMaterial3D { AlbedoColor = ChromeTheme.ToColor(RgbColor.FromHex(SplashModel.LogoHex)), Metallic = 0.25f, Roughness = 0.32f, MetallicSpecular = 0.6f };
        var mark = new Node3D { Name = "Mark", RotationDegrees = new Vector3(6f, -18f, 0f) };
        mark.AddChild(new MeshInstance3D { Name = "Ring", Mesh = Ring(), MaterialOverride = material });
        var letters = new TextMesh
        {
            Text = "AW",
            Font = GD.Load<FontFile>(FontPath),
            FontSize = 64,
            PixelSize = 0.0105f,
            Depth = 0.14f,
            CurveStep = 0.5f,
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        // The line box is centered and the capitals sit low in it, so the letters move by the middle of their own shape.
        mark.AddChild(new MeshInstance3D { Name = "Letters", Mesh = letters, MaterialOverride = material, Position = new Vector3(0f, -letters.GetAabb().GetCenter().Y, 0f) });
        return mark;
    }

    /// <summary>Makes the mesh of the ring.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the plain numbers into an engine mesh.</para>
    /// <para>When to use: While the mark is built.</para>
    /// <para>Expected outcome: A mesh with one surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The mesh.</returns>
    private static ArrayMesh Ring()
    {
        HexRingMesh ring = HexRingGeometry.Build(OuterRadius, BandWidth, RingDepth, ChamferWidth);
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = ring.Vertices.Select(ToVector).ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = ring.Normals.Select(ToVector).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = ring.Indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>Turns a plain point into an engine vector.</summary>
    /// <remarks>
    /// <para>Purpose: The geometry has no engine types.</para>
    /// <para>When to use: By <see cref="Ring"/>.</para>
    /// <para>Expected outcome: The same point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point.</param>
    /// <returns>The vector.</returns>
    private static Vector3 ToVector((double X, double Y, double Z) point) => new((float)point.X, (float)point.Y, (float)point.Z);

    /// <summary>Makes a directional light that shines from a point toward the middle.</summary>
    /// <remarks>
    /// <para>Purpose: A strong key from the left and a weak fill from the right.</para>
    /// <para>When to use: While the viewport is built. <c>LookAt</c> is not used, because it needs a node in the tree.</para>
    /// <para>Expected outcome: An aimed light.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">Where the light comes from.</param>
    /// <param name="energy">How strong it is.</param>
    /// <returns>The light.</returns>
    private static DirectionalLight3D Light(Vector3 from, float energy) =>
        new() { LightEnergy = energy, Transform = new Transform3D(Basis.Identity, from).LookingAt(Vector3.Zero, Vector3.Up) };

    /// <summary>Makes the dim ambient light in the color of the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The sides away from the key light stay visible against the ground.</para>
    /// <para>When to use: While the viewport is built.</para>
    /// <para>Expected outcome: An environment with no sky.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The environment.</returns>
    private static Environment Ambient() => new()
    {
        AmbientLightSource = Environment.AmbientSource.Color,
        AmbientLightColor = ChromeTheme.ToColor(RgbColor.FromHex(SplashModel.BackgroundHex)),
        AmbientLightEnergy = 0.6f,
        TonemapMode = Environment.ToneMapper.Filmic,
    };
}
