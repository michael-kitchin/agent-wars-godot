using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Writes the hex codes, production labels and status icons on the map.</summary>
/// <remarks>
/// <para>Purpose: Draws what <see cref="HexOverlays"/> lists for the hexes that the camera sees, as text and pictures that keep their size on the screen, as the reference's canvas text does. A pool of nodes serves every view, so the global map never gets a node for each hex. Everything is drawn above the ground, the grid and the place names and below the coins, the order lines and the playback (<see cref="MapDrawOrder"/>), and the screen boxes of what it draws go to <see cref="Reserved"/> so that place names keep clear of them.</para>
/// <para>When to use: The match map adds one, gives it the overlays with <see cref="SetOverlays"/>, and calls <see cref="Update"/> every frame. It lays the nodes out again only when the camera, the overlays or the relief change.</para>
/// <para>Expected outcome: Each visible hex shows its code, its label and its icons. A hex that is too small on the screen to hold them shows nothing, and a code under the size that the reference skips is not drawn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class InspectionLayer : Node3D, IGroundLayer
{
    /// <summary>The height of a label above the ground, in world units.</summary>
    public const double LabelLift = 0.5;

    /// <summary>The smallest hex, in pixels across its flats, that shows a label or an icon.</summary>
    public const double MinSpanPx = 30.0;

    /// <summary>The code's raw size as a part of the hex's span.</summary>
    private const double CodeSpanFraction = 0.165;

    /// <summary>The raw size, in pixels, under which a code is not drawn.</summary>
    private const double CodeSkipPx = 8.0;

    /// <summary>The smallest raw code size that is drawn, in pixels.</summary>
    private const double CodeMinPx = 14.0;

    /// <summary>The largest raw code size, in pixels.</summary>
    private const double CodeMaxPx = 23.0;

    /// <summary>The part of the raw code size that is drawn.</summary>
    private const double CodeShare = 0.75;

    /// <summary>The font size that the labels are made at, in pixels. They are scaled to their size on the screen.</summary>
    private const int FontPx = 24;

    /// <summary>The white edge of a label, in font pixels. The reference strokes its labels 1.25 px wide on a 10 to 11 px font, so its edge outside the glyph is about a twentieth of the text's height, and a thicker edge washes the black fill out to grey on snow.</summary>
    private const int OutlineFontPx = 2;

    /// <summary>The most nodes of each kind in the pool.</summary>
    private const int PoolLimit = 2500;

    /// <summary>The most nodes made in one layout.</summary>
    /// <remarks>
    /// <para>Purpose: Making a label costs about a millisecond, so a view with hundreds of new labels was a frame of over 100 ms. The rest are made in the next frames.</para>
    /// <para>When to use: By <see cref="SetLabel"/> and <see cref="SetIcon"/>.</para>
    /// <para>Expected outcome: 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int NewNodesPerFrame = 30;

    /// <summary>The width of the hammer glyph as a share of the label's size.</summary>
    private const double GlyphShare = 1.1;

    /// <summary>The bold face of the labels of hexes that the viewer holds: a light bold, so the hammer glyph keeps its shape at the larger size.</summary>
    private static readonly FontVariation BoldFont = new() { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.35f };

    /// <summary>The terrain, whose columns place the hexes.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The pooled text nodes.</summary>
    private readonly List<Label3D> _labels = [];

    /// <summary>The hexes whose production label a build marker replaces.</summary>
    private HashSet<HexCell> _covered = [];

    /// <summary>The pooled picture nodes.</summary>
    private readonly List<Sprite3D> _icons = [];

    /// <summary>The screen boxes of what this layout draws.</summary>
    /// <remarks>
    /// <para>Purpose: Place names keep clear of the hex codes, the labels and the icons.</para>
    /// <para>When to use: Filled by <see cref="SetLabel"/> and <see cref="SetIcon"/>, and handed on at the end of <see cref="Update"/>.</para>
    /// <para>Expected outcome: One box for each label and icon on show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<PlaceNameBox> _boxes = [];

    /// <summary>The boxes handed on last.</summary>
    private PlaceNameBox[] _sentBoxes = [];

    /// <summary>The size of each text at the font size the labels are made at, by text and face.</summary>
    private readonly Dictionary<(string Text, bool Bold), Vector2> _textSizes = [];

    /// <summary>The camera of the layout in progress.</summary>
    private Camera3D? _camera;

    /// <summary>The new nodes this layout may still make.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="NewNodesPerFrame"/>.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Set at the start of each layout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _newNodes;

    /// <summary>The node of each label.</summary>
    /// <remarks>
    /// <para>Purpose: A label keeps its node while the camera moves, so its text is shaped once and not on every frame. Handing out nodes in the order the hexes are met made each node change its text all the time, and cost over 100 ms a frame with the production layer on.</para>
    /// <para>When to use: By <see cref="SlotFor"/>.</para>
    /// <para>Expected outcome: Empty until a layout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<int, int> _labelSlots = [];

    /// <summary>The node of each icon.</summary>
    /// <remarks>
    /// <para>Purpose: The same, for the icons.</para>
    /// <para>When to use: By <see cref="SlotFor"/>.</para>
    /// <para>Expected outcome: Empty until a layout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<int, int> _iconSlots = [];

    /// <summary>The label nodes this layout uses.</summary>
    /// <remarks>
    /// <para>Purpose: Nodes that it does not use are hidden.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Empty between layouts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<int> _labelsUsed = [];

    /// <summary>The icon nodes this layout uses.</summary>
    /// <remarks>
    /// <para>Purpose: Nodes that it does not use are hidden.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Empty between layouts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<int> _iconsUsed = [];

    /// <summary>The overlays and where their hexes are.</summary>
    private ImmutableArray<Spot> _spots = [];

    /// <summary>The drawn span of each spot's hex, or NaN before it is measured.</summary>
    private double[] _spans = [];

    /// <summary>The number of changes to the overlays and the relief so far.</summary>
    private int _version;

    /// <summary>What the nodes were last laid out for.</summary>
    private (CameraPose Pose, Vector2 Window, int Version) _last;

    /// <summary>Whether the nodes were laid out at least once.</summary>
    private bool _laid;

    /// <summary>One overlay and where its hex stands.</summary>
    /// <param name="Overlay">The overlay.</param>
    /// <param name="X">The hex's world X.</param>
    /// <param name="Z">The hex's world Z.</param>
    /// <param name="Column">The terrain column that carries the hex.</param>
    private readonly record struct Spot(HexOverlay Overlay, double X, double Z, int Column);

    /// <summary>The camera facts that every node of one layout shares.</summary>
    /// <param name="Position">The camera's place.</param>
    /// <param name="Forward">The way the camera looks.</param>
    /// <param name="Up">The camera's up.</param>
    /// <param name="Right">The camera's right.</param>
    /// <param name="WorldPerPixel">The world size that one pixel covers at a distance of one.</param>
    private readonly record struct View(Vector3 Position, Vector3 Forward, Vector3 Up, Vector3 Right, double WorldPerPixel);

    /// <summary>Joins the layer to a terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the columns and the ground for positions.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: An empty layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    public InspectionLayer(TerrainView terrain) => _terrain = terrain;

    /// <summary>Takes the screen boxes of everything the layer draws.</summary>
    /// <remarks>
    /// <para>Purpose: The match map gives them to the place names, which keep clear of them.</para>
    /// <para>When to use: Set once, by the match map.</para>
    /// <para>Expected outcome: Called after a layout whose boxes differ from the last ones, in screen pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Action<IReadOnlyList<PlaceNameBox>>? Reserved { get; set; }

    /// <summary>Takes the overlays to draw.</summary>
    /// <remarks>
    /// <para>Purpose: Finds each hex's place once, so a camera move only filters them.</para>
    /// <para>When to use: When a view arrives or the layers change.</para>
    /// <para>Expected outcome: The next <see cref="Update"/> lays the nodes out again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="overlays">The overlays.</param>
    public void SetOverlays(ImmutableArray<HexOverlay> overlays)
    {
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        _spots =
        [
            .. overlays.Select(overlay =>
            {
                WorldPoint at = frame.WorldAt(HexGrid.Center(overlay.Cell));
                return new Spot(overlay, at.X, at.Z, TerrainColumns.IndexOf(frame, at.X));
            }),
        ];
        _spans = [.. Enumerable.Repeat(double.NaN, _spots.Length)];
        _labelSlots.Clear();
        _iconSlots.Clear();
        _version++;
    }

    /// <summary>Lays the nodes out again after a change of relief.</summary>
    /// <remarks>
    /// <para>Purpose: Heights follow the relief.</para>
    /// <para>When to use: Called by the scene on every relief change.</para>
    /// <para>Expected outcome: The next <see cref="Update"/> uses the new heights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground.</param>
    public void Refresh(DrawnGround ground) => _version++;

    /// <summary>Sets the hexes whose production text a build marker replaces.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws no text under a marker.</para>
    /// <para>When to use: When the markers change.</para>
    /// <para>Expected outcome: Those hexes show no production label, and the layer lays out again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes with a marker.</param>
    public void SetCoveredLabels(IReadOnlySet<HexCell> cells)
    {
        if (_covered.SetEquals(cells))
        {
            return;
        }

        _covered = [.. cells];
        _version++;
    }

    /// <summary>Lays the nodes out for the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each hex that the camera sees a node for each thing it shows, and hides the rest.</para>
    /// <para>When to use: Each frame. It returns at once when nothing has changed.</para>
    /// <para>Expected outcome: The visible hexes show their text and icons at a fixed size on the screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="camera">The camera.</param>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The window's width divided by its height.</param>
    public void Update(Camera3D camera, CameraPose pose, double aspect)
    {
        Vector2 window = camera.GetViewport().GetVisibleRect().Size;
        if (_laid && _last == (pose, window, _version))
        {
            return;
        }

        _last = (pose, window, _version);
        _laid = true;
        Transform3D transform = camera.GlobalTransform;
        var view = new View(transform.Origin, -transform.Basis.Z, transform.Basis.Y, transform.Basis.X, 2.0 * Math.Tan(Mathf.DegToRad(camera.Fov) / 2.0) / Math.Max(1.0, window.Y));
        _newNodes = NewNodesPerFrame;
        _labelsUsed.Clear();
        _iconsUsed.Clear();
        _boxes.Clear();
        _camera = camera;
        ImmutableArray<(double X, double Z)> corners = CameraFootprint.Corners(pose, aspect);
        double margin = pose.Distance * 0.1;
        (double minX, double maxX) = (corners.Min(corner => corner.X) - margin, corners.Max(corner => corner.X) + margin);
        (double minZ, double maxZ) = (corners.Min(corner => corner.Z) - margin, corners.Max(corner => corner.Z) + margin);
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        for (int index = 0; index < _spots.Length; index++)
        {
            Spot spot = _spots[index];
            double shifted = spot.X + _terrain.ColumnAt(spot.Column).Position.X;
            if (shifted < minX || shifted > maxX || spot.Z < minZ || spot.Z > maxZ)
            {
                continue;
            }

            if (double.IsNaN(_spans[index]))
            {
                _spans[index] = HexSpan.Of(frame, spot.Overlay.Cell).Span;
            }

            Vector3 at = _terrain.ColumnAt(spot.Column).ToGlobal(new Vector3((float)spot.X, (float)(_terrain.Ground!.HeightAt(spot.X, spot.Z) + LabelLift), (float)spot.Z));
            Place(view, index, at, _spans[index]);
        }

        Park(_labels, _labelsUsed);
        Park(_icons, _iconsUsed);
        _camera = null;
        if (!_boxes.SequenceEqual(_sentBoxes))
        {
            _sentBoxes = [.. _boxes];
            Reserved?.Invoke(_sentBoxes);
        }
    }

    /// <summary>Notes the screen box of a label or an icon.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="_boxes"/>.</para>
    /// <para>When to use: By <see cref="SetLabel"/> and <see cref="SetIcon"/>, for a node on show.</para>
    /// <para>Expected outcome: A box centered on the node's place on the screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="at">The node's center in the world.</param>
    /// <param name="size">The node's size on the screen, in pixels.</param>
    private void Reserve(Vector3 at, Vector2 size)
    {
        if (_camera is null || _camera.IsPositionBehind(at))
        {
            return;
        }

        Vector2 center = _camera.UnprojectPosition(at);
        _boxes.Add(new PlaceNameBox(center.X, center.Y, size.X, size.Y));
    }

    /// <summary>Gives one hex its text and icons.</summary>
    /// <remarks>
    /// <para>Purpose: Sizes everything from the hex's size on the screen, and puts the band of icons above the center and a lowered label below it.</para>
    /// <para>When to use: By <see cref="Update"/> for each hex in view.</para>
    /// <para>Expected outcome: Nodes of the pools are set for the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The camera facts.</param>
    /// <param name="overlay">The hex's overlay.</param>
    /// <param name="at">The hex's center in the world.</param>
    /// <param name="span">The hex's span in world units.</param>
    /// <param name="labels">The text nodes used so far.</param>
    /// <param name="icons">The picture nodes used so far.</param>
    private void Place(View view, int index, Vector3 at, double span)
    {
        HexOverlay overlay = _spots[index].Overlay;
        double depth = (at - view.Position).Dot(view.Forward);
        if (depth <= 0.0)
        {
            return;
        }

        double perPixel = view.WorldPerPixel * depth;
        double spanPx = span / perPixel;
        if (spanPx < MinSpanPx)
        {
            return;
        }

        float band = (float)(span * HexOverlay.BandOffset);
        if (overlay.Code is { } code && spanPx * CodeSpanFraction >= CodeSkipPx)
        {
            double px = Math.Clamp(spanPx * CodeSpanFraction, CodeMinPx, CodeMaxPx) * CodeShare;
            SetLabel(SlotFor(_labelSlots, _labelsUsed, index * 4), code, px, false, at, view);
        }

        if (overlay.Label is { } label && !_covered.Contains(overlay.Cell))
        {
            Vector3 place = label.Lowered ? at - (view.Up * band) : at;
            if (label.Text.StartsWith(ProductionLabels.Sign, StringComparison.Ordinal))
            {
                // The hammer is its own glyph in its own colors beside the black number, as on a build marker, because drawn black with an edge it fills in.
                string number = label.Text[ProductionLabels.Sign.Length..];
                double numberPx = TextSize(number, label.Bold, label.Bold ? BoldFont : null).X * (overlay.LabelPx / FontPx);
                double glyphPx = overlay.LabelPx * GlyphShare;
                double left = -(glyphPx + numberPx) / 2.0;
                SetGlyph(SlotFor(_labelSlots, _labelsUsed, (index * 4) + 2), overlay.LabelPx, place + (view.Right * (float)((left + (glyphPx / 2.0)) * perPixel)), view);
                SetLabel(SlotFor(_labelSlots, _labelsUsed, (index * 4) + 1), number, overlay.LabelPx, label.Bold, place + (view.Right * (float)((left + glyphPx + (numberPx / 2.0)) * perPixel)), view);
            }
            else
            {
                SetLabel(SlotFor(_labelSlots, _labelsUsed, (index * 4) + 1), label.Text, overlay.LabelPx, label.Bold, place, view);
            }
        }

        ImmutableArray<double> centers = overlay.IconCenters();
        for (int icon = 0; icon < overlay.Icons.Length; icon++)
        {
            SetIcon(SlotFor(_iconSlots, _iconsUsed, (index * 16) + icon), overlay.Icons[icon], overlay.IconPx, at + (view.Up * band) + (view.Right * (float)(centers[icon] * perPixel)), view);
        }
    }

    /// <summary>Sets one text node of the pool.</summary>
    /// <remarks>
    /// <para>Purpose: Black text with a white edge, as the reference strokes its labels.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: The node shows the text at the given size on the screen. A full pool leaves the text out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="slot">The node's place in the pool.</param>
    /// <param name="text">The text.</param>
    /// <param name="px">The text's height on the screen, in pixels.</param>
    /// <param name="bold">Whether the text is bold.</param>
    /// <param name="at">Where the text is centered.</param>
    /// <param name="view">The camera facts.</param>
    private void SetLabel(int slot, string text, double px, bool bold, Vector3 at, View view)
    {
        if (slot >= PoolLimit)
        {
            return;
        }

        while (_labels.Count <= slot)
        {
            if (_newNodes-- <= 0)
            {
                _laid = false;
                return;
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
            AddChild(made);
            _labels.Add(made);
        }

        Label3D node = _labels[slot];
        if (!string.Equals(node.Text, text, StringComparison.Ordinal))
        {
            node.Text = text;
        }

        Font? face = bold ? BoldFont : null;
        if (node.Font != face)
        {
            node.Font = face;
        }

        // A node may have drawn a hammer glyph before, so it takes the black text and its edge back.
        if (node.Modulate != Colors.Black)
        {
            node.Modulate = Colors.Black;
        }

        if (node.OutlineSize != OutlineFontPx)
        {
            node.OutlineSize = OutlineFontPx;
        }

        float size = (float)(px / FontPx * view.WorldPerPixel);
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

        Reserve(at, TextSize(text, bold, face) * (float)(px / FontPx));
    }

    /// <summary>Sets one text node of the pool to the production label's hammer.</summary>
    /// <remarks>
    /// <para>Purpose: The hammer keeps the colors of the interface's font, as on a build marker, and has no edge, so its shape stays clear beside the number.</para>
    /// <para>When to use: By <see cref="Place"/>, for a production label.</para>
    /// <para>Expected outcome: The node shows the hammer at the label's size, or nothing when the pool has no node for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="slot">The node number.</param>
    /// <param name="px">The label's size in screen pixels.</param>
    /// <param name="at">Where the glyph's middle stands.</param>
    /// <param name="view">The camera's view.</param>
    private void SetGlyph(int slot, double px, Vector3 at, View view)
    {
        SetLabel(slot, ProductionLabels.Sign, px, false, at, view);
        if (slot >= _labels.Count)
        {
            return;
        }

        Label3D node = _labels[slot];
        node.Font = ChromeTheme.Bold;
        node.Modulate = Colors.White;
        node.OutlineSize = 0;
    }

    /// <summary>Gives the size of a text at the font size the labels are made at.</summary>
    /// <remarks>
    /// <para>Purpose: The boxes that place names keep clear of. Each text is measured once.</para>
    /// <para>When to use: By <see cref="SetLabel"/>.</para>
    /// <para>Expected outcome: The text's width and line height, with its edge, in font pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="bold">Whether it is bold.</param>
    /// <param name="face">The face, or null for the fallback font.</param>
    private Vector2 TextSize(string text, bool bold, Font? face)
    {
        if (!_textSizes.TryGetValue((text, bold), out Vector2 size))
        {
            size = (face ?? ThemeDB.FallbackFont).GetStringSize(text, HorizontalAlignment.Left, -1f, FontPx) + new Vector2(OutlineFontPx * 2, OutlineFontPx * 2);
            _textSizes[(text, bold)] = size;
        }

        return size;
    }

    /// <summary>Sets one picture node of the pool.</summary>
    /// <remarks>
    /// <para>Purpose: A status icon, drawn to fit a square of the given side on the screen.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: The node shows the icon. A full pool or a missing picture leaves it out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="slot">The node's place in the pool.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="px">The side of the square, in pixels.</param>
    /// <param name="at">Where the icon is centered.</param>
    /// <param name="view">The camera facts.</param>
    private void SetIcon(int slot, TipIcon icon, double px, Vector3 at, View view)
    {
        Texture2D? texture = TipPictures.Of(icon);
        if (slot >= PoolLimit || texture is null)
        {
            return;
        }

        while (_icons.Count <= slot)
        {
            if (_newNodes-- <= 0)
            {
                _laid = false;
                return;
            }

            var made = new Sprite3D
            {
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FixedSize = true,
                NoDepthTest = true,
                RenderPriority = MapDrawOrder.InspectionLabels,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            };
            AddChild(made);
            _icons.Add(made);
        }

        Sprite3D node = _icons[slot];
        if (node.Texture != texture)
        {
            node.Texture = texture;
        }

        float size = (float)(px / Math.Max(texture.GetWidth(), texture.GetHeight()) * view.WorldPerPixel);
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

        Reserve(at, new Vector2((float)px, (float)px));
    }

    /// <summary>Finds the node that a label or an icon keeps.</summary>
    /// <remarks>
    /// <para>Purpose: The same label or icon gets the same node on every layout, so its text or texture does not change while the camera moves. When all nodes are taken, one that this layout does not use is given over.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: A node number, or the pool limit when none is free, which draws nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="slots">The nodes handed out so far, by key.</param>
    /// <param name="used">The nodes this layout uses.</param>
    /// <param name="key">The label or icon, as its hex and its part.</param>
    /// <returns>The node number.</returns>
    private static int SlotFor(Dictionary<int, int> slots, HashSet<int> used, int key)
    {
        if (slots.TryGetValue(key, out int slot))
        {
            used.Add(slot);
            return slot;
        }

        if (slots.Count < PoolLimit)
        {
            slot = slots.Count;
        }
        else
        {
            KeyValuePair<int, int> free = slots.FirstOrDefault(pair => !used.Contains(pair.Value), new KeyValuePair<int, int>(-1, PoolLimit));
            if (free.Key < 0)
            {
                return PoolLimit;
            }

            slots.Remove(free.Key);
            slot = free.Value;
        }

        slots[key] = slot;
        used.Add(slot);
        return slot;
    }

    /// <summary>Hides the nodes of a pool that this layout does not use.</summary>
    /// <remarks>
    /// <para>Purpose: Nodes of earlier layouts must not stay on the screen.</para>
    /// <para>When to use: At the end of <see cref="Update"/>.</para>
    /// <para>Expected outcome: Every node that is not in the used set is hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The node type.</typeparam>
    /// <param name="pool">The pool.</param>
    /// <param name="used">The nodes used.</param>
    private static void Park<T>(List<T> pool, HashSet<int> used)
        where T : Node3D
    {
        for (int index = 0; index < pool.Count; index++)
        {
            if (pool[index].Visible && !used.Contains(index))
            {
                pool[index].Visible = false;
            }
        }
    }
}
