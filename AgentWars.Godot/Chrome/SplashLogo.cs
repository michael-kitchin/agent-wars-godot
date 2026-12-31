using System.Collections.Immutable;
using AgentWars.Core.Logging;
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

    /// <summary>The letters.</summary>
    private const string Letters = "AW";

    /// <summary>The size that the letters' outlines are read at.</summary>
    private const int LetterFontSize = 64;

    /// <summary>The world units of one pixel of the letters.</summary>
    private const float LetterPixelSize = 0.0105f;

    /// <summary>The letters' thickness.</summary>
    private const double LetterDepth = 0.14;

    /// <summary>How far a straight segment may lie from a curve of a letter, in world units, which is a fraction of a pixel at the splash's size.</summary>
    private const double FlatteningTolerance = 0.002;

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
        Environment ambient = Ambient();
        AddChild(new WorldEnvironment { Environment = ambient });
        GC.KeepAlive(ambient);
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
        ArrayMesh ring = ToMesh(HexRingGeometry.Build(OuterRadius, BandWidth, RingDepth, ChamferWidth));
        mark.AddChild(new MeshInstance3D { Name = "Ring", Mesh = ring, MaterialOverride = material });
        GC.KeepAlive(ring);
        Mesh letters = LetterMesh();

        // The line box is centered and the capitals sit low in it, so the letters move by the middle of their own shape.
        mark.AddChild(new MeshInstance3D { Name = "Letters", Mesh = letters, MaterialOverride = material, Position = new Vector3(0f, -letters.GetAabb().GetCenter().Y, 0f) });
        GC.KeepAlive(letters);
        GC.KeepAlive(material);
        return mark;
    }

    /// <summary>Makes the mesh of the letters, with the ring's bevel on their front edges.</summary>
    /// <remarks>
    /// <para>Purpose: The engine's text mesh has no bevel, so the letters are built from the font's outlines. A font that gives no outline, or one
    /// that cannot be beveled, leaves flat-cut letters, which is better than a broken mesh.</para>
    /// <para>When to use: While the mark is built.</para>
    /// <para>Expected outcome: A beveled mesh, or one Info line and the text mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The mesh.</returns>
    private static Mesh LetterMesh()
    {
        ImmutableArray<GlyphContour> contours = LogoGlyphs.Read(KeptResources.Load<FontFile>(FontPath), Letters, LetterFontSize, LetterPixelSize);
        if (contours.IsEmpty)
        {
            GameLog.Info("The splash letters could not be beveled, so they are drawn flat: {0}", "the font gives no outline");
            return FlatLetters();
        }

        try
        {
            ImmutableArray<ImmutableArray<(double X, double Y)>> rings = [.. contours.Select(contour => GlyphFlattening.Flatten(contour, FlatteningTolerance))];
            return ToMesh(ChamferedLetters.Build(rings, LetterDepth, ChamferWidth));
        }
        catch (InvalidOperationException exception)
        {
            GameLog.Info("The splash letters could not be beveled, so they are drawn flat: {0}", exception.Message);
            return FlatLetters();
        }
    }

    /// <summary>Makes the letters as the engine's flat-cut text mesh.</summary>
    /// <remarks>
    /// <para>Purpose: The fallback when the beveled letters cannot be made.</para>
    /// <para>When to use: By <see cref="LetterMesh"/>.</para>
    /// <para>Expected outcome: A text mesh of the same font, size and depth.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The mesh.</returns>
    private static TextMesh FlatLetters() => new()
    {
        Text = Letters,
        Font = KeptResources.Load<FontFile>(FontPath),
        FontSize = LetterFontSize,
        PixelSize = LetterPixelSize,
        Depth = (float)LetterDepth,
        CurveStep = 0.5f,
        HorizontalAlignment = HorizontalAlignment.Center,
    };

    /// <summary>Makes the engine mesh of a part of the logo.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the plain numbers of the ring or the letters into an engine mesh.</para>
    /// <para>When to use: While the mark is built.</para>
    /// <para>Expected outcome: A mesh with one surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The part.</param>
    /// <returns>The mesh.</returns>
    private static ArrayMesh ToMesh(LogoMesh part)
    {
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = part.Vertices.Select(ToVector).ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = part.Normals.Select(ToVector).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = part.Indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>Turns a plain point into an engine vector.</summary>
    /// <remarks>
    /// <para>Purpose: The geometry has no engine types.</para>
    /// <para>When to use: By <see cref="ToMesh"/>.</para>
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
