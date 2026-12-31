using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;
using Environment = Godot.Environment;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation pictures of the unit tokens: one piece, or the fortification mark, on a transparent background.</summary>
/// <remarks>
/// <para>Purpose: Renders one of the client's own pieces from straight above in a viewport of its own, in the color of seat 1, with the same meshes and materials that the map uses. A mercenary piece carries its marker tab. The fortification token is a hex outline with a level 4 wall inside it seen from above, from the outlines that the map's walls stand on. The viewport is drawn large and shrunk to 48 by 48 pixels, so the edges are smooth.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for each token shot.</para>
/// <para>Expected outcome: <see cref="Picture"/> returns the transparent image once the viewport has drawn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TokenDocShots : IDocShotScene
{
    private const int DrawnSize = 192;
    private const int TokenSize = 48;
    /// <summary>Half the width, in world units, that the orthogonal camera frames around a piece, a little more than the piece's radius with its tabs.</summary>
    private const float PieceRadius = 3f;
    // The radius in world units of the hex whose wall the fortification picture shows.
    private const double WallHexRadius = 2.5 * PieceGeometry.Radius;

    private const float HexRadius = 4.4f;
    // How far the stone side of the flat wall shows below its tops, in the picture's world units.
    private const float WallSideDrop = 0.3f;
    private const int SettleFrames = 20;

    private readonly DocShot _shot;
    /// <summary>The meshes and materials of the piece in the picture.</summary>
    private readonly UnitPieceKit _kit = new();
    private SubViewport? _viewport;
    /// <summary>The piece in the picture, or null for the fortification picture.</summary>
    private UnitPiece? _piece;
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
        var camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = (_shot == DocShot.TokenFortification ? HexRadius : PieceRadius) * 2f * 1.08f, Current = true };
        viewport.AddChild(camera);
        camera.LookAtFromPosition(new Vector3(0f, 30f, 0f), Vector3.Zero, new Vector3(0f, 0f, -1f));
        if (_shot == DocShot.TokenFortification)
        {
            AddFortification(viewport);
        }
        else
        {
            AddPiece(viewport);
        }

        return viewport;
    }

    /// <summary>Adds one piece of seat 1, of the type that the picture names, without a stalk.</summary>
    /// <remarks>
    /// <para>Purpose: The token pictures of the guide show each unit symbol on a piece.</para>
    /// <para>When to use: When the picture's viewport is made, for every token picture but the fortification.</para>
    /// <para>Expected outcome: A lit piece of one layer, with the marker tab for the mercenary picture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewport">The picture's viewport.</param>
    private void AddPiece(SubViewport viewport)
    {
        (UnitType type, bool hired) = _shot switch
        {
            DocShot.TokenArmor => (UnitType.Armor, false),
            DocShot.TokenNaval => (UnitType.Naval, false),
            DocShot.TokenAir => (UnitType.Air, false),
            DocShot.TokenMissile => (UnitType.Missile, false),
            DocShot.TokenMercenary => (UnitType.Infantry, true),
            _ => (UnitType.Infantry, false),
        };
        SeatColors colors = SeatPalettes.Of(Owner.Of(new SeatId(1)));
        _piece = new UnitPiece(_kit, grounded: false);
        _piece.Set(_kit, new PieceLook { Body = colors.Map, Trim = PieceColors.Cream, Symbol = UnitPictureNames.Of(type), Mirror = false, Alpha = 1f, Count = 1, Hired = hired }, false);
        _piece.Root.Visible = true;
        viewport.AddChild(_piece.Root);
    }

    // The hex outline and a level 4 wall inside it, its tops in the seat's color over a sliver of stone side, from the outlines that the map's walls stand on.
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
        // The wall of a strategic hex whose edge is 2.5 piece radii, scaled to the picture's hex.
        double share = HexRadius / WallHexRadius;
        ImmutableArray<ImmutableArray<PlanePoint>> wall = FortificationWalls.TopView(WallHexRadius);
        foreach ((float drop, Color color, float height) in new[] { (WallSideDrop, TokenLayer.ToColor(WallDimensions.SideColor), 0.01f), (0f, seat, 0.02f) })
        {
            foreach (ImmutableArray<PlanePoint> piece in wall)
            {
                Fill(surface, [.. piece.Select(point => Flat(new Vector2((float)(point.X * share), (float)(point.Y * share) + drop)) + new Vector3(0f, height, 0f))], color);
            }
        }

        var material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        ArrayMesh flat = surface.Commit();
        viewport.AddChild(new MeshInstance3D { Mesh = flat, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        GC.KeepAlive(flat);
        GC.KeepAlive(material);
        _frames = 0;
    }

    // A thin flat rectangle between two points of the ground plane.
    private static void Line(SurfaceTool surface, PlanePoint from, PlanePoint to, float width, Color color)
    {
        var a = new Vector2((float)from.X, (float)from.Y);
        var b = new Vector2((float)to.X, (float)to.Y);
        Vector2 side = (b - a).Normalized().Orthogonal() * (width / 2f);
        Vector3[] corners = [Flat(a - side), Flat(a + side), Flat(b + side), Flat(b - side)];
        Fill(surface, corners, color);
    }

    // A four-cornered piece of the ground plane, its corners in order round it.
    private static void Fill(SurfaceTool surface, Vector3[] corners, Color color)
    {
        foreach (int index in new[] { 0, 1, 2, 0, 2, 3 })
        {
            surface.SetColor(color);
            surface.AddVertex(corners[index]);
        }
    }

    private static Vector3 Flat(Vector2 point) => new(point.X, 0f, point.Y);
}
