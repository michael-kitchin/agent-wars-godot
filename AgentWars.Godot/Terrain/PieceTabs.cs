using System.Globalization;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The count tab and the marker tab of one piece.</summary>
/// <remarks>
/// <para>Purpose: Each tab is a small disk cut in half by the piece's rim, with a ring and a character lying flat on its top, lit like the layers.</para>
/// <para>When to use: One for each <see cref="UnitPiece"/>, set with its look.</para>
/// <para>Expected outcome: The count tab shows for two units or more, and the marker tab for a hired unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PieceTabs
{
    /// <summary>The font size that a tab's text is made with, large so that it stays sharp up close.</summary>
    private const int FontSize = 96;

    /// <summary>The share of the font size that a digit or a capital takes in height.</summary>
    private const float CapShare = 0.72f;

    /// <summary>The character of a hired unit.</summary>
    private const string Money = "\u00a4";

    /// <summary>One tab's nodes.</summary>
    private sealed record Tab(Node3D Root, MeshInstance3D Body, MeshInstance3D Ring, Label3D Text);

    /// <summary>The count tab.</summary>
    private readonly Tab _count;

    /// <summary>The marker tab.</summary>
    private readonly Tab _marker;

    /// <summary>Builds the two tabs under a piece's root, hidden.</summary>
    /// <param name="root">The piece's root.</param>
    /// <param name="kit">The shared meshes.</param>
    public PieceTabs(Node3D root, UnitPieceKit kit)
    {
        _count = Make(root, kit);
        _marker = Make(root, kit);
        _marker.Text.Text = Money;
        Fit(_marker.Text);
    }

    /// <summary>Whether the count tab shows.</summary>
    public bool HasCount => _count.Root.Visible;

    /// <summary>How many marker tabs show.</summary>
    public int Markers => _marker.Root.Visible ? 1 : 0;

    /// <summary>Shows and places the tabs of a look.</summary>
    /// <param name="kit">The shared materials.</param>
    /// <param name="look">The piece's look.</param>
    public void Set(UnitPieceKit kit, PieceLook look)
    {
        int layers = PieceGeometry.LayersOf(look.Count);
        _count.Root.Visible = look.Count > 1;
        _marker.Root.Visible = look.Hired;
        if (_count.Root.Visible)
        {
            _count.Text.Text = look.Count.ToString(CultureInfo.InvariantCulture);
            Fit(_count.Text);
            Apply(_count, kit, look, PieceGeometry.CountTabCenter(layers));
        }

        if (_marker.Root.Visible)
        {
            Apply(_marker, kit, look, PieceGeometry.MarkerTabCenter(layers, 0));
        }
    }

    /// <summary>Paints the rings of both tabs.</summary>
    /// <param name="paint">The paint of the piece's rings.</param>
    public void PaintRings(ShaderMaterial paint) => _count.Ring.MaterialOverride = _marker.Ring.MaterialOverride = paint;

    /// <summary>Puts one tab at its place, with the look's colors.</summary>
    private static void Apply(Tab tab, UnitPieceKit kit, PieceLook look, (double X, double Y, double Z) center)
    {
        // The center is the middle of the tab's thickness, and the tab's mesh starts at its underside.
        tab.Root.Position = new Vector3((float)center.X, (float)(center.Y - (PieceGeometry.TabThickness / 2.0)), (float)center.Z);
        tab.Body.MaterialOverride = kit.Paint(look.Body, look.Alpha, PieceRim.Tab);
        tab.Text.Modulate = new Color(TokenLayer.ToColor(look.Trim), look.Alpha);
    }

    /// <summary>Sizes a tab's text to a digit's height, or less when it would leave the ring.</summary>
    private static void Fit(Label3D label)
    {
        float pixel = (float)PieceGeometry.DigitHeight / (FontSize * CapShare);
        double width = ChromeTheme.Bold.GetStringSize(label.Text, fontSize: FontSize).X * pixel;
        label.PixelSize = pixel * (float)PieceGeometry.TextFit(width);
    }

    /// <summary>Builds one tab's nodes.</summary>
    private static Tab Make(Node3D root, UnitPieceKit kit)
    {
        var node = new Node3D { Visible = false };
        var body = new MeshInstance3D { Mesh = kit.Tab, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        var ring = new MeshInstance3D
        {
            Mesh = kit.TabRing,
            Position = new Vector3(0f, (float)(PieceGeometry.TabThickness + PieceGeometry.RingGap), 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        // A label faces the viewer's side of its own frame, so turning it down by a quarter turn lays it on the tab, its top toward the far side.
        var text = new Label3D
        {
            Font = ChromeTheme.Bold,
            FontSize = FontSize,
            OutlineSize = 0,
            Shaded = true,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            RenderPriority = MapDrawOrder.PieceBadges,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(0f, (float)(PieceGeometry.TabThickness + PieceGeometry.SymbolGap), 0f),
            Rotation = new Vector3(-Mathf.Pi / 2f, 0f, 0f),
        };
        node.AddChild(body);
        node.AddChild(ring);
        node.AddChild(text);
        root.AddChild(node);
        return new Tab(node, body, ring, text);
    }
}
