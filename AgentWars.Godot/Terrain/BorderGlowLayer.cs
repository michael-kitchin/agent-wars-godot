using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Gives the terrain's shader the edges that glow with a side's color.</summary>
/// <remarks>
/// <para>Purpose: Owns the <c>glow_edges</c> and <c>glow_masks</c> textures and the <c>glow_on</c> switch of the terrain's material. A scene that never shows a board, such as a battle's, sets no mask and so has no glow.</para>
/// <para>When to use: One for each <see cref="MapScene"/>, after the terrain is built.</para>
/// <para>Expected outcome: The glow follows the board and the Border glow switch.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BorderGlowLayer : ILookSwitchLayer
{
    /// <summary>The terrain whose material glows.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the surface and the shader parameters.</para>
    /// <para>When to use: By every method.</para>
    /// <para>Expected outcome: The built terrain of the scene.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TerrainView _terrain;

    /// <summary>The map's edges, made when the first board arrives.</summary>
    private CellEdgeTable? _table;

    /// <summary>The image behind the masks texture, kept for updates.</summary>
    private Image? _image;

    /// <summary>The masks texture that the shader reads.</summary>
    /// <remarks>
    /// <para>Purpose: Updated in place, so the shader is given it once.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: Null before the first board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImageTexture? _texture;

    /// <summary>The masks that the texture holds.</summary>
    private byte[] _shown = [];

    /// <summary>Follows the switch from the start.</summary>
    /// <param name="terrain">The built terrain.</param>
    public BorderGlowLayer(TerrainView terrain)
    {
        _terrain = terrain;
        ApplySwitches();
    }

    /// <summary>Shows the glow of a board's known controllers.</summary>
    /// <remarks>
    /// <para>Purpose: The masks are uploaded only when they change.</para>
    /// <para>When to use: When a board is drawn.</para>
    /// <para>Expected outcome: The shader glows along the edges of each known territory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public void Show(MapBoard board)
    {
        _table ??= MakeTable();
        byte[] masks = BorderGlow.Masks(_table, board.ControllerOf);
        if (masks.AsSpan().SequenceEqual(_shown))
        {
            return;
        }

        _shown = masks;
        if (_image is null)
        {
            _image = Image.CreateFromData(masks.Length, 1, false, Image.Format.R8, masks);
            _texture = HeldCalls.TextureOf(_image);
            _terrain.Material!.PutTexture("glow_masks", _texture);
        }
        else
        {
            _image.SetData(masks.Length, 1, false, Image.Format.R8, masks);
            _texture!.Update(_image);
        }
    }

    /// <inheritdoc/>
    public void ApplySwitches() => _terrain.Material!.SetShaderParameter("glow_on", LookSwitches.IsOn(LookEffect.Glow) ? 1f : 0f);

    /// <summary>Works out the map's edges and gives them to the shader.</summary>
    /// <remarks>
    /// <para>Purpose: The edges never change, so this runs once, and never in a scene that shows no board.</para>
    /// <para>When to use: By <see cref="Show"/>, for the first board.</para>
    /// <para>Expected outcome: The table, with the <c>glow_edges</c> texture set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CellEdgeTable MakeTable()
    {
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        CellEdgeTable table = CellEdgeTable.Build(frame, _terrain.Ground.Surface.Cells);
        float[] edges = table.Encode();
        byte[] bytes = new byte[edges.Length * sizeof(float)];
        Buffer.BlockCopy(edges, 0, bytes, 0, bytes.Length);
        _terrain.Material!.PutTexture("glow_edges", HeldCalls.TextureOf(Image.CreateFromData(table.Cells.Length + 1, CellEdgeTable.Rows, false, Image.Format.Rgbaf, bytes)));
        return table;
    }
}
