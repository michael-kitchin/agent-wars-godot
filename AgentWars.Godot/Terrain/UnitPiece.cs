using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>One reusable hovering piece: its layers, top face, tabs, stalk, foot, ground shadow and selection rings.</summary>
/// <remarks>
/// <para>Purpose: A solid, lit game piece that hovers level over its hex and turns about its own upright axis with the camera. Created once and set again for every view.</para>
/// <para>When to use: By <see cref="UnitLayer"/>.</para>
/// <para>Expected outcome: A node tree that holds no state beyond its place. Its root is at the middle of the underside.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UnitPiece
{
    /// <summary>The stacked layers.</summary>
    private readonly MeshInstance3D _body = Solid();

    /// <summary>The ring round the top face.</summary>
    private readonly MeshInstance3D _ring;

    /// <summary>The unit symbol on the top face.</summary>
    private readonly MeshInstance3D _symbol;

    /// <summary>The count tab and the marker tab.</summary>
    private readonly PieceTabs _tabs;

    /// <summary>The cracks of damaged disks.</summary>
    private readonly PieceCracks _cracks;

    /// <summary>The rod from the ground to the underside.</summary>
    private readonly MeshInstance3D? _stalk;

    /// <summary>The ball at the stalk's foot.</summary>
    private readonly MeshInstance3D? _foot;

    /// <summary>The outline at the rim of the top face, shown while the pointer is over the player's own piece.</summary>
    private readonly MeshInstance3D _outline;

    /// <summary>The soft shadow on the ground under the piece, a decal that only the ground and water receive.</summary>
    private readonly Decal? _shadow;

    /// <summary>The kit of the last look, which a selection change paints the rings with.</summary>
    private UnitPieceKit? _kit;

    /// <summary>The gold bands, made as they are first needed.</summary>
    private readonly List<MeshInstance3D> _bands = [];

    /// <summary>The lit layers, one bit for each layer from the bottom, so that an unchanged selection writes nothing.</summary>
    private int _lit;

    /// <summary>Whether the rings are gold.</summary>
    private bool _selected;

    /// <summary>The look that the parts show, so a frame that changes nothing writes nothing.</summary>
    private PieceLook? _look;

    /// <summary>The height of the root over the ground under it, which the stalk and the ground ring span.</summary>
    private float _height = (float)PieceGeometry.Lift;

    /// <summary>The ring's pulse scale, so a frame that changes nothing writes nothing.</summary>
    private float _ringPulse = 1f;

    /// <summary>The parts that grow at the far views: the layers, the top face, the tabs and the bands. The stalk and its foot keep their size.</summary>
    private Node3D Head { get; } = new();

    /// <summary>How much the piece is grown (<see cref="PieceGeometry.ScaleAt"/>), so a frame that changes nothing writes nothing.</summary>
    private float _scale = 1f;

    /// <summary>Builds the node tree.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the parts once.</para>
    /// <para>When to use: When a pool is short.</para>
    /// <para>Expected outcome: A hidden tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kit">The shared meshes.</param>
    /// <param name="grounded">Whether the stalk, its foot and the ground shadow are made. A lost piece and a sample piece have none.</param>
    public UnitPiece(UnitPieceKit kit, bool grounded = true)
    {
        _ring = Solid();
        _ring.Mesh = kit.TopRing;
        _symbol = Solid();
        _symbol.Mesh = kit.Symbol;
        _outline = Solid();
        _outline.Mesh = kit.HoverRing;
        _outline.MaterialOverride = kit.HoverMaterial;
        _outline.Visible = false;
        Root.AddChild(Head);
        Head.AddChild(_body);
        Head.AddChild(_ring);
        Head.AddChild(_symbol);
        Head.AddChild(_outline);
        _tabs = new PieceTabs(Head, kit);
        _cracks = new PieceCracks(Head);
        if (grounded)
        {
            _shadow = GroundShadow(kit);
            Root.AddChild(_shadow);
            _stalk = Solid();
            _stalk.Mesh = kit.Stalk;
            _foot = Solid();
            _foot.Mesh = kit.Foot;
            Root.AddChild(_stalk);
            Root.AddChild(_foot);
        }

        Ring = Solid();
        Ring.Mesh = kit.SelectionRing;
        Ring.MaterialOverride = kit.SelectionMaterial;
        Ring.Scale = new Vector3(1f, 0.25f, 1f);
        Ring.Visible = false;
        Root.AddChild(Ring);
        Root.Visible = false;
    }

    /// <summary>How far up and down from the ground at the center the shadow's box reaches, in all.</summary>
    private const float ShadowDepth = 10f;

    /// <summary>The node that goes under a terrain column.</summary>
    public Node3D Root { get; } = new();

    /// <summary>The gold ring on the ground under a selected piece.</summary>
    public MeshInstance3D Ring { get; }

    /// <summary>How far the piece is lifted above its resting place, by a selection or a flight.</summary>
    public float Lift { get; set; }

    /// <summary>Whether the lift is heading up, which <see cref="StackLifts"/> keeps.</summary>
    public bool LiftSelected { get; set; }

    /// <summary>Whether the <see cref="Lift"/> is the height of a flight's arc, so a reused node drops at once.</summary>
    public bool Flying { get; set; }

    /// <summary>The hex that the piece stands in.</summary>
    public HexCell Cell { get; set; }

    /// <summary>Whether the piece is a last-seen marker, which takes no press and no ring.</summary>
    public bool IsGhost { get; private set; }

    /// <summary>The world X of the hex's center.</summary>
    public double X { get; set; }

    /// <summary>The world Z of the hex's center.</summary>
    public double Z { get; set; }

    /// <summary>The units that the piece stands for, or default for a ghost.</summary>
    public ImmutableArray<BoardUnit> Units { get; set; }

    /// <summary>The layers of the look that shows, one for each unit up to the most a stack shows.</summary>
    public int Layers => PieceGeometry.LayersOf(_look?.Count ?? 1);

    /// <summary>The solid that a press hits, in the world.</summary>
    public PieceShape Shape
    {
        get
        {
            Vector3 at = Root.GlobalPosition;
            return new PieceShape { X = at.X, Y = at.Y, Z = at.Z, Layers = Layers, YawDegrees = Mathf.RadToDeg(Root.Rotation.Y), CountTab = _tabs.HasCount, MarkerTabs = _tabs.Markers, Scale = _scale };
        }
    }

    /// <summary>Sets what the node shows.</summary>
    /// <remarks>
    /// <para>Purpose: Copies a look into the shared parts without making any resource.</para>
    /// <para>When to use: When a view arrives, and for each frame of a playback.</para>
    /// <para>Expected outcome: The layers, face and tabs show the look. Nothing is written when they already do.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kit">The shared meshes and materials.</param>
    /// <param name="look">How the piece looks.</param>
    /// <param name="ghost">Whether this is a last-seen marker.</param>
    public void Set(UnitPieceKit kit, PieceLook look, bool ghost)
    {
        IsGhost = ghost;
        if (look == _look)
        {
            return;
        }

        _look = look;
        _kit = kit;
        int layers = PieceGeometry.LayersOf(look.Count);
        float top = (float)PieceGeometry.StackHeight(layers);
        _body.Mesh = kit.Layers(layers);
        _body.MaterialOverride = kit.Paint(look.Body, look.Alpha, PieceRim.Disc);
        _body.Visible = !_cracks.Set(kit, look, layers);

        // The bands follow their disks, so the next selection pass places them again.
        _bands.ForEach(band => band.Visible = false);
        _lit = 0;
        _ring.Position = new Vector3(0f, top + (float)PieceGeometry.RingGap, 0f);
        _symbol.Position = new Vector3(0f, top + (float)PieceGeometry.SymbolGap, 0f);
        _symbol.MaterialOverride = kit.SymbolOf(look.Symbol, look.Trim, look.Alpha, look.Mirror);
        _outline.Position = new Vector3(0f, top + (float)(2.0 * PieceGeometry.SymbolGap), 0f);
        _tabs.Set(kit, look);
        PaintRings();
        if (_shadow is not null)
        {
            _shadow.Modulate = new Color(1f, 1f, 1f, look.Alpha);
        }

        if (_stalk is not null && _foot is not null)
        {
            _stalk.MaterialOverride = _foot.MaterialOverride = kit.Paint(look.Body, look.Alpha, PieceRim.None);
        }
    }

    /// <summary>Draws the rings of the top face and the tabs gold, or back in the piece's trim.</summary>
    /// <param name="selected">Whether the piece holds a selected unit.</param>
    public void SetSelected(bool selected)
    {
        if (_selected != selected)
        {
            _selected = selected;
            PaintRings();
        }
    }

    /// <summary>Puts a gold band on each lit layer and takes it off every other.</summary>
    /// <param name="lit">One bit for each layer, bit 0 for the bottom one (<see cref="LitLayers"/>).</param>
    public void SetLit(int lit)
    {
        if (lit == _lit || _kit is null)
        {
            return;
        }

        _lit = lit;
        int used = 0;
        for (int layer = 0; layer < PieceGeometry.MaxLayers; layer++)
        {
            if ((lit & (1 << layer)) == 0)
            {
                continue;
            }

            if (used == _bands.Count)
            {
                MeshInstance3D made = Solid();
                made.Mesh = _kit.Band;
                made.MaterialOverride = _kit.SelectionRingPaint(1f);
                _bands.Add(made);
                Head.AddChild(made);
            }

            MeshInstance3D band = _bands[used++];
            band.Position = _cracks.SlipOf(layer) + new Vector3(0f, (float)(layer * PieceGeometry.LayerThickness), 0f);
            band.Visible = true;
        }

        for (; used < _bands.Count; used++)
        {
            _bands[used].Visible = false;
        }
    }

    /// <summary>Paints every ring of the piece in the trim, or in selection gold.</summary>
    /// <remarks>
    /// <para>Purpose: The top face's ring and the tabs' rings turn gold while the piece holds a selected unit.</para>
    /// <para>When to use: When the selection or the look changes.</para>
    /// <para>Expected outcome: One shared material on the rings. Nothing happens before the first look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void PaintRings()
    {
        if (_look is not { } look || _kit is null)
        {
            return;
        }

        if (_selected)
        {
            ShaderMaterial gold = _kit.SelectionRingPaint(look.Alpha);
            _ring.MaterialOverride = gold;
            _tabs.PaintRings(gold);
            return;
        }

        _ring.MaterialOverride = _kit.RingPaint(look.Trim, look.Alpha, PieceRim.Disc);
        _tabs.PaintRings(_kit.RingPaint(look.Trim, look.Alpha, PieceRim.Tab));
    }

    /// <summary>Turns the piece about its upright axis so that its symbol is upright for the camera.</summary>
    /// <param name="yawDegrees">The camera's turn.</param>
    public void Face(double yawDegrees)
    {
        float yaw = Mathf.DegToRad((float)PieceGeometry.Yaw(yawDegrees));
        if (yaw != Root.Rotation.Y)
        {
            Root.Rotation = new Vector3(0f, yaw, 0f);
        }
    }

    /// <summary>Puts the piece at its height over the ground, with its stalk, foot and ground ring.</summary>
    /// <remarks>
    /// <para>Purpose: The underside hovers the lift above the ground at the hex center, plus the node's own lift, and the stalk reaches down to that ground.</para>
    /// <para>When to use: When the piece is placed, when its lift changes and when the relief changes.</para>
    /// <para>Expected outcome: The piece is at its place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Place(DrawnGround ground)
    {
        double surface = ground.HeightAt(X, Z);
        float rootY = (float)PieceGeometry.UndersideHeight(surface) + Lift;
        Root.Position = new Vector3((float)X, rootY, (float)Z);
        _height = rootY - (float)surface;
        if (_stalk is not null && _foot is not null)
        {
            _stalk.Position = new Vector3(0f, -_height / 2f, 0f);
            _stalk.Scale = new Vector3(1f, _height, 1f);
            _foot.Position = new Vector3(0f, -_height, 0f);
        }

        Ring.Position = new Vector3(0f, 0.2f - _height, 0f);
        if (_shadow is not null)
        {
            _shadow.Position = new Vector3(0f, -_height, 0f);
        }
    }

    /// <summary>Scales the ground ring for the pulse.</summary>
    /// <param name="scale">The pulse's scale from 1.00 to 1.08.</param>
    public void SetRingPulse(float scale)
    {
        if (scale != _ringPulse)
        {
            _ringPulse = scale;
            Ring.Scale = new Vector3(scale * _scale, 0.25f, scale * _scale);
        }
    }

    /// <summary>Grows the piece about its underside, with its ground shadow and ground ring.</summary>
    /// <remarks>
    /// <para>Purpose: At the far views a piece grows so that it stays easy to tell apart (<see cref="PieceGeometry.ScaleAt"/>). The underside stays at its height, so the piece does not drift off its hex on the screen.</para>
    /// <para>When to use: Each frame, with the camera's distance.</para>
    /// <para>Expected outcome: The head, the shadow and the ring take the scale. Nothing is written when it has not changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scale">The scale, 1 or more.</param>
    public void Grow(float scale)
    {
        if (scale == _scale)
        {
            return;
        }

        _scale = scale;
        Head.Scale = new Vector3(scale, scale, scale);
        Ring.Scale = new Vector3(_ringPulse * scale, 0.25f, _ringPulse * scale);
        if (_shadow is not null)
        {
            float wide = (float)PieceGeometry.ShadowDiameter * scale;
            _shadow.Size = new Vector3(wide, ShadowDepth, wide);
        }
    }

    /// <summary>Shows or hides the hover outline.</summary>
    /// <param name="hover">Whether it shows.</param>
    public void SetHover(bool hover)
    {
        if (_outline.Visible != hover)
        {
            _outline.Visible = hover;
        }
    }

    /// <summary>Makes the decal of the soft shadow under a piece.</summary>
    private static Decal GroundShadow(UnitPieceKit kit)
    {
        float wide = (float)PieceGeometry.ShadowDiameter;
        return new Decal
        {
            // Tall enough to reach the ground on a steep slope under the whole disk.
            Size = new Vector3(wide, ShadowDepth, wide),
            TextureAlbedo = kit.Shadow,
            CullMask = MapLayers.Ground,
            NormalFade = 0f,
            UpperFade = 1e-3f,
            LowerFade = 1e-3f,
        };
    }

    /// <summary>A part that casts no shadow: the sun's shadow and the ground shadow would fall in two places.</summary>
    private static MeshInstance3D Solid() => new() { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
}
