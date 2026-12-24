using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>One reusable node: up to two coins, a symbol, a badge, a credits sign and the selection ring.</summary>
/// <remarks>
/// <para>Purpose: Created once and set again for every view.</para>
/// <para>When to use: Only by <see cref="UnitLayer"/>.</para>
/// <para>Expected outcome: A node tree that holds no state beyond its place.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CoinStack
{
    /// <summary>The most coins drawn for one pile.</summary>
    public const int MaxCoins = 2;

    /// <summary>The vertical step between coins of one pile.</summary>
    private const float PileStep = 0.4f;

    /// <summary>How much larger than the placement radius a coin is drawn.</summary>
    /// <remarks>The reference's marker is 0.6 of a hex, and the owner asked for a third less, so the coin's drawn radius is <see cref="TokenStem.DrawnRadius"/>, 2 units on a hex 10 units wide.</remarks>
    private const float CoinScale = (float)(TokenStem.DrawnRadius / TokenPlacement.Radius);

    /// <summary>The second coin of a pile lies a third of a radius to the right, as the reference's 6 px of 18.</summary>
    private const float PileDx = (float)TokenPlacement.Radius / 3f;

    /// <summary>The second coin lies a sixth of a radius up, as the reference's 3 px of 18.</summary>
    private const float PileDz = -(float)TokenPlacement.Radius / 6f;

    /// <summary>The coin's thickness in world units, before <see cref="CoinScale"/>.</summary>
    private const float Thickness = (float)TokenPlacement.Thickness;

    /// <summary>The coin parts.</summary>
    private readonly List<(MeshInstance3D Body, MeshInstance3D Rim)> _coins = [];

    /// <summary>The visible edge of each coin, which turns and moves with it.</summary>
    private readonly List<MeshInstance3D> _edges = [];

    /// <summary>The thin outlines of the coins, shown while the pointer is over the player's own pile.</summary>
    private readonly List<MeshInstance3D> _outlines = [];

    /// <summary>How far above a coin's middle its hover outline lies, along the coin's normal: on the face, over the rounded rim.</summary>
    private const float HoverLift = (Thickness / 2f) + 0.1f;

    /// <summary>Whether the hover outline shows.</summary>
    private bool _hover;

    /// <summary>The ring's pulse scale, so a frame that changes nothing writes nothing.</summary>
    private float _ringPulse = 1f;

    /// <summary>The stem from the lowest coin's lower rim to the ground.</summary>
    private MeshInstance3D? Stem { get; }

    /// <summary>The flat disk at the stem's foot.</summary>
    private MeshInstance3D? Foot { get; }

    /// <summary>The symbol on the face of the top coin.</summary>
    private MeshInstance3D Symbol { get; }

    /// <summary>The raised symbol on the face of the top coin, shown in place of <see cref="Symbol"/> at the nearer views.</summary>
    private MeshInstance3D Relief { get; }

    /// <summary>The name and direction of the symbol that <see cref="Relief"/> would show.</summary>
    private (string Name, bool Mirrored)? _reliefKey;

    /// <summary>Whether the band asks for raised symbols.</summary>
    private bool _raised;

    /// <summary>The count badge.</summary>
    private readonly Label3D _badge = MapLabel();

    /// <summary>How large a stack's mixed symbol is against a unit type's: the reference's half, a third larger at the owner's request, so it reads about as large as the type symbols.</summary>
    private const float MixedShare = 0.5f * (4f / 3f);

    /// <summary>The sign of a hired unit.</summary>
    private readonly Label3D _money = MapLabel();

    /// <summary>How much larger than the badge the credits sign is drawn: the reference's share, a third larger at the owner's request.</summary>
    private const float MoneyShare = 0.0243f / 0.0226f * (4f / 3f);

    /// <summary>Whether the coins use the rounded, lit rim. Read when the stack is made, and again by <see cref="ApplyRims"/>.</summary>
    private bool _litRims = LookSwitches.IsOn(LookEffect.Rims);

    /// <summary>The Euler angles that turn the coins to the camera.</summary>
    private Vector3 _rotation;

    /// <summary>The look that the parts show, so a frame that changes nothing writes nothing.</summary>
    private CoinLook? _look;

    /// <summary>How many coins show.</summary>
    private int _coinCount = 1;

    /// <summary>The height of the top coin's face, for the badge.</summary>
    private float _top = Thickness + 0.02f;

    /// <summary>Builds the node tree.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the coins, the symbol and the badge once.</para>
    /// <para>When to use: When the pool is short.</para>
    /// <para>Expected outcome: A hidden tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kit">The shared meshes.</param>
    /// <param name="stem">Whether the stem and its foot are made. A lost coin and the map proof's coins have none.</param>
    public CoinStack(UnitCoinKit kit, bool stem = true)
    {
        for (int index = 0; index < MaxCoins; index++)
        {
            // The coin itself casts no shadow. A shadow-only copy, drawn at about half density, lays a lighter shadow, because the coin hovers high and a full one was a large gray disk on land.
            var body = new MeshInstance3D { Mesh = kit.Body, Position = new Vector3(index * PileDx, (index * PileStep) + (Thickness / 2f), index * PileDz), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            body.AddChild(new MeshInstance3D { Mesh = kit.Body, MaterialOverride = kit.ShadowMaterial, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, Name = "Shadow" });
            var rim = _litRims
                ? new MeshInstance3D { Mesh = kit.BeveledRim, Position = body.Position, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }
                : new MeshInstance3D
                {
                    Mesh = kit.Rim,
                    Scale = new Vector3(1f, 0.45f, 1f),
                    Position = new Vector3(index * PileDx, (index * PileStep) + Thickness, index * PileDz),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
            var edge = new MeshInstance3D { Mesh = kit.Edge, Position = body.Position, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            Root.AddChild(body);
            Root.AddChild(rim);
            Root.AddChild(edge);
            var outline = new MeshInstance3D { Mesh = kit.HoverRing, MaterialOverride = kit.HoverMaterial, Position = body.Position + new Vector3(0f, HoverLift, 0f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            Root.AddChild(outline);
            _coins.Add((body, rim));
            _edges.Add(edge);
            _outlines.Add(outline);
        }

        if (stem)
        {
            Stem = new MeshInstance3D { Mesh = kit.Stem, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            Foot = new MeshInstance3D { Mesh = kit.Foot, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Name = CoinNodes.Foot };
            Root.AddChild(Stem);
            Root.AddChild(Foot);
        }

        Symbol = new MeshInstance3D { Mesh = kit.Symbol, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Name = CoinNodes.Symbol };
        // The build markers cut the coins in this group out of themselves, so the coins look drawn over them.
        Root.AddToGroup(CoinNodes.Group);
        Root.AddChild(Symbol);
        Relief = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
        Root.AddChild(Relief);
        _badge.Name = CoinNodes.Badge;
        Root.AddChild(_badge);
        _money.Text = "\u00a4";
        _money.Visible = false;
        Root.AddChild(_money);
        Ring = new MeshInstance3D
        {
            Mesh = kit.SelectionRing,
            MaterialOverride = kit.SelectionMaterial,
            Scale = new Vector3(0.8f, 0.25f, 0.8f),
            Position = new Vector3(0f, (-(float)TokenPlacement.Hover + 0.2f) / CoinScale, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        Root.AddChild(Ring);
        Root.Scale = new Vector3(CoinScale, CoinScale, CoinScale);
        Root.Visible = false;
    }

    /// <summary>How far the stack is lifted above its resting place, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: A selected stack lifts a little, and a flying coin rides above its place. It is a plain height that any caller may set. <see cref="UnitLayer"/> adds it to the root's height, and the ring and the stem follow.</para>
    /// <para>When to use: Set by <see cref="StackLifts"/>, and placed by <see cref="UnitLayer"/>.</para>
    /// <para>Expected outcome: 0 for a stack at rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float Lift { get; set; }

    /// <summary>Whether the lift is heading up, which <see cref="StackLifts"/> keeps.</summary>
    public bool LiftSelected { get; set; }

    /// <summary>Whether the stack's <see cref="Lift"/> is the height of a flight's arc.</summary>
    /// <remarks>
    /// <para>Purpose: A node that stops flying and is reused for a resting pile must drop to the ground at once.</para>
    /// <para>When to use: Set by the unit layer when it places a flying mover, and cleared when the node is taken for another use.</para>
    /// <para>Expected outcome: False for a stack on the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Flying { get; set; }

    /// <summary>Puts the selection ring back on the ground under a lifted stack.</summary>
    /// <remarks>
    /// <para>Purpose: The root rises by the lift, so the ring, which is the root's child, sinks by the same amount to stay on the ground.</para>
    /// <para>When to use: After the root's height is set.</para>
    /// <para>Expected outcome: The ring lies at the ground's height under the stack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void PlaceRing() =>
        Ring.Position = new Vector3(0f, ((-(float)TokenPlacement.Hover + 0.2f) - Lift) / CoinScale, 0f);

    /// <summary>Scales the ring for the pulse.</summary>
    /// <remarks>
    /// <para>Purpose: The ring grows and shrinks a little with its opacity.</para>
    /// <para>When to use: Each frame while the ring shows.</para>
    /// <para>Expected outcome: Nothing is written when the scale is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scale">The pulse's scale from 1.00 to 1.08.</param>
    public void SetRingPulse(float scale)
    {
        if (scale == _ringPulse)
        {
            return;
        }

        _ringPulse = scale;
        Ring.Scale = new Vector3(0.8f * scale, 0.25f, 0.8f * scale);
    }

    /// <summary>Shows or hides the hover outline.</summary>
    /// <remarks>
    /// <para>Purpose: Outlines the coins of the player's own pile under the pointer.</para>
    /// <para>When to use: When the coin under the pointer or the board changes.</para>
    /// <para>Expected outcome: Each visible coin has an outline while hovered. Nothing is written when unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hover">Whether the outline shows.</param>
    public void SetHover(bool hover)
    {
        if (hover == _hover)
        {
            return;
        }

        _hover = hover;
        for (int index = 0; index < _outlines.Count; index++)
        {
            _outlines[index].Visible = hover && index < _coinCount;
        }
    }

    /// <summary>The gold ring on the ground under the stack.</summary>
    /// <remarks>
    /// <para>Purpose: Marks a stack that holds a selected unit.</para>
    /// <para>When to use: Shown and hidden by <see cref="UnitLayer.ShowSelection"/>.</para>
    /// <para>Expected outcome: Hidden for a new stack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MeshInstance3D Ring { get; }

    /// <summary>Gives the angles that turn a coin to a camera.</summary>
    /// <remarks>
    /// <para>Purpose: Coins stand up toward the camera, which looks down at its tilt, and follow its turn around the vertical axis.</para>
    /// <para>When to use: For a stack that is not in the unit layer's pool, such as a lost coin.</para>
    /// <para>Expected outcome: Euler angles for <see cref="Face"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="yawDegrees">The camera's turn around the vertical axis.</param>
    public static Vector3 FacingFor(double yawDegrees) => new(Mathf.DegToRad(90f - (float)CameraPose.TiltDegrees), Mathf.DegToRad((float)yawDegrees), 0f);

    /// <summary>Scales the whole stack.</summary>
    /// <remarks>
    /// <para>Purpose: A lost coin shrinks as it sinks.</para>
    /// <para>When to use: Each frame of a wreck.</para>
    /// <para>Expected outcome: The stack is drawn at its usual size times the factor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="factor">The share of the usual size.</param>
    public void SetSize(float factor) => Root.Scale = new Vector3(CoinScale * factor, CoinScale * factor, CoinScale * factor);

    /// <summary>Turns the coins and their symbol to the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the label, the credits sign and the selection ring where they are.</para>
    /// <para>When to use: When the stack is placed and when the camera turns.</para>
    /// <para>Expected outcome: The bodies, rims and symbol are rotated. Nothing is written when they already are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rotation">The Euler angles.</param>
    public void Face(Vector3 rotation)
    {
        if (rotation == _rotation)
        {
            return;
        }

        _rotation = rotation;
        foreach ((MeshInstance3D body, MeshInstance3D rim) in _coins)
        {
            body.Rotation = rotation;
            rim.Rotation = rotation;
        }

        foreach (MeshInstance3D edge in _edges)
        {
            edge.Rotation = rotation;
        }

        foreach (MeshInstance3D outline in _outlines)
        {
            outline.Rotation = rotation;
        }

        Symbol.Rotation = rotation;
        Relief.Rotation = rotation;
        Layout();
    }

    /// <summary>Turns a step along the pile's screen axes into a position inside the stack.</summary>
    /// <remarks>
    /// <para>Purpose: As in the reference, the second coin sits up and to the right of the first and the count badge at the upper right, on the screen, whichever way the camera is turned. The steps are given for a camera that looks north and are turned with it.</para>
    /// <para>When to use: By <see cref="Layout"/>.</para>
    /// <para>Expected outcome: The position, in the stack's own units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="right">The step to the right on the screen.</param>
    /// <param name="height">The step up the coin's height.</param>
    /// <param name="away">The step away from the camera, which is up the screen on the ground.</param>
    private Vector3 Screen(float right, float height, float away) =>
        (Basis.FromEuler(new Vector3(0f, _rotation.Y, 0f)) * new Vector3(right, 0f, away)) + new Vector3(0f, height, 0f);

    /// <summary>Gives the coins the rim that the Coin rims row asks for.</summary>
    /// <remarks>
    /// <para>Purpose: The lit rim and the flat rim are different meshes with their own materials and places, so a row change swaps all three on each coin.</para>
    /// <para>When to use: By a layer that owns the stack, after the row changed.</para>
    /// <para>Expected outcome: The rims match the row. A stack that already matches is left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kit">The shared meshes and materials.</param>
    public void ApplyRims(UnitCoinKit kit)
    {
        bool lit = LookSwitches.IsOn(LookEffect.Rims);
        if (lit == _litRims)
        {
            return;
        }

        _litRims = lit;
        foreach ((MeshInstance3D _, MeshInstance3D rim) in _coins)
        {
            rim.Mesh = lit ? kit.BeveledRim : kit.Rim;
            rim.Scale = lit ? Vector3.One : new Vector3(1f, 0.45f, 1f);
        }

        if (_look is { } look)
        {
            for (int index = 0; index < _coins.Count; index++)
            {
                _coins[index].Rim.MaterialOverride = lit ? kit.RimLitOf(look.Rim, look.Alpha) : kit.RimOf(look.Rim, look.Alpha);
            }
        }

        Layout();
    }

    /// <summary>Puts the coins, the symbol and the count badge in place for the camera's turn.</summary>
    /// <remarks>
    /// <para>Purpose: Their places depend on the camera's turn and on how many coins the pile has.</para>
    /// <para>When to use: When the facing or the look changes.</para>
    /// <para>Expected outcome: Everything is at its place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Layout()
    {
        for (int index = 0; index < _coins.Count; index++)
        {
            _coins[index].Body.Position = Screen(index * PileDx, (index * PileStep) + (Thickness / 2f), index * PileDz);
            _coins[index].Rim.Position = _litRims ? _coins[index].Body.Position : Screen(index * PileDx, (index * PileStep) + Thickness, index * PileDz);
            _edges[index].Position = _coins[index].Body.Position;
            _outlines[index].Position = _coins[index].Body.Position + (Basis.FromEuler(_rotation) * new Vector3(0f, HoverLift, 0f));
        }

        PlaceSymbol();
        _badge.Position = Screen((float)TokenPlacement.Radius * 0.9f, _top + 2.2f, 0f);
    }

    /// <summary>Sets the world size of one font pixel of the badge and the credits sign.</summary>
    /// <remarks>
    /// <para>Purpose: The labels have a fixed screen size, which <see cref="BadgeSizer"/> keeps between 13 and 20 pixels. The stack's own scale divides out, because a fixed-size label still takes its parent's scale.</para>
    /// <para>When to use: When the badge's step changes, and when a stack is made.</para>
    /// <para>Expected outcome: Both labels have the size. Nothing is written when they already have it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pixelSize">The size from <see cref="BadgeSizer.PixelSize"/>.</param>
    public void SetLabelPixelSize(float pixelSize)
    {
        float size = pixelSize / CoinScale;
        if (size == _badge.PixelSize)
        {
            return;
        }

        _badge.PixelSize = size;
        _money.PixelSize = size * MoneyShare;
    }

    /// <summary>Makes a label that stands on the map.</summary>
    /// <remarks>
    /// <para>Purpose: The badge and the credits sign are black with a white outline, in the reference's <c>bold 13px</c> at a fixed screen size, and nothing on the map hides them.</para>
    /// <para>When to use: When a stack is made.</para>
    /// <para>Expected outcome: A label that faces the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Label3D MapLabel() => new()
    {
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
        FixedSize = true,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
        FontSize = BadgeSizer.FontSize,
        PixelSize = 0.001f,
        NoDepthTest = true,
        RenderPriority = MapDrawOrder.CoinBadges,
        OutlineRenderPriority = MapDrawOrder.CoinBadgeHalos,
        Modulate = Colors.Black,
        OutlineModulate = Colors.White,
        OutlineSize = 6,
        Font = ChromeTheme.Bold,
    };

    /// <summary>Puts the symbol on the face of the top coin, along the coin's own normal.</summary>
    /// <remarks>
    /// <para>Purpose: The symbol lies just above the face at every angle, so it never sinks into the coin.</para>
    /// <para>When to use: When the coins turn or their number changes.</para>
    /// <para>Expected outcome: The symbol is on the top coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void PlaceSymbol()
    {
        int top = Math.Max(1, _coinCount) - 1;
        Vector3 center = Screen(top * PileDx, (top * PileStep) + (Thickness / 2f), top * PileDz);
        Vector3 normal = Basis.FromEuler(_rotation) * Vector3.Up;
        Symbol.Position = center + (normal * ((Thickness / 2f) + 0.03f));
        Relief.Position = center + (normal * (Thickness / 2f));

        // A hired unit's sign stands in the middle of the symbol, at the owner's request.
        _money.Position = center + (normal * ((Thickness / 2f) + 0.05f));
    }

    /// <summary>Shows the raised symbol or the flat picture.</summary>
    /// <remarks>
    /// <para>Purpose: The raised symbol shows only at the nearer views, where a coin is big on the screen.</para>
    /// <para>When to use: When the band changes, and when the stack is made.</para>
    /// <para>Expected outcome: One of the two symbols is visible. Nothing is written when the state is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kit">The shared meshes.</param>
    /// <param name="raised">Whether symbols stand raised.</param>
    public void SetRaised(UnitCoinKit kit, bool raised)
    {
        _raised = raised;
        ApplyRaised(kit);
    }

    /// <summary>Puts the visible symbol in step with the band and the stack's look.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the mesh by the symbol's name and direction, and keeps the flat picture when the raised one is not wanted or not ready.</para>
    /// <para>When to use: When the band or the look changes.</para>
    /// <para>Expected outcome: The raised symbol shows when the band asks for it, the kit is ready and the stack has a look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kit">The shared meshes.</param>
    private void ApplyRaised(UnitCoinKit kit)
    {
        bool show = _raised && _reliefKey is not null && kit.ReliefReady;
        if (show)
        {
            ArrayMesh mesh = kit.ReliefMeshOf(_reliefKey!.Value.Name, _reliefKey.Value.Mirrored);
            if (Relief.Mesh != mesh)
            {
                Relief.Mesh = mesh;
            }
        }

        if (Relief.Visible != show)
        {
            Relief.Visible = show;
            Symbol.Visible = !show;
        }
    }

    /// <summary>Puts the stem and its foot at a place.</summary>
    /// <remarks>
    /// <para>Purpose: The stem goes from the coin's lower rim straight down to the ground at its own point, which is toward the camera from the hex's middle, so it must follow the camera's turn, the relief and a moving coin. The root's height and place must already be set.</para>
    /// <para>When to use: After the stack is placed on the ground and whenever the camera turns.</para>
    /// <para>Expected outcome: The stem spans the place's top and foot, and the disk lies on the ground at its foot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="place">Where the stem stands.</param>
    public void PlaceStem(TokenStemPlace place)
    {
        if (Stem is null || Foot is null)
        {
            return;
        }

        float rootY = Root.Position.Y;
        float x = (float)(place.X - X) / CoinScale;
        float z = (float)(place.Z - Z) / CoinScale;
        float length = (float)place.Length / CoinScale;
        float footY = ((float)place.FootHeight - rootY) / CoinScale;
        Stem.Position = new Vector3(x, footY + (length / 2f), z);
        Stem.Scale = new Vector3(1f, length, 1f);
        Foot.Position = new Vector3(x, footY + 0.05f / CoinScale, z);
    }

    /// <summary>The hex that the stack stands in.</summary>
    /// <remarks>
    /// <para>Purpose: A coin hit and the ring both answer with a hex.</para>
    /// <para>When to use: Set when the stack is placed.</para>
    /// <para>Expected outcome: The hex of the last placement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell Cell { get; set; }

    /// <summary>Whether the stack is a last-seen marker.</summary>
    /// <remarks>
    /// <para>Purpose: Last-seen markers take no click and get no ring.</para>
    /// <para>When to use: Set with the stack's look.</para>
    /// <para>Expected outcome: True for a marker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsGhost { get; private set; }

    /// <summary>The node that goes under a terrain column.</summary>
    public Node3D Root { get; } = new();

    /// <summary>The world X of the hex's center.</summary>
    public double X { get; set; }

    /// <summary>The world Z of the hex's center.</summary>
    public double Z { get; set; }

    /// <summary>Sets what the node shows.</summary>
    /// <remarks>
    /// <para>Purpose: Copies a pile's facts into the shared parts without making any resource.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: The coins, symbol and badge show the pile. Nothing is written when they already do.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kit">The shared materials.</param>
    /// <param name="look">How the stack looks.</param>
    /// <param name="ghost">Whether this is a last-seen marker.</param>
    public void Set(UnitCoinKit kit, CoinLook look, bool ghost)
    {
        IsGhost = ghost;
        if (look == _look)
        {
            return;
        }

        _look = look;
        RgbColor body = look.Body;
        RgbColor rim = look.Rim;
        string symbol = look.Symbol;
        RgbColor glyph = look.Glyph;
        bool mirror = look.Mirror;
        float alpha = look.Alpha;
        int coins = look.Coins;
        int count = look.Count;
        bool hired = look.Hired;
        for (int index = 0; index < MaxCoins; index++)
        {
            (MeshInstance3D coinBody, MeshInstance3D coinRim) = _coins[index];
            coinBody.Visible = coinRim.Visible = _edges[index].Visible = index < coins;
            coinBody.MaterialOverride = kit.BodyOf(body, alpha);
            coinRim.MaterialOverride = _litRims ? kit.RimLitOf(rim, alpha) : kit.RimOf(rim, alpha);
            _edges[index].MaterialOverride = kit.EdgeOf(body, alpha);
        }

        if (Stem is not null && Foot is not null)
        {
            Stem.MaterialOverride = Foot.MaterialOverride = kit.StemOf(body, alpha);
        }

        float top = ((coins - 1) * PileStep) + Thickness + 0.02f;
        _coinCount = coins;
        _top = top;
        for (int index = 0; index < _outlines.Count; index++)
        {
            _outlines[index].Visible = _hover && index < coins;
        }

        Symbol.MaterialOverride = kit.SymbolOf(symbol, glyph, alpha);
        bool mixed = string.Equals(symbol, "mixed", StringComparison.Ordinal);
        Symbol.Scale = new Vector3((mirror && !mixed ? -1f : 1f) * (mixed ? MixedShare : 1f), 1f, mixed ? MixedShare : 1f);
        _reliefKey = (symbol, mirror && !mixed);
        Relief.MaterialOverride = kit.ReliefOf(glyph, alpha);
        Relief.Scale = mixed ? new Vector3(MixedShare, MixedShare, MixedShare) : Vector3.One;
        ApplyRaised(kit);
        _money.Visible = hired;
        _badge.Visible = count > 1;
        _badge.Text = count.ToString(CultureInfo.InvariantCulture);
        Layout();
    }
}
