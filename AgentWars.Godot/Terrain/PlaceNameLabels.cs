using AgentWars.Presentation.Map;
using AgentWars.Presentation.Names;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The labels that show place names and city names, kept by name and reused from a pool.</summary>
/// <remarks>
/// <para>Purpose: Holds the engine's side of <see cref="PlaceNameLayer"/>: it makes, styles, moves and hides <see cref="Label3D"/> nodes, and sets only what differs from what a label has, because the engine builds a label's mesh again on every change.</para>
/// <para>When to use: One for each <see cref="PlaceNameLayer"/>, on the main thread only.</para>
/// <para>Expected outcome: One visible label for each name that is shown, and hidden labels in a pool for the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PlaceNameLabels : IDisposable
{
    /// <summary>The shift, in the engine's doubled pixels, below which a label's offset is left as it is.</summary>
    /// <remarks>
    /// <para>Purpose: A name that stays put gets an offset that differs by rounding each time the camera moves. A quarter of a screen pixel is not seen.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: 0.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float OffsetTolerance = 0.5f;

    /// <summary>The terrain that holds the labels.</summary>
    /// <remarks>
    /// <para>Purpose: Labels are children of its columns.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The map's terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TerrainView _terrain;

    /// <summary>The fonts of the labels.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the font of a name's style.</para>
    /// <para>When to use: By <see cref="Style"/>.</para>
    /// <para>Expected outcome: The layer's fonts, shared with its measuring of text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly NameFonts _fonts;

    /// <summary>The labels in use, by name key.</summary>
    /// <remarks>
    /// <para>Purpose: A label is reused for the same name from update to update, so its text is not shaped again.</para>
    /// <para>When to use: By <see cref="Show"/> and <see cref="ReleaseExcept"/>.</para>
    /// <para>Expected outcome: One label for each name that is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<string, Label3D> _labels = new(StringComparer.Ordinal);

    /// <summary>The labels that are not in use.</summary>
    /// <remarks>
    /// <para>Purpose: A pool, so that labels are not made and freed as the camera moves.</para>
    /// <para>When to use: By <see cref="Show"/> and <see cref="Release"/>.</para>
    /// <para>Expected outcome: Hidden labels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Stack<Label3D> _spare = [];

    /// <summary>The size of one of the labels' pixels, in world units at one unit from the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a name's size on the screen right for the window's height.</para>
    /// <para>When to use: Set by <see cref="SetPixelSize"/>, given to each label by <see cref="Show"/>.</para>
    /// <para>Expected outcome: The size of the last result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private float _pixelSize;

    /// <summary>Makes an empty set of labels.</summary>
    /// <remarks>
    /// <para>Purpose: Labels are made when names are first shown.</para>
    /// <para>When to use: By <see cref="PlaceNameLayer"/>.</para>
    /// <para>Expected outcome: No label yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain whose columns hold the labels.</param>
    /// <param name="fonts">The fonts of the names.</param>
    public PlaceNameLabels(TerrainView terrain, NameFonts fonts)
    {
        _terrain = terrain;
        _fonts = fonts;
    }

    /// <summary>Tells whether a name already has a label.</summary>
    /// <remarks>
    /// <para>Purpose: Showing a name that has a label costs little, so only new labels count against the limit of a frame.</para>
    /// <para>When to use: By <see cref="PlaceNameLayer"/>, before <see cref="Show"/>.</para>
    /// <para>Expected outcome: True when the key is in use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The name's key.</param>
    public bool Has(string key) => _labels.ContainsKey(key);

    /// <summary>Sets the size of the labels' pixels for the window's height.</summary>
    /// <remarks>
    /// <para>Purpose: Every label that is shown after the call gets the new size, also the labels that a result shows in a later frame.</para>
    /// <para>When to use: By <see cref="PlaceNameLayer"/>, before it shows a result.</para>
    /// <para>Expected outcome: The size is remembered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pixelSize">The size from <see cref="NameTextSize.PixelSize"/>.</param>
    public void SetPixelSize(double pixelSize) => _pixelSize = (float)pixelSize;

    /// <summary>Shows a name at a place on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the name's label, or one from the pool, styles it, moves it to the terrain column and the place, and sets its offset on the screen.</para>
    /// <para>When to use: By <see cref="PlaceNameLayer"/>, for each name of a result.</para>
    /// <para>Expected outcome: A visible label for the name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    /// <param name="column">The terrain column that holds the place.</param>
    /// <param name="position">The place on the ground, in the column's space.</param>
    public void Show(DrawnPlaceName name, int column, Vector3 position)
    {
        Label3D label = LabelFor(name.Key);
        Style(label, name);
        if (label.PixelSize != _pixelSize)
        {
            label.PixelSize = _pixelSize;
        }

        Node3D parent = _terrain.ColumnAt(column);
        if (label.GetParent() != parent)
        {
            label.GetParent()?.RemoveChild(label);
            parent.AddChild(label);
        }

        label.Position = position;
        var offset = new Vector2((float)NameTextSize.Offset(name.X - name.OriginX), (float)NameTextSize.Offset(-(name.Y - name.OriginY)));
        if (label.Offset.DistanceTo(offset) > OffsetTolerance)
        {
            label.Offset = offset;
        }

        label.Visible = true;
    }

    /// <summary>Hides every label whose key is not among the given ones.</summary>
    /// <remarks>
    /// <para>Purpose: Names that are no longer drawn leave no label on the map.</para>
    /// <para>When to use: By <see cref="PlaceNameLayer"/>, once every name of a result is shown.</para>
    /// <para>Expected outcome: Only the labels of the kept keys stay in use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kept">The keys of the names that are shown.</param>
    public void ReleaseExcept(IReadOnlySet<string> kept) => Release([.. _labels.Keys.Where(key => !kept.Contains(key))]);

    /// <summary>Hides every label.</summary>
    /// <remarks>
    /// <para>Purpose: Names that are switched off leave no label on the map.</para>
    /// <para>When to use: By <see cref="PlaceNameLayer.SetShown"/>.</para>
    /// <para>Expected outcome: Every label is in the pool.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ReleaseAll() => Release([.. _labels.Keys]);

    /// <summary>Frees every label.</summary>
    /// <remarks>
    /// <para>Purpose: A map that is left must leave no labels behind.</para>
    /// <para>When to use: When the layer is disposed.</para>
    /// <para>Expected outcome: Every label, in use or in the pool, is queued to be freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        foreach (Label3D label in _labels.Values.Concat(_spare))
        {
            if (GodotObject.IsInstanceValid(label))
            {
                label.QueueFree();
            }
        }

        _labels.Clear();
        _spare.Clear();
    }

    /// <summary>Makes a color from a name's ink and an opacity.</summary>
    /// <remarks>
    /// <para>Purpose: The engine's colors are floats.</para>
    /// <para>When to use: By <see cref="Style"/>.</para>
    /// <para>Expected outcome: The color with the opacity as alpha.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="opacity">The opacity.</param>
    private static Color Rgba(RgbColor color, double opacity) => new(color.R / 255f, color.G / 255f, color.B / 255f, (float)opacity);

    /// <summary>Gives the label of a name, from the labels in use or the pool.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses labels.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A label that <see cref="_labels"/> holds under the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The name's key.</param>
    private Label3D LabelFor(string key)
    {
        if (!_labels.TryGetValue(key, out Label3D? label))
        {
            label = _spare.Count > 0 ? _spare.Pop() : MakeLabel();
            _labels[key] = label;
        }

        return label;
    }

    /// <summary>Makes a label with the settings that every name shares.</summary>
    /// <remarks>
    /// <para>Purpose: Fixed screen size, billboarded, no depth test, a linear filter with no mipmaps, and the priorities of the names and their halos.</para>
    /// <para>When to use: By <see cref="LabelFor"/>.</para>
    /// <para>Expected outcome: A hidden label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Label3D MakeLabel() => new()
    {
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
        FixedSize = true,
        NoDepthTest = true,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
        Shaded = false,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        RenderPriority = MapDrawOrder.Names,
        OutlineRenderPriority = MapDrawOrder.NameHalos,
        PixelSize = _pixelSize,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        Visible = false,
    };

    /// <summary>Sets the text, the font and the colors of a label.</summary>
    /// <remarks>
    /// <para>Purpose: Sets only what differs from what the label has, so that unchanged text is not shaped again.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A label that shows the name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    /// <param name="name">The name.</param>
    private void Style(Label3D label, DrawnPlaceName name)
    {
        if (!string.Equals(label.Text, name.Text, StringComparison.Ordinal))
        {
            label.Text = name.Text;
        }

        Font font = _fonts.Of(name.Style);
        if (label.Font != font)
        {
            label.Font = font;
        }

        int size = NameTextSize.FontSize(name.Style);
        if (label.FontSize != size)
        {
            label.FontSize = size;
        }

        int outline = NameTextSize.Outline(name.Style);
        if (label.OutlineSize != outline)
        {
            label.OutlineSize = outline;
        }

        PlaceNameInk ink = name.Ink;
        Color fill = Rgba(ink.Ink, name.Opacity);
        if (label.Modulate != fill)
        {
            label.Modulate = fill;
        }

        Color halo = Rgba(ink.Halo, name.Style.HaloOpacity(ink) * name.Opacity);
        if (label.OutlineModulate != halo)
        {
            label.OutlineModulate = halo;
        }
    }

    /// <summary>Hides labels and puts them back in the pool.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by <see cref="ReleaseExcept"/> and <see cref="ReleaseAll"/>.</para>
    /// <para>When to use: By those two.</para>
    /// <para>Expected outcome: The labels are invisible and in <see cref="_spare"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="keys">The keys of the labels to release.</param>
    private void Release(string[] keys)
    {
        foreach (string key in keys)
        {
            Label3D label = _labels[key];
            label.Visible = false;
            _labels.Remove(key);
            _spare.Push(label);
        }
    }
}
