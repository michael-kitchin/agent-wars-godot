using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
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
internal sealed class InfraLayer : IGroundLayer, ILookSwitchLayer
{
    /// <summary>The height of a flat disk above the ground.</summary>
    private const double DiskLift = 0.5;

    /// <summary>The radius of a city disk as a part of the cell's span.</summary>
    private const double CityRadiusFraction = 0.125;

    /// <summary>The share of <see cref="CityRadiusFraction"/> that a battle's city disk gets.</summary>
    private const double BattleDiskShare = 0.5;

    /// <summary>The airplane picture.</summary>
    private static readonly Texture2D AirplaneTexture = KeptResources.Load<Texture2D>("res://Assets/Infra/airplane.svg");

    /// <summary>The anchor picture.</summary>
    private static readonly Texture2D AnchorTexture = KeptResources.Load<Texture2D>("res://Assets/Infra/anchor.svg");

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

    /// <summary>The close marks that a caller gave, which replace those of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a battle draw its marks with no <see cref="MapBoard"/>.</para>
    /// <para>When to use: By <see cref="BuildClose"/> and <see cref="ShowClose"/>.</para>
    /// <para>Expected outcome: Null on the world map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableArray<InfraMark>? _closeMarks;

    /// <summary>The picture quad that every glyph shares, one unit across.</summary>
    private static readonly QuadMesh Quad = new() { Size = Vector2.One };

    /// <summary>The disk that every city disk and rubble mark shares, with a radius of one.</summary>
    private static readonly CylinderMesh DiskMesh = new() { TopRadius = 1f, BottomRadius = 1f, Height = 0.05f, RadialSegments = 24, Rings = 1 };

    /// <summary>The hexes that show a build panel, whose glyphs stand on the far side of the hex.</summary>
    private IReadOnlySet<HexCell> _panels = new HashSet<HexCell>();

    /// <summary>The camera's turn that the moved glyphs were placed for.</summary>
    private double _yaw;

    /// <summary>Whether the close view is on.</summary>
    private bool _closeOn;

    /// <summary>The cells that carry a piece of rubble, whose rubble disk is left out while the urban blocks effect is on.</summary>
    private IReadOnlySet<HexCell> _pieces = new HashSet<HexCell>();

    /// <summary>Whether the pieces were left out of the close marks when they were built.</summary>
    private bool _piecesLeftOut;

    /// <summary>The water cells, whose rubble disk is left out. A battle gives them, and a board's are worked out when its close marks are first built, since neither the board's map nor the water changes.</summary>
    private IReadOnlySet<HexCell>? _wet;

    /// <summary>Joins the layer to a terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Marks become children of the terrain's columns, so they scroll across 180 degrees with it.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: An empty layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    public InfraLayer(TerrainView terrain) => _terrain = terrain;

    /// <summary>The nodes of the normal view's glyphs, by hex.</summary>
    private readonly Dictionary<HexCell, List<MeshInstance3D>> _byCell = [];

    /// <summary>Takes the marks of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces only the nodes that changed since the last view. A turn that damages a few airports or seaports used to make every node again, which took 80 to 200 ms on the global map. The close view's nodes are dropped and built again when the marks changed, and only while that view is on.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: The nodes of both views are built, and the right set shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <summary>Shows close marks that the caller worked out and keeps them shown.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has no <see cref="MapBoard"/> and always shows its cells close up, so its scene gives the rows of <c>BattleGround.Infrastructure</c> directly.</para>
    /// <para>When to use: When a battle opens and when a view changes a cell.</para>
    /// <para>Expected outcome: The marks replace the earlier ones when they differ, and show at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="marks">The marks to draw.</param>
    public void ShowClose(ImmutableArray<InfraMark> marks)
    {
        if (_closeMarks is { } held && held.SequenceEqual(marks))
        {
            return;
        }

        foreach (MeshInstance3D node in _close)
        {
            node.QueueFree();
        }

        _close.Clear();
        _closeBuilt = false;
        _closeMarks = marks;
        _closeOn = true;
        Apply();
    }

    /// <summary>Tells the layer which cells carry a piece of rubble.</summary>
    /// <remarks>
    /// <para>Purpose: A cell with a 3D piece of rubble shows no rubble disk, so the two do not stack, and a cell without one keeps its disk.</para>
    /// <para>When to use: After the blocks of a view were sent to the hint layer.</para>
    /// <para>Expected outcome: The close marks are built again when the set changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pieces">The cells that carry a piece.</param>
    public void SetPieces(IReadOnlySet<HexCell> pieces)
    {
        if (_pieces.SetEquals(pieces))
        {
            return;
        }

        _pieces = pieces;
        DropClose();
    }

    /// <summary>Tells the layer which cells are water, for a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble never lies on water, and a battle has no board to work the cells out from.</para>
    /// <para>When to use: With each view of a battle, beside <see cref="SetPieces"/>.</para>
    /// <para>Expected outcome: The close marks are built again when the set changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wet">The water cells.</param>
    public void SetWet(IReadOnlySet<HexCell> wet)
    {
        if (_wet?.SetEquals(wet) == true)
        {
            return;
        }

        _wet = wet;
        DropClose();
    }

    /// <summary>Builds the close marks again when the urban blocks effect was switched.</summary>
    /// <remarks>
    /// <para>Purpose: The rubble disk and the pieces of rubble stand for the same cell, so a switch of the effect decides which one shows.</para>
    /// <para>When to use: By the scene, after a MAP EFFECTS row changed.</para>
    /// <para>Expected outcome: The close marks match the effect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ApplySwitches()
    {
        if (_closeBuilt && _piecesLeftOut != PiecesShow())
        {
            DropClose();
        }
    }

    /// <summary>Tells whether the pieces of rubble show now, so that their disks are left out.</summary>
    private static bool PiecesShow() => LookSwitches.IsOn(LookEffect.Blocks) && !LookSwitches.LaunchedOff(LookEffect.Blocks);

    /// <summary>Frees the close marks so that they are built again the next time that they show.</summary>
    private void DropClose()
    {
        foreach (MeshInstance3D node in _close)
        {
            node.QueueFree();
        }

        _close.Clear();
        _closeBuilt = false;
        Apply();
    }

    public void Show(MapBoard board)
    {
        ImmutableArray<StrategicInfra> glyphs = InfraMarks.Strategic(board);
        bool marksSame = _board is not null && board.Marks.SequenceEqual(_board.Marks);
        if (_board is not null && glyphs.SequenceEqual(_glyphs) && marksSame)
        {
            _board = board;
            return;
        }

        DrawnGround ground = _terrain.Ground!;
        SurfaceFrame frame = ground.Surface.Frame;
        Dictionary<HexCell, StrategicInfra> before = _glyphs.ToDictionary(glyph => glyph.Cell);
        Dictionary<HexCell, StrategicInfra> now = glyphs.ToDictionary(glyph => glyph.Cell);
        foreach (HexCell cell in before.Keys.Where(cell => !now.TryGetValue(cell, out StrategicInfra same) || !same.Equals(before[cell])).ToList())
        {
            RemoveStrategic(cell);
        }

        foreach (StrategicInfra glyph in glyphs.Where(glyph => !_byCell.ContainsKey(glyph.Cell)))
        {
            AddStrategic(ground, frame, glyph);
        }

        if (!marksSame)
        {
            foreach (MeshInstance3D node in _close)
            {
                node.QueueFree();
            }

            _close.Clear();
            _closeBuilt = false;
        }

        _glyphs = glyphs;
        _board = board;
        Apply();
    }

    /// <summary>Moves the glyphs of hexes with a build panel to the far side, so the panel does not cover them.</summary>
    /// <param name="panels">The hexes that show a panel.</param>
    /// <param name="yawDegrees">The camera's turn, which says where the far side is.</param>
    public void SetPanels(IReadOnlySet<HexCell> panels, double yawDegrees)
    {
        bool turned = yawDegrees != _yaw;
        if (!turned && _panels.SetEquals(panels))
        {
            return;
        }

        HexCell[] changed = [.. _byCell.Keys.Where(cell => panels.Contains(cell) != _panels.Contains(cell))];
        HexCell[] turnedOnly = turned ? [.. _byCell.Keys.Where(cell => panels.Contains(cell) && _panels.Contains(cell))] : [];
        _panels = panels;
        _yaw = yawDegrees;
        if (changed.Length == 0 && turnedOnly.Length == 0)
        {
            return;
        }

        DrawnGround ground = _terrain.Ground!;
        SurfaceFrame frame = ground.Surface.Frame;
        Dictionary<HexCell, StrategicInfra> glyphs = _glyphs.ToDictionary(glyph => glyph.Cell);
        foreach (HexCell cell in changed)
        {
            RemoveStrategic(cell);
            AddStrategic(ground, frame, glyphs[cell]);
        }

        // A turn moves the glyphs every frame while Q or E is held, so the nodes are moved and not made again.
        foreach (HexCell cell in turnedOnly)
        {
            MoveStrategic(ground, frame, glyphs[cell]);
        }
    }

    /// <summary>Moves the existing glyph nodes of one hex to the layout of the current turn.</summary>
    /// <remarks>
    /// <para>Purpose: Turning the camera moves a panel hex's glyphs to the new far side without freeing and making nodes.</para>
    /// <para>When to use: By <see cref="SetPanels"/> for a hex that kept its panel while the camera turned.</para>
    /// <para>Expected outcome: The nodes stand where <see cref="AddStrategic"/> would put them. A hex whose layout has another number of glyphs is made again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="glyph">The hex's glyph.</param>
    private void MoveStrategic(DrawnGround ground, SurfaceFrame frame, StrategicInfra glyph)
    {
        (WorldPoint center, double span) = HexSpan.Of(frame, glyph.Cell);
        ImmutableArray<GlyphPlace> places = [.. InfraGlyphs.Layout(span, glyph.Airport, glyph.Seaport, false, _yaw, true)];
        List<MeshInstance3D> nodes = _byCell[glyph.Cell];
        if (nodes.Count != places.Length)
        {
            RemoveStrategic(glyph.Cell);
            AddStrategic(ground, frame, glyph);
            return;
        }

        for (int index = 0; index < places.Length; index++)
        {
            nodes[index].Position = GlyphPosition(ground, center, places[index]);
        }
    }

    /// <summary>Frees the strategic glyphs of one hex.</summary>
    private void RemoveStrategic(HexCell cell)
    {
        foreach (MeshInstance3D node in _byCell[cell])
        {
            node.QueueFree();
            _strategic.Remove(node);
        }

        _byCell.Remove(cell);
    }

    /// <summary>Makes the nodes of one hex's glyphs in the normal view.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by <see cref="Show"/> and <see cref="Refresh"/>.</para>
    /// <para>When to use: For each hex that has an airport or a seaport glyph.</para>
    /// <para>Expected outcome: The nodes are children of their column and are kept by hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="glyph">The hex's glyph.</param>
    private void AddStrategic(DrawnGround ground, SurfaceFrame frame, StrategicInfra glyph)
    {
        (WorldPoint center, double span) = HexSpan.Of(frame, glyph.Cell);
        List<MeshInstance3D> nodes = [];
        foreach (GlyphPlace place in InfraGlyphs.Layout(span, glyph.Airport, glyph.Seaport, false, _yaw, _panels.Contains(glyph.Cell)))
        {
            MeshInstance3D node = Glyph(ground, frame, center, place);
            node.Visible = !_closeOn;
            nodes.Add(node);
            _strategic.Add(node);
        }

        _byCell[glyph.Cell] = nodes;
    }

    /// <summary>Switches between the normal and the close view.</summary>
    /// <remarks>
    /// <para>Purpose: The camera decides which set shows.</para>
    /// <para>When to use: Each frame with the close-view gate's answer. Nothing happens while the answer stays the same, because a large map has hundreds of marks.</para>
    /// <para>Expected outcome: One set is visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="close">Whether the close view is on.</param>
    public void SetClose(bool close)
    {
        if (close == _closeOn)
        {
            return;
        }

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
        _byCell.Clear();
        _close.Clear();
        _closeBuilt = false;
        SurfaceFrame frame = ground.Surface.Frame;
        foreach (StrategicInfra glyph in _glyphs)
        {
            AddStrategic(ground, frame, glyph);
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
        _piecesLeftOut = PiecesShow();
        ImmutableArray<InfraMark> all = _closeMarks ?? InfraMarks.Close(_board!);
        if (_wet is null && _board is not null)
        {
            _wet = InfraMarks.WetCells(_board.Map, ground.Surface);
        }

        foreach (InfraMark mark in InfraMarks.Drawn(all, _pieces, _piecesLeftOut, _wet ?? new HashSet<HexCell>()))
        {
            (WorldPoint center, double span) = HexSpan.Of(frame, mark.Cell);
            if (mark.Kind is InfraKind.Airport or InfraKind.Seaport)
            {
                foreach (GlyphPlace place in InfraGlyphs.Layout(span, mark.Kind == InfraKind.Airport, mark.Kind == InfraKind.Seaport, close: true))
                {
                    _close.Add(Glyph(ground, frame, center, place));
                }
            }
            else
            {
                // A battle's cell is as wide as a strategic hex, so its disk is half the world map's share of a cell and leaves room for the city's blocks.
                double share = _closeMarks is null ? CityRadiusFraction : CityRadiusFraction * BattleDiskShare;
                // Rubble's disk is the same size as a city's, at the owner's request, where the reference draws it 1.2 times as large.
                double radius = span * share;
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
        if (_closeOn && !_closeBuilt && (_board is not null || _closeMarks is not null))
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
        var node = new MeshInstance3D
        {
            Mesh = Quad,
            Scale = new Vector3((float)(width * 1.1), (float)(height * 1.1), 1f),
            MaterialOverride = GlyphMaterial(airplane),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = GlyphPosition(ground, center, place),
        };
        _terrain.ColumnAt(TerrainColumns.IndexOf(frame, center.X)).AddChild(node);
        return node;
    }

    /// <summary>Gives where a glyph's billboard stands.</summary>
    /// <remarks>
    /// <para>Purpose: One place rule for a new glyph and a moved one.</para>
    /// <para>When to use: By <see cref="Glyph"/> and <see cref="MoveStrategic"/>.</para>
    /// <para>Expected outcome: A point in the column's own space, above the ground by most of the glyph's size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground.</param>
    /// <param name="center">The center of the hex or cell.</param>
    /// <param name="place">Where and how big.</param>
    /// <returns>The position.</returns>
    private static Vector3 GlyphPosition(DrawnGround ground, WorldPoint center, GlyphPlace place)
    {
        double x = center.X + place.Right;
        double z = center.Z - place.Up;
        return new Vector3((float)x, (float)(ground.HeightAt(x, z) + (place.Size * 0.9)), (float)z);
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
        double height = kind == InfraKind.Rubble
            ? InfraMarks.RubbleDiskHeight(ground.HeightAt, center, radius) + (extraLift * InfraMarks.RubbleDiskLift)
            : ground.HeightAt(center.X, center.Z) + DiskLift + extraLift;
        var node = new MeshInstance3D
        {
            Mesh = DiskMesh,
            Scale = new Vector3((float)radius, 1f, (float)radius),
            MaterialOverride = DiskMaterial(kind, rim),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3((float)center.X, (float)height, (float)center.Z),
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
                RenderPriority = MapDrawOrder.InfraMarks,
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
                : kind == InfraKind.City ? new Color(0.961f, 0.8f, 0f) : new Color(MapColors.Rubble.R / 255f, MapColors.Rubble.G / 255f, MapColors.Rubble.B / 255f);
            material = new StandardMaterial3D
            {
                AlbedoColor = color,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                // The fill is drawn with the transparent parts too, after the clouds, so that a whole disk stays crisp.
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                RenderPriority = rim ? MapDrawOrder.InfraMarks : MapDrawOrder.InfraDisks,
            };
            _disks[(kind, rim)] = material;
        }

        return material;
    }
}
