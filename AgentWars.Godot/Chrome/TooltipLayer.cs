using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The one panel that shows tips, above everything.</summary>
/// <remarks>
/// <para>Purpose: Made once and reused. It finds the hovered control by its rectangle, so a disabled button shows its tip, follows <see cref="TipTiming"/>'s control rule, and places the panel with <see cref="TipPlacement"/>. It never takes the mouse.</para>
/// <para>When to use: Add one to the tree when the client starts.</para>
/// <para>Expected outcome: A tip after a second on a control that has one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class TooltipLayer : CanvasLayer
{
    /// <summary>The widest a control's tip may be, in pixels.</summary>
    private const float ControlWidth = 320f;
    /// <summary>The widest a hex tip may be, in pixels.</summary>
    private const float HexWidth = 180f;
    /// <summary>The size of a tip's type.</summary>
    private const int FontSize = 12;
    /// <summary>The size of the blank line that a section gap draws, so the gap is short.</summary>
    private const int GapFontSize = 4;
    /// <summary>How long a transient hex tip, such as an order block, stays while the pointer rests.</summary>
    private const double OrderBlockTipLifetimeMilliseconds = 1500;
    /// <summary>The wait and placement of control tips.</summary>
    private readonly TipTiming _timing = new(TipKind.Control);
    /// <summary>The wait and placement of hex tips.</summary>
    private readonly TipTiming _hexTiming = new(TipKind.Hex);
    /// <summary>The one tip panel, which never takes the mouse.</summary>
    private readonly PanelContainer _panel = new() { Name = "Tip", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
    /// <summary>The label inside the panel that holds the tip's runs and pictures.</summary>
    private readonly RichTextLabel _label = new() { BbcodeEnabled = false, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
    /// <summary>The content key of the tip the label holds, so an unchanged tip is not rebuilt.</summary>
    private string _shown = string.Empty;
    /// <summary>The control that had keyboard focus last frame, so a focus change is seen once.</summary>
    private Control? _focused;
    /// <summary>Seconds since the registered controls were last pruned.</summary>
    private double _prune;
    /// <summary>The pointer position polled last frame, off the window until the first poll.</summary>
    private Vector2 _mouse = new(-1f, -1f);
    /// <summary>The hex whose text <see cref="_hexText"/> holds.</summary>
    private HexTipTarget? _hexCell;
    /// <summary>Whether the shown hex tip expires after the pointer rests for a while.</summary>
    private bool _hexTransient;
    /// <summary>Milliseconds since the pointer last moved.</summary>
    private double _idle;
    /// <summary>The hex source's version when <see cref="_hexText"/> was described.</summary>
    private int _hexVersion = -1;
    /// <summary>The text of the hex tip, kept until the hex or the source's version changes.</summary>
    private TipText? _hexText;

    /// <summary>Gives the hex tooltip's source.</summary>
    /// <remarks>
    /// <para>Purpose: The match supplies the hex under the pointer and its words.</para>
    /// <para>When to use: Set when a match or a replay opens, and null when it closes.</para>
    /// <para>Expected outcome: Null means no hex tooltip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IHexTipSource? Hex { get; set; }

    /// <summary>Builds the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's tip chrome: the bar color, a one pixel border, a two pixel corner, 12 pixel type and padding of 6 by 8.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A hidden panel on a high layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Layer = 100;
        var root = new Control { Name = "TipRoot", Theme = ChromeTheme.Build(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2, ShadowColor = new Color(0f, 0f, 0f, 0.35f), ShadowSize = 6, ContentMarginLeft = 8f, ContentMarginRight = 8f, ContentMarginTop = 6f, ContentMarginBottom = 6f };
        box.SetBorderWidthAll(1);
        _panel.AddThemeStyleboxOverride("panel", box);
        _label.AddThemeFontSizeOverride("normal_font_size", FontSize);
        _label.AddThemeFontSizeOverride("bold_font_size", FontSize);
        _label.AddThemeFontOverride("bold_font", ChromeTheme.Bold);
        _label.AddThemeColorOverride("default_color", ChromeTheme.ToColor(ChromeColors.Text));
        _panel.AddChild(_label);
        root.AddChild(_panel);
        AddChild(root);
    }

    /// <summary>Listens to the window's loss of focus.</summary>
    /// <remarks>
    /// <para>Purpose: A control's tip hides when the window loses focus.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The tip clears on a loss of focus while the layer is in the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _EnterTree() => GetWindow().FocusExited += _timing.Clear;

    /// <summary>Stops listening to the window.</summary>
    /// <remarks>
    /// <para>Purpose: The window outlives this layer, and its event would keep calling into a timing that is gone.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A later loss of focus reaches nothing here.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree() => GetWindow().FocusExited -= _timing.Clear;

    /// <summary>Hides the tip on a press, a key or the wheel.</summary>
    /// <remarks>
    /// <para>Purpose: The player is doing something else.</para>
    /// <para>When to use: Called by the engine for every input event.</para>
    /// <para>Expected outcome: A press suppresses the control's tip until the pointer leaves it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The event.</param>
    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { Pressed: true } button when button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft or MouseButton.WheelRight:
                _timing.Interrupt();
                _hexTiming.Interrupt();
                break;
            case InputEventMouseButton { Pressed: true }:
                _timing.Press();
                _hexTiming.Press();
                break;
            case InputEventKey { Pressed: true, Echo: false, Keycode: not (Key.Shift or Key.Ctrl or Key.Alt or Key.Meta) }:
                _timing.Interrupt();
                _hexTiming.Interrupt();
                break;
            default:
                break;
        }
    }

    /// <summary>Follows the pointer and shows or hides the tip.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the control under the pointer, feeds the timer and draws the tip.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: At most a few rectangle tests of registered controls, and no node made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The time since the last frame.</param>
    public override void _Process(double delta)
    {
        _prune += delta;
        _idle += delta * 1000;
        if (_prune > 5)
        {
            _prune = 0;
            ControlTip.Prune();
        }

        // The map finds the hex under the pointer by asking for its position each frame, so the tip does the same: a pointer that
        // was warped, or that rests where it was when the window opened, sends no motion event, and the tip would sit at the corner.
        Vector2 polled = GetViewport().GetMousePosition();
        if (polled != _mouse)
        {
            _mouse = polled;
            _idle = 0;
        }

        Vector2 mouse = _mouse;
        Control? host = HostAt(mouse);
        if (host is not null)
        {
            _timing.PointerMoved(host, mouse.X, mouse.Y);
        }
        else if (_timing.Target is not null && !_timing.FromKeyboard)
        {
            _timing.PointerMoved(null, 0, 0);
        }

        FollowFocus(host);
        _timing.Blocked = _hexTiming.IsVisible && _hexTiming.Target is HexTipTarget { Ordering: true } && _hexText is not null;
        if (_timing.Target is Control current && (!GodotObject.IsInstanceValid(current) || !current.IsVisibleInTree()))
        {
            _timing.Clear();
        }

        _timing.Advance((int)(delta * 1000));
        FeedHexTip(mouse, (int)(delta * 1000));
        Draw();
    }

    /// <summary>Finds the registered control under a point.</summary>
    /// <remarks>
    /// <para>Purpose: A disabled control gets no enter event from the engine in every case, so the rectangle decides. A control that another control covers, such as a dialog over a button, gets nothing.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The smallest visible control whose rectangle holds the point, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The pointer.</param>
    private void FeedHexTip(Vector2 mouse, int elapsedMilliseconds)
    {
        HexTipTarget? target = _timing.IsVisible ? null : Hex?.Candidate();
        if (target is { } hex)
        {
            _hexTiming.PointerMoved(hex, mouse.X, mouse.Y);
        }
        else
        {
            _hexTiming.Clear();
        }

        if (_hexTiming.IsVisible && _hexTransient && _idle >= OrderBlockTipLifetimeMilliseconds)
        {
            _hexTiming.Expire();
        }

        _hexTiming.Advance(elapsedMilliseconds);
    }

    /// <summary>Gives the text of the hex tip that is due, if any.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the hex source again only when the hex or its version changed, since describing a hex is not free.</para>
    /// <para>When to use: By <see cref="Draw"/> when no control tip shows.</para>
    /// <para>Expected outcome: The cached or new text, or null when no hex tip is due, which also clears the cache.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TipText? HexTipText()
    {
        if (!_hexTiming.IsVisible || _hexTiming.Target is not HexTipTarget target || Hex is null)
        {
            _hexCell = null;
            _hexText = null;
            _hexTransient = false;
            return null;
        }

        if (_hexCell != target || _hexVersion != Hex.Version)
        {
            _hexCell = target;
            _hexVersion = Hex.Version;
            _hexText = Hex.Describe(target);
            _hexTransient = Hex.Transient;
        }

        return _hexText;
    }

    /// <summary>Finds the smallest control with a tip under a point.</summary>
    /// <remarks>
    /// <para>Purpose: Tests rectangles of the registered controls, so a disabled button still shows its tip, and skips a control that another control covers.</para>
    /// <para>When to use: Each frame, with the polled pointer.</para>
    /// <para>Expected outcome: The innermost visible control with a tip under the point, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Control? HostAt(Vector2 point)
    {
        Control? covering = GetViewport().GuiGetHoveredControl();
        Control? best = null;
        float bestArea = float.MaxValue;
        foreach (Control control in ControlTip.Registered.Keys)
        {
            if (!GodotObject.IsInstanceValid(control) || !control.IsVisibleInTree() || !control.GetGlobalRect().HasPoint(point))
            {
                continue;
            }

            if (covering is not null && covering != control && !control.IsAncestorOf(covering) && !covering.IsAncestorOf(control))
            {
                continue;
            }

            float area = control.Size.X * control.Size.Y;
            if (area < bestArea)
            {
                best = control;
                bestArea = area;
            }
        }

        return best;
    }

    /// <summary>Shows a tip for a control that took keyboard focus.</summary>
    /// <remarks>
    /// <para>Purpose: Electron shows a tip on keyboard focus, at the control.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A tip at the control's corner after the wait, unless the pointer is on it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hovered">The control under the pointer, if any.</param>
    private void FollowFocus(Control? hovered)
    {
        Control? focus = GetViewport().GuiGetFocusOwner();
        if (focus != _focused)
        {
            _focused = focus;
            if (focus is not null && hovered != focus && ControlTip.Registered.ContainsKey(focus))
            {
                _timing.Focus(focus);
            }
        }

        if (_timing.FromKeyboard && _timing.Target is Control control && GodotObject.IsInstanceValid(control))
        {
            Vector2 corner = control.GetGlobalRect().Position;
            _timing.Place(corner.X, corner.Y);
        }
    }

    /// <summary>Shows or hides the panel and fills it.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the text only when it changes, and places the panel beside the pointer.</para>
    /// <para>When to use: Each frame, after the timer is fed.</para>
    /// <para>Expected outcome: The panel shows the tip, or is hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Draw()
    {
        TipText? tip = _timing.IsVisible && _timing.Target is Control host && ControlTip.Registered.TryGetValue(host, out Func<TipText?>? provider) ? provider() : null;
        TipTiming timing = _timing;
        float width = ControlWidth;
        if (tip is null || tip.IsEmpty)
        {
            tip = HexTipText();
            timing = _hexTiming;
            width = HexWidth;
        }

        if (tip is null || tip.IsEmpty)
        {
            _panel.Visible = false;
            _shown = string.Empty;
            return;
        }

        string key = ContentKey(tip);
        if (key != _shown)
        {
            _shown = key;
            Font font = _label.GetThemeDefaultFont();
            float widest = tip.Lines.Max(line => LineWidth(font, line)) + 4f;
            _label.CustomMinimumSize = new Vector2(Math.Min(width - 16f, widest), 0f);
            Fill(tip);
            _panel.ResetSize();
            _panel.Modulate = new Color(1f, 1f, 1f, 0f);
        }
        else
        {
            _panel.Modulate = Colors.White;
        }

        _panel.Visible = true;
        _panel.ResetSize();
        Vector2 size = _panel.GetCombinedMinimumSize();
        Vector2 window = GetViewport().GetVisibleRect().Size;
        PlanePoint at = TipPlacement.Place(new PlanePoint(timing.X, timing.Y), size.X, size.Y, window.X, window.Y);
        _panel.Position = new Vector2((float)at.X, (float)at.Y);
    }

    /// <summary>Writes a key that changes whenever a tip's content changes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="Draw"/> rebuild the label only when the tip's runs, styles, flags or icons differ from what it shows.</para>
    /// <para>When to use: By <see cref="Draw"/>, once a frame.</para>
    /// <para>Expected outcome: One text that joins every run's style, flag, icon and text, line by line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tip">The tip.</param>
    private static string ContentKey(TipText tip) => string.Join("\n", tip.Lines.Select(line => string.Concat(line.Select(run => $"{(int)run.Style}|{run.FlagCode}|{(int)run.Icon}|{run.Text}\u0001"))));

    /// <summary>Measures one tip line at the tip's type size.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a short tip shrink its panel below the widest allowed.</para>
    /// <para>When to use: By <see cref="Draw"/> when the tip changed.</para>
    /// <para>Expected outcome: The width of the line's text, with room for each flag or icon chip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static float LineWidth(Font font, System.Collections.Immutable.ImmutableArray<TipRun> line) =>
        line.Sum(run => font.GetStringSize(run.Text, HorizontalAlignment.Left, -1, FontSize).X + (run.FlagCode is not null || run.Icon != TipIcon.None ? TipPictures.ChipWidth + 4f : 0f));

    /// <summary>Writes a tip's lines into the label.</summary>
    /// <remarks>
    /// <para>Purpose: Draws a section gap as a short blank line, and breaks lines between the others.</para>
    /// <para>When to use: By <see cref="Draw"/> when the tip changed.</para>
    /// <para>Expected outcome: The label holds the tip's runs line by line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Fill(TipText tip)
    {
        _label.Clear();
        bool afterGap = true;
        foreach (System.Collections.Immutable.ImmutableArray<TipRun> line in tip.Lines)
        {
            bool gap = line.Length == 1 && line[0].Style == TipRunStyle.SectionGap;
            if (gap)
            {
                _label.AddText("\n");
                _label.PushFontSize(GapFontSize);
                _label.AddText(" \n");
                _label.Pop();
                afterGap = true;
                continue;
            }

            if (!afterGap)
            {
                _label.AddText("\n");
            }

            afterGap = false;
            foreach (TipRun run in line)
            {
                AddRun(run);
            }
        }
    }

    /// <summary>Writes one run with its flag or icon and style.</summary>
    /// <remarks>
    /// <para>Purpose: Puts a flag or icon chip before the text, and draws bold and muted runs in their style.</para>
    /// <para>When to use: By <see cref="Fill"/> for each run.</para>
    /// <para>Expected outcome: The run's pictures and text are added to the label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AddRun(TipRun run)
    {
        if (run.Seat is { } seat)
        {
            _label.AddImage(SeatFlagPicture.Of(seat), SeatFlagPicture.DrawnWidth, SeatFlagPicture.DrawnHeight, null, InlineAlignment.Center);
            _label.AddText(" ");
        }

        if (run.FlagCode is not null && Hex?.Flags is { } atlas)
        {
            _label.AddImage(TipPictures.Flag(atlas, run.FlagCode), TipPictures.ChipWidth, TipPictures.ChipHeight, null, InlineAlignment.Center);
            _label.AddText(" ");
        }

        if (TipPictures.Of(run.Icon) is { } icon)
        {
            bool chip = TipIcons.IsSwatch(run.Icon);
            _label.AddImage(icon, chip ? TipPictures.ChipWidth : TipPictures.IconSize, chip ? TipPictures.ChipHeight : TipPictures.IconSize, null, InlineAlignment.Center);
            _label.AddText(" ");
        }

        switch (run.Style)
        {
            case TipRunStyle.Bold:
                _label.PushBold();
                _label.AddText(run.Text);
                _label.Pop();
                break;
            case TipRunStyle.Muted:
                _label.PushColor(ChromeTheme.ToColor(ChromeColors.MutedText));
                _label.AddText(run.Text);
                _label.Pop();
                break;
            default:
                _label.AddText(run.Text);
                break;
        }
    }
}
