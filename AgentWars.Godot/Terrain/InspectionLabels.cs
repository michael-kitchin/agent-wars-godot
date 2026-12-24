using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>How one text of the inspection layer is drawn.</summary>
/// <remarks>
/// <para>Purpose: A pooled node draws plain or bold labels and the production sign in turn, so a style is set as a whole, and each of its parts only when it differs.</para>
/// <para>When to use: With <see cref="InspectionLabels.Set"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Face">The font, or null for the fallback font.</param>
/// <param name="Color">The text's color.</param>
/// <param name="Outline">The edge's width in font pixels, or 0 for none.</param>
internal readonly record struct LabelStyle(Font? Face, Color Color, int Outline);

/// <summary>The pooled text nodes of the inspection layer.</summary>
/// <remarks>
/// <para>Purpose: Keeps the making, styling and measuring of the layer's texts apart from where the layer places them.</para>
/// <para>When to use: By <see cref="InspectionLayer"/>, which gives each label a slot.</para>
/// <para>Expected outcome: Each slot's node shows its text, and a node is made only when the layer's budget allows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parent">The node the texts are added to.</param>
/// <param name="takeNode">Asks the layer's budget for one new node, and says whether it may be made.</param>
internal sealed class InspectionLabels(Node3D parent, Func<bool> takeNode)
{
    /// <summary>The most nodes of each kind in the pool.</summary>
    public const int PoolLimit = 2500;

    /// <summary>The font size that the labels are made at, in pixels. They are scaled to their size on the screen.</summary>
    public const int FontPx = 24;

    /// <summary>The white edge of a label, in font pixels. The reference strokes its labels 1.25 px wide on a 10 to 11 px font, so its edge outside the glyph is about a twentieth of the text's height, and a thicker edge washes the black fill out to grey on snow.</summary>
    private const int OutlineFontPx = 2;

    /// <summary>The bold face of the labels of hexes that the viewer holds: a light bold, so the hammer glyph keeps its shape at the larger size.</summary>
    private static readonly FontVariation BoldFont = new() { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.35f };

    /// <summary>The size of each text at <see cref="FontPx"/>, by text, face and edge.</summary>
    private readonly Dictionary<(string Text, Font? Face, int Outline), Vector2> _sizes = [];

    /// <summary>Black text with a white edge, as the reference strokes its labels.</summary>
    public static LabelStyle Plain { get; } = new(null, Colors.Black, OutlineFontPx);

    /// <summary>The bold labels of the hexes the viewer holds.</summary>
    public static LabelStyle Bold { get; } = new(BoldFont, Colors.Black, OutlineFontPx);

    /// <summary>The production sign, in the interface's colors and with no edge, so its shape stays clear beside the number, as on a build marker.</summary>
    public static LabelStyle Sign { get; } = new(ChromeTheme.Bold, Colors.White, 0);

    /// <summary>The nodes, by slot.</summary>
    /// <remarks>
    /// <para>Purpose: The layer hides the nodes that a layout left unused.</para>
    /// <para>When to use: By the layer after a layout.</para>
    /// <para>Expected outcome: Every node made so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<Label3D> Nodes { get; } = [];

    /// <summary>Shows a text in a slot.</summary>
    /// <remarks>
    /// <para>Purpose: Writes only what differs from the node's last text, style, size and place, because each write makes Godot shape the text again.</para>
    /// <para>When to use: For each label of a layout.</para>
    /// <para>Expected outcome: The text's size on the screen to keep place names clear of, or null when the pool is full or the budget made no node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="slot">The node's place in the pool.</param>
    /// <param name="text">The text.</param>
    /// <param name="px">The text's height on the screen, in pixels.</param>
    /// <param name="style">How it is drawn.</param>
    /// <param name="at">Where the text is centered.</param>
    /// <param name="worldPerPixel">How many world units a pixel spans at one unit from the camera.</param>
    public Vector2? Set(int slot, string text, double px, LabelStyle style, Vector3 at, double worldPerPixel)
    {
        if (slot >= PoolLimit || !Made(slot))
        {
            return null;
        }

        Label3D node = Nodes[slot];
        if (!string.Equals(node.Text, text, StringComparison.Ordinal))
        {
            node.Text = text;
        }

        if (node.Font != style.Face)
        {
            node.Font = style.Face;
        }

        if (node.Modulate != style.Color)
        {
            node.Modulate = style.Color;
        }

        if (node.OutlineSize != style.Outline)
        {
            node.OutlineSize = style.Outline;
        }

        float size = (float)(px / FontPx * worldPerPixel);
        if (!Mathf.IsEqualApprox(node.PixelSize, size))
        {
            node.PixelSize = size;
        }

        if (!node.GlobalPosition.IsEqualApprox(at))
        {
            node.GlobalPosition = at;
        }

        if (!node.Visible)
        {
            node.Visible = true;
        }

        return TextSize(text, style) * (float)(px / FontPx);
    }

    /// <summary>Gives the size of a text at the font size the labels are made at.</summary>
    /// <remarks>
    /// <para>Purpose: The boxes that place names keep clear of, and the width of a production label's number. Each text is measured once, in the face it is drawn in.</para>
    /// <para>When to use: By <see cref="Set"/> and the layer.</para>
    /// <para>Expected outcome: The text's width and line height, with its edge, in font pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="style">How it is drawn.</param>
    public Vector2 TextSize(string text, LabelStyle style)
    {
        if (!_sizes.TryGetValue((text, style.Face, style.Outline), out Vector2 size))
        {
            size = (style.Face ?? ThemeDB.FallbackFont).GetStringSize(text, HorizontalAlignment.Left, -1f, FontPx) + new Vector2(style.Outline * 2, style.Outline * 2);
            _sizes[(text, style.Face, style.Outline)] = size;
        }

        return size;
    }

    /// <summary>Makes the nodes up to a slot, as far as the budget allows.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>Whether the slot has a node.</returns>
    private bool Made(int slot)
    {
        while (Nodes.Count <= slot)
        {
            if (!takeNode())
            {
                return false;
            }

            var made = new Label3D
            {
                FontSize = FontPx,
                OutlineSize = OutlineFontPx,
                Modulate = Colors.Black,
                OutlineModulate = Colors.White,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FixedSize = true,
                NoDepthTest = true,
                RenderPriority = MapDrawOrder.InspectionLabels,
                OutlineRenderPriority = MapDrawOrder.InspectionHalos,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            };
            parent.AddChild(made);
            Nodes.Add(made);
        }

        return true;
    }
}
