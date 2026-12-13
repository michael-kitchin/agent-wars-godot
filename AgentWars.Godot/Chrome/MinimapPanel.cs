using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The minimap: a small picture of the whole map with a dot for each visible stack and the camera's outline.</summary>
/// <remarks>
/// <para>Purpose: Shows where the camera is on the whole map. It takes no input except its collapse button. The picture is painted on the thread pool and the texture is made here on the main thread.</para>
/// <para>When to use: The match chrome adds one, gives it the map's surface, and calls <see cref="ShowBoard"/> when a view is shown.</para>
/// <para>Expected outcome: The panel sits in the lower right, left of the console, and folds to its button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MinimapPanel : Control
{
    /// <summary>The gap to the window's edges and the console.</summary>
    private const float Gap = 12f;

    /// <summary>The padding inside the frame.</summary>
    private const float Pad = 4f;

    /// <summary>The collapse button's size.</summary>
    private const float ButtonSize = 24f;

    /// <summary>The surface that the picture is painted from.</summary>
    private MapSurface? _surface;

    /// <summary>Gives the camera's footprint corners in world units.</summary>
    private Func<ImmutableArray<(double X, double Z)>>? _footprint;

    /// <summary>Gives the left edge of the console, which the panel keeps clear of.</summary>
    private Func<float>? _leftLimit;

    /// <summary>The picture's texture.</summary>
    private ImageTexture? _texture;

    /// <summary>The painting that runs, or null.</summary>
    private Task<MinimapImage>? _painting;

    /// <summary>The board that waits for the painting to end, or null.</summary>
    private MapBoard? _waiting;

    /// <summary>The dots of the board last shown.</summary>
    private ImmutableArray<MinimapDot> _dots = [];

    /// <summary>The collapse button.</summary>
    private readonly Button _toggle = new() { Name = "Collapse", FocusMode = FocusModeEnum.None, Flat = false };

    /// <summary>Whether the panel is folded.</summary>
    private bool _collapsed;

    /// <summary>The footprint drawn last, to redraw only when it moves.</summary>
    private ImmutableArray<(double X, double Z)> _drawnFootprint = [];

    /// <summary>The picture's size.</summary>
    private (int Width, int Height) _size;

    /// <summary>Joins the panel to a map.</summary>
    /// <remarks>
    /// <para>Purpose: The picture, the dots and the outline all follow the map's frame.</para>
    /// <para>When to use: Once, when the match's map has loaded.</para>
    /// <para>Expected outcome: An empty picture until the first board is painted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The map's surface.</param>
    /// <param name="footprint">Gives the camera's footprint.</param>
    /// <param name="leftLimit">Gives the left edge of the console.</param>
    public void Attach(MapSurface surface, Func<ImmutableArray<(double X, double Z)>> footprint, Func<float> leftLimit)
    {
        _surface = surface;
        _footprint = footprint;
        _leftLimit = leftLimit;
        _size = MinimapPainter.SizeOf(surface.Frame);
        Layout();
    }

    /// <summary>Starts the button and the clipping.</summary>
    /// <remarks>
    /// <para>Purpose: The panel ignores the mouse except for its button.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A button with a chevron in the panel's corner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        _toggle.Icon = ChromeIcons.ChevronDown;
        _toggle.CustomMinimumSize = new Vector2(ButtonSize, ButtonSize);
        _toggle.Size = new Vector2(ButtonSize, ButtonSize);
        _toggle.Pressed += () =>
        {
            _collapsed = !_collapsed;
            _toggle.Icon = _collapsed ? ChromeIcons.ChevronUp : ChromeIcons.ChevronDown;
            Layout();
            QueueRedraw();
        };
        AddChild(_toggle);
    }

    /// <summary>Paints a board and takes the dots from it.</summary>
    /// <remarks>
    /// <para>Purpose: Territory and fog change with each view. The dots are cheap and are made at once. The picture is painted on the thread pool, one painting at a time, and the newest board waits.</para>
    /// <para>When to use: When a view is shown for good.</para>
    /// <para>Expected outcome: The picture follows the board a moment later.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public void ShowBoard(MapBoard board)
    {
        if (_surface is null)
        {
            return;
        }

        _dots = MinimapPainter.Dots(board, _surface.Frame);
        if (_painting is not null)
        {
            _waiting = board;
        }
        else
        {
            Start(board);
        }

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
                QueueRedraw();
            }
            else
            {
                GameLog.Error(done.Exception?.GetBaseException() ?? new InvalidOperationException("The minimap painting failed"), "The minimap could not be painted");
            }

            if (_waiting is { } next)
            {
                _waiting = null;
                Start(next);
            }
        }

        Layout();
        if (_footprint is not null && !_collapsed)
        {
            ImmutableArray<(double X, double Z)> corners = _footprint();
            if (_drawnFootprint.IsDefaultOrEmpty || !corners.SequenceEqual(_drawnFootprint))
            {
                _drawnFootprint = corners;
                QueueRedraw();
            }
        }
    }

    /// <summary>Draws the picture, the dots and the camera's outline.</summary>
    /// <remarks>
    /// <para>Purpose: A frame with the picture inside. The outline is drawn once more a map width to each side where the global map wraps.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The panel, or only its button when folded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        if (_collapsed || _surface is null)
        {
            return;
        }

        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.106f, 0.157f, 0.22f, 0.95f));
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.3f, 0.4f, 0.5f), false, 1f);
        var origin = new Vector2(Pad, Pad + 0f);
        if (_texture is not null)
        {
            DrawTexture(_texture, origin);
        }

        foreach (MinimapDot dot in _dots)
        {
            DrawCircle(origin + new Vector2((float)dot.X, (float)dot.Y), 2f, new Color(dot.Color.R / 255f, dot.Color.G / 255f, dot.Color.B / 255f));
        }

        DrawFootprint(origin);
    }

    /// <summary>Draws the camera's outline.</summary>
    /// <remarks>
    /// <para>Purpose: Where the outline crosses the edge of a wrapping map, both parts show: the polygon is drawn at three offsets and the panel clips it.</para>
    /// <para>When to use: By <see cref="_Draw"/>.</para>
    /// <para>Expected outcome: A closed yellow line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">Where the picture starts in the panel.</param>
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
        for (int index = 0; index <= corners.Length; index++)
        {
            (double x, double z) = corners[index % corners.Length];
            (double px, double py) = MinimapPainter.ToPixel(frame, x - shift, z, _size.Width, _size.Height);
            points[index] = origin + new Vector2((float)px, (float)py);
        }

        float wrap = _size.Width;
        foreach (float offset in frame.Wraps ? new[] { -wrap, 0f, wrap } : new[] { 0f })
        {
            var moved = new Vector2[points.Length];
            for (int index = 0; index < points.Length; index++)
            {
                moved[index] = points[index] + new Vector2(offset, 0f);
            }

            DrawPolyline(moved, new Color(0.949f, 0.757f, 0.306f), 1.5f);
        }
    }

    /// <summary>Sizes the panel and puts it in the lower right.</summary>
    /// <remarks>
    /// <para>Purpose: The panel keeps 12 px from the window's bottom and from the console. Folded, only the button remains.</para>
    /// <para>When to use: Each frame and when it folds.</para>
    /// <para>Expected outcome: The panel's size and place are set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Layout()
    {
        Vector2 parent = GetParentOrNull<Control>()?.Size ?? new Vector2(1152f, 648f);
        float right = _leftLimit?.Invoke() ?? parent.X;
        Vector2 size = _collapsed ? new Vector2(ButtonSize, ButtonSize) : new Vector2(_size.Width + (Pad * 2f), _size.Height + (Pad * 2f));
        Size = size;
        Position = new Vector2(right - size.X - Gap, parent.Y - size.Y - Gap);
        _toggle.Position = new Vector2(size.X - ButtonSize, 0f);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Starts painting a board on the thread pool.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the main thread free. The painter makes plain bytes only.</para>
    /// <para>When to use: By <see cref="ShowBoard"/> and when a painting ends.</para>
    /// <para>Expected outcome: A painting runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    private void Start(MapBoard board)
    {
        MapSurface surface = _surface!;
        _painting = Task.Run(() => MinimapPainter.Paint(surface, board));
    }
}
