using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;
using Environment = Godot.Environment;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation pictures of the unit tokens: one coin, or the fortification mark, on a transparent background.</summary>
/// <remarks>
/// <para>Purpose: Renders one of the client's own coins from straight above in a viewport of its own, in the color of seat 1, with the same meshes, materials and raised symbols that the map uses. A mercenary coin carries its credits sign. The fortification token is a hex outline with the ticks that the map draws along a fortified hex's edges, from the same rule. The viewport is drawn large and shrunk to 48 by 48 pixels, so the edges are smooth.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for each token shot.</para>
/// <para>Expected outcome: <see cref="Picture"/> returns the transparent image once the raised symbol is ready and the viewport has drawn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TokenDocShots : IDocShotScene
{
    private const int DrawnSize = 192;
    private const int TokenSize = 48;
    private const float CoinRadius = 3f;
    private const float HexRadius = 4.4f;
    private const int SettleFrames = 20;

    private readonly DocShot _shot;
    private readonly UnitCoinKit _kit = new();
    private SubViewport? _viewport;
    private CoinStack? _stack;
    private int _frames;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which token to draw.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has drawn nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public TokenDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => true;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        if (_viewport is null)
        {
            _viewport = Build();
            tree.Root.AddChild(_viewport);
        }

        if (_stack is not null && !_kit.ReliefReady)
        {
            return false;
        }

        if (_stack is not null && _frames == 0)
        {
            _stack.SetRaised(_kit, true);
        }

        return ++_frames > SettleFrames;
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => null;

    /// <inheritdoc />
    public Image? Picture(SceneTree tree)
    {
        Image? image = _viewport?.GetTexture().GetImage();
        image?.Resize(TokenSize, TokenSize, Image.Interpolation.Lanczos);
        return image;
    }

    private SubViewport Build()
    {
        var viewport = new SubViewport
        {
            Size = new Vector2I(DrawnSize, DrawnSize),
            TransparentBg = true,
            OwnWorld3D = true,
            Msaa3D = Viewport.Msaa.Msaa8X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        MapLights lights = MapLighting.AddTo(viewport);
        lights.Environment.BackgroundMode = Environment.BGMode.ClearColor;
        lights.Sun.ShadowEnabled = false;
        var camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = (_shot == DocShot.TokenFortification ? HexRadius : CoinRadius) * 2f * 1.08f, Current = true };
        viewport.AddChild(camera);
        camera.LookAtFromPosition(new Vector3(0f, 30f, 0f), Vector3.Zero, new Vector3(0f, 0f, -1f));
        if (_shot == DocShot.TokenFortification)
        {
            AddFortification(viewport);
        }
        else
        {
            AddCoin(viewport);
        }

        return viewport;
    }

    private void AddCoin(SubViewport viewport)
    {
        (string symbol, bool hired) = _shot switch
        {
            DocShot.TokenArmor => (UnitCoinKit.NameOf(UnitType.Armor), false),
            DocShot.TokenNaval => (UnitCoinKit.NameOf(UnitType.Naval), false),
            DocShot.TokenAir => (UnitCoinKit.NameOf(UnitType.Air), false),
            DocShot.TokenMissile => (UnitCoinKit.NameOf(UnitType.Missile), false),
            DocShot.TokenMercenary => (UnitCoinKit.NameOf(UnitType.Infantry), true),
            _ => (UnitCoinKit.NameOf(UnitType.Infantry), false),
        };
        SeatColors colors = SeatPalettes.Of(Owner.Of(new SeatId(1)));
        var white = new RgbColor(255, 255, 255);
        _stack = new CoinStack(_kit, stem: false);
        _stack.Set(_kit, new CoinLook { Body = colors.Map, Rim = white, Symbol = symbol, Glyph = white, Mirror = false, Alpha = 1f, Coins = 1, Count = 1, Hired = hired }, false);
        _stack.SetLabelPixelSize(new BadgeSizer().PixelSize * 1080f / DrawnSize * 10f);
        _stack.Face(Vector3.Zero);
        _stack.Root.Visible = true;
        viewport.AddChild(_stack.Root);
    }

    // The hex outline and the ticks along its edges, in the seat's color, from the rule that the map's fortification marks follow.
    private void AddFortification(SubViewport viewport)
    {
        PlanePoint[] ring = [.. Enumerable.Range(0, 6).Select(corner => new PlanePoint(HexRadius * Math.Cos(Math.PI / 3 * corner), HexRadius * Math.Sin(Math.PI / 3 * corner)))];
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        Color line = new(0.36f, 0.43f, 0.5f);
        for (int corner = 0; corner < ring.Length; corner++)
        {
            Line(surface, ring[corner], ring[(corner + 1) % ring.Length], 0.2f, line);
        }

        Color seat = TokenLayer.ToColor(SeatPalettes.Of(Owner.Of(new SeatId(1))).Map);
        foreach (TickSegment tick in FortificationTicks.Segments(ring, 6, 3, HexRadius * 0.28))
        {
            Line(surface, tick.From, tick.To, 0.42f, seat);
        }

        var material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        viewport.AddChild(new MeshInstance3D { Mesh = surface.Commit(), MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _frames = 0;
    }

    // A thin flat rectangle between two points of the ground plane.
    private static void Line(SurfaceTool surface, PlanePoint from, PlanePoint to, float width, Color color)
    {
        var a = new Vector2((float)from.X, (float)from.Y);
        var b = new Vector2((float)to.X, (float)to.Y);
        Vector2 side = (b - a).Normalized().Orthogonal() * (width / 2f);
        Vector3[] corners = [Flat(a - side), Flat(a + side), Flat(b + side), Flat(b - side)];
        foreach (int index in new[] { 0, 1, 2, 0, 2, 3 })
        {
            surface.SetColor(color);
            surface.AddVertex(corners[index]);
        }
    }

    private static Vector3 Flat(Vector2 point) => new(point.X, 0f, point.Y);
}
