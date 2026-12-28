using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The minimap: a small picture of the whole map and the camera's outline.</summary>
/// <remarks>
/// <para>Purpose: Shows where the camera is on the whole map. It takes no input except its collapse button. The picture is painted on the thread pool and the texture is made here on the main thread.</para>
/// <para>When to use: The match chrome adds one, gives it the map's surface, and calls <see cref="ShowBoard"/> when a view is shown.</para>
/// <para>Expected outcome: The panel sits in the top left under the bar, with its layer popup below it, and folds to its button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MinimapPanel : Control
{
    /// <summary>The gap to the window's edges and the console.</summary>
    private const float Gap = 12f;

    /// <summary>The height of the top bar, which the panel sits under.</summary>
    private const float TopInset = TopBar.BarHeight;

    /// <summary>The border and the navy inset around the picture, as the reference's 1 px border and 2 px of panel color.</summary>
    private const float Frame = 3f;

    /// <summary>The collapse button's size.</summary>
    private const float ButtonSize = 32f;

    /// <summary>The panel's width, as the reference's.</summary>
    private const float PanelWidth = 280f;

    /// <summary>The panel's height.</summary>
    private const float PanelHeight = 200f;

    /// <summary>The side of the panel when collapsed to its button, which is the button's.</summary>
    private const float CollapsedSide = ButtonSize;

    /// <summary>How long the slide takes, in seconds.</summary>
    private const float SlideSeconds = 0.15f;

    /// <summary>How far the panel has slid, from 0 open to 1 collapsed.</summary>
    private float _slide;

    /// <summary>The surface that the picture is painted from.</summary>
    private MapSurface? _surface;

    /// <summary>Gives the camera's footprint corners in world units.</summary>
    private Func<ImmutableArray<(double X, double Z)>>? _footprint;

    /// <summary>The picture's texture.</summary>
    private ImageTexture? _texture;

    /// <summary>The painting that runs, or null.</summary>
    private Task<MinimapImage>? _painting;

    /// <summary>The picture and the camera's outline, clipped inside the frame.</summary>
    private readonly Control _picture = new() { Name = "Overview", ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The collapse button.</summary>
    private readonly Button _toggle = new() { Name = "Collapse", FocusMode = FocusModeEnum.None, Flat = false, IconAlignment = HorizontalAlignment.Center };

    /// <summary>Whether the panel is folded.</summary>
    private bool _collapsed;

    /// <summary>The footprint drawn last, to redraw only when it moves.</summary>
    private ImmutableArray<(double X, double Z)> _drawnFootprint = [];

    /// <summary>The picture's size.</summary>
    private (int Width, int Height) _size;

    /// <summary>Joins the panel to a map.</summary>
    /// <remarks>
    /// <para>Purpose: The picture and the outline both follow the map's frame.</para>
    /// <para>When to use: Once, when the match's map has loaded.</para>
    /// <para>Expected outcome: An empty picture until the first board is painted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The map's surface.</param>
    /// <param name="footprint">Gives the camera's footprint.</param>
    public void Attach(MapSurface surface, Func<ImmutableArray<(double X, double Z)>> footprint)
    {
        _surface = surface;
        _footprint = footprint;
        _size = MinimapPainter.SizeOf(surface.Frame);
        Layout();
    }

    /// <summary>Starts the picture and the buttons.</summary>
    /// <remarks>
    /// <para>Purpose: The panel ignores the mouse except for its button.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A button with a chevron in the panel's corner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _paletteWatch = new Terrain.PaletteWatch("Minimap", Repaint);
        MouseFilter = MouseFilterEnum.Ignore;
        _picture.Draw += DrawPicture;
        AddChild(_picture);
        _toggle.CustomMinimumSize = new Vector2(ButtonSize, ButtonSize);
        _toggle.Size = new Vector2(ButtonSize, ButtonSize);
        _toggle.Icon = ChromeIcons.ChevronUp;
        _toggle.Pressed += () =>
        {
            _collapsed = !_collapsed;
            _toggle.Icon = _collapsed ? ChromeIcons.ChevronDown : ChromeIcons.ChevronUp;
            Dress(_toggle, MinimapCorners.CollapseButton(_collapsed));
        };
        Dress(_toggle, MinimapCorners.CollapseButton(_collapsed));
        Dress(_tabsToggle, MinimapCorners.LayerButton());
        _toggle.SetTip(() => ControlTips.Text(_collapsed ? ControlTipKind.MinimapExpand : ControlTipKind.MinimapCollapse));
        AddChild(_toggle);
        _tabsToggle.CustomMinimumSize = new Vector2(ButtonSize, ButtonSize);
        _tabsToggle.Size = new Vector2(ButtonSize, ButtonSize);
        _tabsToggle.Pressed += () => _modes?.SetRowShown(_modes?.RowShown != true);
        _tabsToggle.SetTip(() => ControlTips.Text(_modes?.RowShown == true ? ControlTipKind.MapModeTabsHide : ControlTipKind.MapModeTabsShow));
        AddChild(_tabsToggle);
        AddChild(_legend);
        AddToGroup(MapCovers.Group);
        _legend.AddToGroup(MapCovers.Group);
        Sync();
    }

    /// <summary>Joins the panel to the tabs' model.</summary>
    /// <remarks>
    /// <para>Purpose: The row, the toggle and the legend show what the model says, and the model outlasts the panel.</para>
    /// <para>When to use: Once, before the panel is shown.</para>
    /// <para>Expected outcome: The panel follows the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MinimapTabs Modes
    {
        set
        {
            _modes = value;
            _row = new MinimapTabRow(value, PanelWidth);
            _row.AddToGroup(MapCovers.Group);
            AddChild(_row);
            value.Changed += Sync;
            Sync();
        }
    }

    /// <summary>Stops listening to the model.</summary>
    /// <remarks>
    /// <para>Purpose: The model outlives the panel, so a panel that has left the tree must not keep a handler on it.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: No handler stays on the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _paletteWatch?.Dispose();
        _paletteWatch = null;
        if (_modes is not null)
        {
            _modes.Changed -= Sync;
        }
    }

    /// <summary>Shows the row, the toggle and the legend as the model says.</summary>
    /// <remarks>
    /// <para>Purpose: The row is a popup 6 px under the panel, the toggle's chevron follows the row, and the legend shows beside the panel only while it is open, the row shows and the panel is not folded.</para>
    /// <para>When to use: When the model changes and when the panel is laid out.</para>
    /// <para>Expected outcome: The row and the legend are current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Sync()
    {
        bool shown = _modes?.RowShown == true;
        _tabsToggle.Icon = shown ? ChromeIcons.ChevronUp : ChromeIcons.ChevronDown;
        if (_row is not null)
        {
            _row.Refresh();
            _row.Visible = shown && _slide < 1f;
        }

        Layout();
        PlaceLegend();
        Redraw();
    }

    /// <summary>Whether the open legend stands beside the panel and not under it.</summary>
    private bool _legendBeside;

    /// <summary>Gives the right edge of the chrome that the message panels keep clear of.</summary>
    /// <remarks>
    /// <para>Purpose: The reference starts the free space for the chat panel and the message window past the legend while it is open beside the panel, and past the panel otherwise.</para>
    /// <para>When to use: Each frame by the chat panel's placement.</para>
    /// <para>Expected outcome: The legend's right edge while it is open and beside the panel, the panel's right edge otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float ObstacleRight => _legend.Visible && _legendBeside ? _legend.Position.X + _legend.GetCombinedMinimumSize().X : Position.X + Size.X;

    /// <summary>The bottom edge of the panel, or of its layer popup while that shows.</summary>
    private float Bottom => Position.Y + (_row is { Visible: true } row ? row.Position.Y + row.Size.Y : Size.Y);

    /// <summary>Draws the frame and the picture again.</summary>
    private void Redraw()
    {
        QueueRedraw();
        _picture.QueueRedraw();
    }

    /// <summary>Gives a button the panel's look, rounded on the corners that are also the panel's.</summary>
    /// <remarks>
    /// <para>Purpose: The buttons are dark, with a 1 px border that lies on the panel's own.</para>
    /// <para>When to use: When the button is made and when its corners change.</para>
    /// <para>Expected outcome: A box for each state, and icons in the text color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    /// <param name="corners">The rounded corners.</param>
    private static void Dress(Button button, PanelCorners corners)
    {
        var none = PanelMargins.All(0f);
        button.AddThemeStyleboxOverride("normal", ChromeTheme.PanelBox(none, corners: corners));
        button.AddThemeStyleboxOverride("hover", ChromeTheme.PanelBox(none, background: ChromeColors.Raised, corners: corners));
        button.AddThemeStyleboxOverride("pressed", ChromeTheme.PanelBox(none, background: ChromeColors.Divider, corners: corners));
        StyleBoxFlat focus = ChromeTheme.PanelBox(none, border: ChromeColors.Accent, corners: corners);
        focus.DrawCenter = false;
        button.AddThemeStyleboxOverride("focus", focus);
        foreach (string state in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color" })
        {
            button.AddThemeColorOverride(state, ChromeTheme.ToColor(ChromeColors.Text));
        }
    }

    /// <summary>Places the legend and shows it while it is open.</summary>
    /// <remarks>
    /// <para>Purpose: It opens 6 px to the right of the panel, level with the panel's top, or under the panel and its popup on a narrow map.</para>
    /// <para>When to use: When the model changes, the panel slides or the window changes size.</para>
    /// <para>Expected outcome: The legend is where the reference puts it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void PlaceLegend()
    {
        bool open = _modes is { RowShown: true, LegendOpen: true } && _slide <= 0f;
        _legend.Visible = open;
        if (!open)
        {
            return;
        }

        float mapRight = MapRight?.Invoke() ?? GetViewportRect().Size.X;
        (double left, double top, bool beside) = LegendPlacement.Of(mapRight, Position.X + Size.X, Bottom - TopInset, _legend.GetCombinedMinimumSize().X);
        _legendBeside = beside;
        _legend.Position = new Vector2((float)left, TopInset + (float)top);
    }

    /// <summary>Listens for palette changes.</summary>
    private Terrain.PaletteWatch? _paletteWatch;

    /// <summary>Paints the picture again after a palette change.</summary>
    /// <remarks>
    /// <para>Purpose: The picture holds the palette's ground and sea colors.</para>
    /// <para>When to use: On the main thread, after the palette changed.</para>
    /// <para>Expected outcome: The old picture stays until the new one is ready. Nothing happens before the first painting or while one runs, which already reads the new palette when it started after the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Repaint()
    {
        if (_surface is null || _texture is null || _painting is not null)
        {
            return;
        }

        MapSurface surface = _surface;
        _painting = Task.Run(() => MinimapPainter.Paint(surface));
    }

    /// <summary>Paints the neutral base-map picture once.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's minimap is the same base map for every view and shows no territory, fog or units, so the picture is painted on the thread pool the first time a view is shown and never again.</para>
    /// <para>When to use: When a view is shown for good. Later calls do nothing.</para>
    /// <para>Expected outcome: The picture appears a moment later.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ShowBoard()
    {
        if (_surface is null || _painting is not null || _texture is not null)
        {
            return;
        }

        MapSurface surface = _surface;
        _painting = Task.Run(() => MinimapPainter.Paint(surface));
        QueueRedraw();
    }

    /// <summary>Takes a finished painting and keeps the outline current.</summary>
    /// <remarks>
    /// <para>Purpose: The texture is made on the main thread from the bytes of the painting.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The panel sits where it belongs and redraws when something changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_painting is { IsCompleted: true } done)
        {
            _painting = null;
            if (done.IsCompletedSuccessfully)
            {
                MinimapImage image = done.Result;
                _texture = ImageTexture.CreateFromImage(Image.CreateFromData(image.Width, image.Height, false, Image.Format.Rgba8, image.Rgba));
                Redraw();
            }
            else
            {
                GameLog.Error(TaskFaults.CauseOf(done, "The minimap painting failed"), "The minimap could not be painted");
            }
        }

        float target = _collapsed ? 1f : 0f;
        if (_slide != target)
        {
            _slide = Mathf.MoveToward(_slide, target, MotionSetting.Reduced ? 1f : (float)delta / SlideSeconds);
            Layout();
            Sync();
        }

        if (_footprint is not null && _slide < 1f)
        {
            ImmutableArray<(double X, double Z)> corners = _footprint();
            if (_drawnFootprint.IsDefaultOrEmpty || !corners.SequenceEqual(_drawnFootprint))
            {
                _drawnFootprint = corners;
                Redraw();
            }
        }
    }

    /// <summary>Draws the frame.</summary>
    /// <remarks>
    /// <para>Purpose: The rounded panel behind the picture, which is its own control so that the outline is clipped inside the frame.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The panel's box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        if (_surface is not null)
        {
            DrawStyleBox(ChromeTheme.PanelBox(), new Rect2(Vector2.Zero, Size));
        }
    }

    /// <summary>Draws the picture and the camera's outline.</summary>
    /// <remarks>
    /// <para>Purpose: The picture sits inside the frame, far enough in that its square corners stay within the rounded ones. The outline is drawn once more a map width to each side where the global map wraps.</para>
    /// <para>When to use: When the picture control is drawn.</para>
    /// <para>Expected outcome: Nothing while the panel is folded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void DrawPicture()
    {
        if (_surface is null || _slide >= 1f)
        {
            return;
        }

        var picture = new Rect2(Vector2.Zero, new Vector2(PanelWidth - (2f * Frame), PanelHeight - (2f * Frame)));
        _picture.DrawRect(picture, ChromeTheme.ToColor(TerrainPalette.UnexploredSea));
        Vector2 origin = PictureOrigin();
        if (_texture is not null)
        {
            _picture.DrawTextureRect(_texture, new Rect2(origin, new Vector2(_size.Width, _size.Height) * _fit), false);
        }

        DrawFootprint(origin);
    }

    /// <summary>The tabs' model, or null before the panel is joined to a match.</summary>
    private MinimapTabs? _modes;

    /// <summary>The row of tabs.</summary>
    private MinimapTabRow? _row;

    /// <summary>The terrain legend.</summary>
    private readonly LegendPanel _legend = new();

    /// <summary>The button on the overview's lower-left corner that shows and hides the row.</summary>
    private readonly Button _tabsToggle = new() { Name = "ShowModes", FocusMode = FocusModeEnum.None, Flat = false, IconAlignment = HorizontalAlignment.Center };

    /// <summary>Gives the right edge of the map, which is the left edge of the console.</summary>
    /// <remarks>
    /// <para>Purpose: The legend opens beside the panel only when it fits on the map.</para>
    /// <para>When to use: Set once by the chrome.</para>
    /// <para>Expected outcome: Read when the legend is placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<float>? MapRight { get; set; }

    /// <summary>The scale that fits the picture inside the panel.</summary>
    private float _fit = 1f;

    /// <summary>Gives the top left of the map inside the picture control.</summary>
    /// <remarks>
    /// <para>Purpose: The picture is centered with 2 px of panel color around it.</para>
    /// <para>When to use: When drawing.</para>
    /// <para>Expected outcome: A point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Vector2 PictureOrigin()
    {
        _fit = Math.Min((PanelWidth - (2f * Frame)) / Math.Max(1, _size.Width), (PanelHeight - (2f * Frame)) / Math.Max(1, _size.Height));
        return new Vector2((PanelWidth - (_size.Width * _fit)) / 2f, (PanelHeight - (_size.Height * _fit)) / 2f) - new Vector2(Frame, Frame);
    }

    /// <summary>Draws the outline of what the camera shows.</summary>
    /// <remarks>
    /// <para>Purpose: On a map that goes around the world the outline can cross the picture's edge, so it is drawn once on each side too and the panel clips the rest. It is left out while the view covers nearly the whole map.</para>
    /// <para>When to use: After the picture, while the panel is open.</para>
    /// <para>Expected outcome: A closed line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The top left of the picture inside the panel.</param>
    private void DrawFootprint(Vector2 origin)
    {
        if (_footprint is null || _surface is null)
        {
            return;
        }

        SurfaceFrame frame = _surface.Frame;
        ImmutableArray<(double X, double Z)> corners = _footprint();
        double shift = frame.Wraps ? Math.Round(corners.Average(corner => corner.X) / frame.WorldWidth) * frame.WorldWidth : 0.0;
        var points = new Vector2[corners.Length + 1];
        var pixels = new (double X, double Y)[corners.Length];
        for (int index = 0; index <= corners.Length; index++)
        {
            (double x, double z) = corners[index % corners.Length];
            (double px, double py) = MinimapPainter.ToPixel(frame, x - shift, z, _size.Width, _size.Height);
            points[index] = origin + (new Vector2((float)px, (float)py) * _fit);
            if (index < corners.Length)
            {
                pixels[index] = (px, py);
            }
        }

        // As in the reference, there is no outline while the view covers nearly the whole map.
        if (MinimapOutline.CoversWholeMap(pixels, _size.Width, _size.Height))
        {
            return;
        }

        float wrap = _size.Width * _fit;
        foreach (float offset in frame.Wraps ? new[] { -wrap, 0f, wrap } : new[] { 0f })
        {
            var moved = new Vector2[points.Length];
            for (int index = 0; index < points.Length; index++)
            {
                moved[index] = points[index] + new Vector2(offset, 0f);
            }

            _picture.DrawPolyline(moved, ChromeTheme.ToColor(ChromeColors.Border), 2f);
        }
    }

    /// <summary>Sizes the panel and puts it in the top left.</summary>
    /// <remarks>
    /// <para>Purpose: The panel keeps 12 px from the window's left edge and from the top bar. Folded, only the button remains.</para>
    /// <para>When to use: When the panel is joined to a map and while it slides.</para>
    /// <para>Expected outcome: The panel, the picture, the buttons and the popup are in place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Layout()
    {
        float eased = 1f - ((1f - _slide) * (1f - _slide));
        float width = PanelWidth + ((CollapsedSide - PanelWidth) * eased);
        float height = PanelHeight + ((CollapsedSide - PanelHeight) * eased);
        Size = new Vector2(width, height);
        Position = new Vector2(Gap, TopInset + Gap);
        _picture.Position = new Vector2(Frame, Frame);
        _picture.Size = new Vector2(Math.Max(0f, width - (2f * Frame)), Math.Max(0f, height - (2f * Frame)));
        _toggle.Position = Vector2.Zero;
        _tabsToggle.Position = new Vector2(0f, PanelHeight - ButtonSize);
        _tabsToggle.Visible = _slide < 1f;
        if (_row is not null)
        {
            _row.Position = new Vector2(0f, height + (float)MinimapCorners.PopupGap);
            _row.Size = new Vector2(width, MinimapTabRow.PopupHeight);
        }
    }
}
