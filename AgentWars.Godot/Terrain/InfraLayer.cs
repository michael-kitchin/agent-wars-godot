using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the airport, seaport and city marks as the reference does.</summary>
/// <remarks>
/// <para>Purpose: The normal view shows one airplane or anchor, or both, above the center of each explored hex that has an airport or a seaport, with no counts and no city mark. The close view shows them on their own cells, a yellow disk on the other city cells, and rubble where infrastructure was lost. Glyphs face the camera and stand above the ground, so hills never cut them. The shapes are the reference's, drawn in its colors.</para>
/// <para>When to use: The match map adds one layer, calls <see cref="Show"/> with each board, and <see cref="SetClose"/> as the camera moves.</para>
/// <para>Expected outcome: Only one of the two sets of nodes is visible. Both are built when a board is shown or the relief changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class InfraLayer : IGroundLayer
{
    /// <summary>The height of a flat disk above the ground.</summary>
    private const double DiskLift = 0.5;

    /// <summary>The radius of a city disk as a part of the cell's span.</summary>
    private const double CityRadiusFraction = 0.25;

    /// <summary>The airplane picture.</summary>
    private static readonly Texture2D AirplaneTexture = GD.Load<Texture2D>("res://Assets/Infra/airplane.svg");

    /// <summary>The anchor picture.</summary>
    private static readonly Texture2D AnchorTexture = GD.Load<Texture2D>("res://Assets/Infra/anchor.svg");

    /// <summary>The material of a flat disk by kind and rim.</summary>
    private readonly Dictionary<(InfraKind Kind, bool Rim), StandardMaterial3D> _disks = [];

    /// <summary>The terrain that carries the marks.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The nodes of the normal view.</summary>
    private readonly List<MeshInstance3D> _strategic = [];

    /// <summary>The nodes of the close view.</summary>
    private readonly List<MeshInstance3D> _close = [];

    /// <summary>The hexes with glyphs in the normal view.</summary>
    private ImmutableArray<StrategicInfra> _glyphs = [];

    /// <summary>The board that the marks were found on, or null before the first view.</summary>
    private MapBoard? _board;

    /// <summary>Whether the nodes of the close view are built for the marks and the ground.</summary>
    private bool _closeBuilt;

    /// <summary>The picture quad that every glyph shares, one unit across.</summary>
    private static readonly QuadMesh Quad = new() { Size = Vector2.One };

    /// <summary>The disk that every city disk and rubble mark shares, with a radius of one.</summary>
    private static readonly CylinderMesh DiskMesh = new() { TopRadius = 1f, BottomRadius = 1f, Height = 0.05f, RadialSegments = 24, Rings = 1 };

    /// <summary>Whether the close view is on.</summary>
    private bool _closeOn;

    /// <summary>Joins the layer to a terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Marks become children of the terrain's columns, so they scroll across 180 degrees with it.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: An empty layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    public InfraLayer(TerrainView terrain) => _terrain = terrain;

    /// <summary>Takes the marks of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the nodes of the last view.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: The nodes of both views are built, and the right set shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public void Show(MapBoard board)
    {
        ImmutableArray<StrategicInfra> glyphs = InfraMarks.Strategic(board);
        if (_strategic.Count > 0 && glyphs.SequenceEqual(_glyphs) && board.Marks.SequenceEqual(_board!.Marks))
        {
            _board = board;
            return;
        }

        _glyphs = glyphs;
        _board = board;
        Refresh(_terrain.Ground!);
    }

    /// <summary>Switches between the normal and the close view.</summary>
    /// <remarks>
    /// <para>Purpose: The camera decides which set shows.</para>
    /// <para>When to use: When the close-view gate changes.</para>
    /// <para>Expected outcome: One set is visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="close">Whether the close view is on.</param>
    public void SetClose(bool close)
    {
        _closeOn = close;
        Apply();
    }

    /// <summary>Builds the nodes again on the current ground.</summary>
    /// <remarks>
    /// <para>Purpose: Heights follow the relief, so a change of relief needs new positions.</para>
    /// <para>When to use: Called by the scene on every relief change, and by <see cref="Show"/>.</para>
    /// <para>Expected outcome: Fresh nodes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground.</param>
    public void Refresh(DrawnGround ground)
    {
        foreach (MeshInstance3D node in _strategic.Concat(_close))
        {
            node.QueueFree();
        }

        _strategic.Clear();
        _close.Clear();
        _closeBuilt = false;
        SurfaceFrame frame = ground.Surface.Frame;
        foreach (StrategicInfra glyph in _glyphs)
        {
            (WorldPoint center, double span) = Measure(frame, glyph.Cell);
            foreach (GlyphPlace place in InfraGlyphs.Layout(span, glyph.Airport, glyph.Seaport, close: false))
            {
                _strategic.Add(Glyph(ground, frame, center, place));
            }
        }

        Apply();
    }

    /// <summary>Builds the nodes of the close view.</summary>
    /// <remarks>
    /// <para>Purpose: There can be thousands of cells, and the close view is on for a small part of the time, so they are built the first time that it is on for a board.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The close nodes exist for the marks and the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void BuildClose()
    {
        DrawnGround ground = _terrain.Ground!;
        SurfaceFrame frame = ground.Surface.Frame;
        foreach (InfraMark mark in InfraMarks.Close(_board!))
        {
            (WorldPoint center, double span) = Measure(frame, mark.Cell);
            if (mark.Kind is InfraKind.Airport or InfraKind.Seaport)
            {
                foreach (GlyphPlace place in InfraGlyphs.Layout(span, mark.Kind == InfraKind.Airport, mark.Kind == InfraKind.Seaport, close: true))
                {
                    _close.Add(Glyph(ground, frame, center, place));
                }
            }
            else
            {
                double radius = span * (mark.Kind == InfraKind.City ? CityRadiusFraction : CityRadiusFraction * 1.2);
                _close.Add(Disk(ground, frame, center, radius * 1.3, mark.Kind, rim: true, 0.0));
                _close.Add(Disk(ground, frame, center, radius, mark.Kind, rim: false, 0.05));
            }
        }

        _closeBuilt = true;
    }

    /// <summary>Shows the set that matches the view.</summary>
    /// <remarks>
    /// <para>Purpose: Both sets exist, and the camera picks one.</para>
    /// <para>When to use: After a build and after a switch.</para>
    /// <para>Expected outcome: Visibility matches the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Apply()
    {
        if (_closeOn && !_closeBuilt)
        {
            BuildClose();
        }

        foreach (MeshInstance3D node in _strategic)
        {
            node.Visible = !_closeOn;
        }

        foreach (MeshInstance3D node in _close)
        {
            node.Visible = _closeOn;
        }
    }

    /// <summary>Gives the center of a hex or cell and its width across the flats.</summary>
    /// <remarks>
    /// <para>Purpose: The glyph sizes are parts of the span.</para>
    /// <para>When to use: When building a mark.</para>
    /// <para>Expected outcome: The center in world units and the span.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="cell">The hex or cell.</param>
    private static (WorldPoint Center, double Span) Measure(SurfaceFrame frame, HexCell cell)
    {
        WorldPoint center = frame.WorldAt(HexGrid.Center(cell));
        double total = 0.0;
        ImmutableArray<LatLng> ring = HexGrid.Boundary(cell);
        foreach (LatLng corner in ring)
        {
            WorldPoint at = frame.WorldAt(corner);
            double dx = at.X - center.X;
            if (frame.Wraps)
            {
                dx -= Math.Round(dx / frame.WorldWidth) * frame.WorldWidth;
            }

            double dz = at.Z - center.Z;
            total += Math.Sqrt((dx * dx) + (dz * dz));
        }

        return (center, total / ring.Length * Math.Sqrt(3.0));
    }

    /// <summary>Makes a billboard for one glyph.</summary>
    /// <remarks>
    /// <para>Purpose: The picture always faces the camera. It stands on a stalk of its own height above the ground, so a hill in front does not cut it. The airplane is drawn narrower than tall, as in the reference.</para>
    /// <para>When to use: By <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: A node in the right terrain column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground.</param>
    /// <param name="frame">The surface frame.</param>
    /// <param name="center">The center of the hex or cell.</param>
    /// <param name="place">Where and how big.</param>
    private MeshInstance3D Glyph(DrawnGround ground, SurfaceFrame frame, WorldPoint center, GlyphPlace place)
    {
        bool airplane = place.Kind == InfraKind.Airport;
        double width = place.Size * (airplane ? InfraGlyphs.AirplaneWidth : 1.0);
        double height = place.Size * (airplane ? InfraGlyphs.AirplaneHeight : 1.0);
        double x = center.X + place.Right;
        double z = center.Z - place.Up;
        var node = new MeshInstance3D
        {
            Mesh = Quad,
            Scale = new Vector3((float)(width * 1.1), (float)(height * 1.1), 1f),
            MaterialOverride = GlyphMaterial(airplane),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3((float)x, (float)(ground.HeightAt(x, z) + (place.Size * 0.9)), (float)z),
        };
        _terrain.ColumnAt(TerrainColumns.IndexOf(frame, center.X)).AddChild(node);
        return node;
    }

    /// <summary>Makes a flat disk for a city cell or rubble.</summary>
    /// <remarks>
    /// <para>Purpose: A yellow disk with a translucent black rim for a city cell, and a brown disk for rubble.</para>
    /// <para>When to use: By <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: A node in the right terrain column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground.</param>
    /// <param name="frame">The surface frame.</param>
    /// <param name="center">The center of the cell.</param>
    /// <param name="radius">The disk's radius.</param>
    /// <param name="kind">City or rubble.</param>
    /// <param name="rim">Whether this is the dark rim under the disk.</param>
    /// <param name="extraLift">A little extra height, so the disk lies over its rim.</param>
    private MeshInstance3D Disk(DrawnGround ground, SurfaceFrame frame, WorldPoint center, double radius, InfraKind kind, bool rim, double extraLift)
    {
        var node = new MeshInstance3D
        {
            Mesh = DiskMesh,
            Scale = new Vector3((float)radius, 1f, (float)radius),
            MaterialOverride = DiskMaterial(kind, rim),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3((float)center.X, (float)(ground.HeightAt(center.X, center.Z) + DiskLift + extraLift), (float)center.Z),
        };
        _terrain.ColumnAt(TerrainColumns.IndexOf(frame, center.X)).AddChild(node);
        return node;
    }

    /// <summary>Gives the material of a glyph.</summary>
    /// <remarks>
    /// <para>Purpose: One unshaded billboard material for each picture, shared by every glyph.</para>
    /// <para>When to use: By <see cref="Glyph"/>.</para>
    /// <para>Expected outcome: A material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="airplane">Whether the picture is the airplane.</param>
    private StandardMaterial3D GlyphMaterial(bool airplane)
    {
        if (!_disks.TryGetValue((airplane ? InfraKind.Airport : InfraKind.Seaport, true), out StandardMaterial3D? material))
        {
            material = new StandardMaterial3D
            {
                AlbedoTexture = airplane ? AirplaneTexture : AnchorTexture,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
                BillboardKeepScale = true,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            };
            _disks[(airplane ? InfraKind.Airport : InfraKind.Seaport, true)] = material;
        }

        return material;
    }

    /// <summary>Gives the material of a flat disk.</summary>
    /// <remarks>
    /// <para>Purpose: Yellow with a translucent black rim for a city, brown for rubble.</para>
    /// <para>When to use: By <see cref="Disk"/>.</para>
    /// <para>Expected outcome: A material, shared by every disk of its kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">City or rubble.</param>
    /// <param name="rim">Whether this is the rim.</param>
    private StandardMaterial3D DiskMaterial(InfraKind kind, bool rim)
    {
        if (!_disks.TryGetValue((kind, rim), out StandardMaterial3D? material))
        {
            Color color = rim
                ? new Color(0f, 0f, 0f, 0.75f)
                : kind == InfraKind.City ? new Color(0.961f, 0.8f, 0f) : new Color(0.42f, 0.27f, 0.2f);
            material = new StandardMaterial3D
            {
                AlbedoColor = color,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = rim ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
            };
            _disks[(kind, rim)] = material;
        }

        return material;
    }
}
