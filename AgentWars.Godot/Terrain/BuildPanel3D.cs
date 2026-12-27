using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>One reusable build panel in the world: a leaned board with its icon and text on two posts.</summary>
/// <remarks>
/// <para>Purpose: The nodes of one panel, filled from a <see cref="BuildPanel"/> and stood on its hex.</para>
/// <para>When to use: Pooled by <see cref="BuildPanelLayer"/>.</para>
/// <para>Expected outcome: The panel shows its figures, and its board and posts cast the sun's shadow.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BuildPanel3D
{
    /// <summary>The font size of the labels, high enough to stay sharp when the camera is close.</summary>
    private const int FontSize = 96;

    /// <summary>The share of the font size that a capital stands.</summary>
    private const float CapShare = 0.72f;

    /// <summary>The space at the face's sides and between the icon and the text, as a share of the width.</summary>
    private const float Margin = 0.06f;

    /// <summary>The leaning board, whose face takes the side color or black.</summary>
    private readonly MeshInstance3D _board;

    /// <summary>The hammer or hire sign at the face's left.</summary>
    private readonly Label3D _icon;

    /// <summary>The bold text of the production or the queue.</summary>
    private readonly Label3D _text;

    /// <summary>The viewer's color that the face of an offered panel was painted with.</summary>
    private Color _side;

    /// <summary>Makes the nodes of a hidden panel.</summary>
    /// <param name="kit">The shared meshes and materials.</param>
    public BuildPanel3D(BuildPanelKit kit)
    {
        _board = Slab(kit);
        Root.AddChild(_board);
        float postX = (float)(PanelGeometry.Width * (0.5 - PanelGeometry.PostInset));
        float postZ = -(float)((PanelGeometry.Thickness / 2.0) + PanelGeometry.PostRadius);
        foreach (float side in new[] { -1f, 1f })
        {
            Root.AddChild(new MeshInstance3D
            {
                Mesh = kit.Post,
                MaterialOverride = kit.Paint(TokenLayer.ToColor(PieceColors.Post)),
                Position = new Vector3(side * postX, BuildPanelKit.PostMiddle, postZ),
            });
        }

        _icon = Label();
        _text = Label();
        _text.HorizontalAlignment = HorizontalAlignment.Left;
        _icon.Text = ProductionLabels.Sign;
        _board.AddChild(_icon);
        _board.AddChild(_text);
        Root.Visible = false;
    }

    /// <summary>The node that goes under a terrain column.</summary>
    public Node3D Root { get; } = new();

    /// <summary>What the panel shows, or null before its first use.</summary>
    public BuildPanel? Shown { get; private set; }

    /// <summary>Fills the panel.</summary>
    /// <param name="kit">The shared materials.</param>
    /// <param name="panel">What to show.</param>
    /// <param name="side">The viewer's side color.</param>
    public void Set(BuildPanelKit kit, BuildPanel panel, Color side)
    {
        if (Shown == panel && _side == side)
        {
            return;
        }

        Shown = panel;
        _side = side;
        Color face = panel.IsHire ? side.Lightened(BuildPanels.HireLighten) : panel.Offered ? side : TokenLayer.ToColor(PieceColors.OffFill);
        bool picked = panel.Offered && panel.Selected;
        _board.SetSurfaceOverrideMaterial(0, kit.Paint(picked ? face.Lightened(BuildPanels.SelectedLighten) : face));
        _board.SetSurfaceOverrideMaterial(1, kit.Paint(TokenLayer.ToColor(picked ? PieceColors.Cream : PieceColors.Border)));
        _icon.Modulate = TokenLayer.ToColor(BuildPanels.IconColor(panel));
        _text.Modulate = TokenLayer.ToColor(BuildPanels.TextColor(panel));
        _text.Text = panel.Text;
        LayOut();
    }

    /// <summary>Makes the leaned board.</summary>
    private static MeshInstance3D Slab(BuildPanelKit kit) => new()
    {
        Mesh = kit.Board,
        Position = new Vector3(0f, BuildPanelKit.BoardHeight, 0f),
        Rotation = new Vector3(-Mathf.DegToRad((float)PanelGeometry.LeanDegrees), 0f, 0f),
    };

    /// <summary>Makes one of the face's labels.</summary>
    /// <remarks>
    /// <para>Purpose: The icon and the text share their font, shading and draw order.</para>
    /// <para>When to use: Twice, when the panel is made.</para>
    /// <para>Expected outcome: A bold, unshaded label that lies on the face.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The label.</returns>
    private static Label3D Label() => new()
    {
        Font = BuildPanelKit.TextFont,
        FontSize = FontSize,
        OutlineSize = 0,
        Shaded = true,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        RenderPriority = MapDrawOrder.PieceSymbols,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    /// <summary>Puts the icon at the left of the face and the text beside it, shrunk when it is long.</summary>
    private void LayOut()
    {
        float width = (float)PanelGeometry.Width;
        float height = (float)PanelGeometry.Height;
        float front = (float)((PanelGeometry.Thickness / 2.0) + PieceGeometry.SymbolGap);
        _icon.PixelSize = height * (float)PanelGeometry.IconShare / (FontSize * CapShare);
        float iconWidth = BuildPanelKit.TextFont.GetStringSize(_icon.Text, fontSize: FontSize).X * _icon.PixelSize;
        float left = (-width / 2f) + (width * Margin);
        _icon.Position = new Vector3(left + (iconWidth / 2f), 0f, front);

        float start = left + iconWidth + (width * Margin / 2f);
        float room = (width / 2f) - (width * Margin) - start;
        float pixel = height * (float)PanelGeometry.TextShare / (FontSize * CapShare);
        float wide = BuildPanelKit.TextFont.GetStringSize(_text.Text, fontSize: FontSize).X * pixel;
        _text.PixelSize = wide > room ? pixel * room / wide : pixel;
        _text.Position = new Vector3(start, 0f, front);
    }
}
