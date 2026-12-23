using System.Collections.Immutable;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Replay;

/// <summary>The replay panel at the map's bottom left.</summary>
/// <remarks>
/// <para>Purpose: Copies the Electron build's panel: a 50 px bar with the expand button, Follow units, the label, and the buttons Rewind, Step back, Step forward, Play or Pause, and Fast forward. It holds no rule: every name, tip and enabled state comes from a <see cref="ReplayPanelModel"/>.</para>
/// <para>When to use: The replay screen adds one beside the Close recording button and calls <see cref="Apply"/> after each change of the position.</para>
/// <para>Expected outcome: A panel that is 440 px wide, or as wide as the map allows, with the slider's row above the bar when it is open, and a grip at its top right corner. It raises an event for each press.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReplayPanel : Container
{
    /// <summary>The panel's width in pixels, as in the reference's style sheet.</summary>
    private const float Width = 440f;

    /// <summary>The room that the map keeps free beside the panel, which is 12 px on each side.</summary>
    private const float SideRoom = 24f;

    /// <summary>The height of the bar.</summary>
    private const float BarHeight = 50f;

    /// <summary>The side of a bar button.</summary>
    private const float ButtonSide = 28f;

    /// <summary>The time that the slider's row takes to open, as in the selection panel.</summary>
    private const double SlideSeconds = 0.15;

    /// <summary>The gap between the parts of the bar.</summary>
    private const int Gap = 10;

    /// <summary>The Follow units toggle.</summary>
    private string _playTip = string.Empty;
    /// <summary>The tip of the expand button.</summary>
    private string _expandTip = string.Empty;
    private readonly Button _follow;

    /// <summary>The slider's row.</summary>
    private readonly ReplaySeekRow _seek = new();

    /// <summary>Clips the slider's row while it slides.</summary>
    private readonly Control _seekClip = new() { Name = "ReplaySeekClip", ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The grip at the top right corner.</summary>
    private readonly ReplayGrip _grip = new();

    /// <summary>The panel's box.</summary>
    private readonly StyleBoxFlat _box = PanelBox();

    /// <summary>The label of the shown turn.</summary>
    private readonly Label _label = new() { Name = "ReplayLabel", ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0f, 0f), MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The expand button.</summary>
    private readonly Button _expand;

    /// <summary>The Rewind button.</summary>
    private readonly Button _rewind;

    /// <summary>The Step back button.</summary>
    private readonly Button _back;

    /// <summary>The Step forward button.</summary>
    private readonly Button _forward;

    /// <summary>The Play or Pause button.</summary>
    private readonly Button _play;

    /// <summary>The Fast forward button.</summary>
    private readonly Button _fastForward;

    /// <summary>Whether the slider's row is open.</summary>
    private bool _expanded;

    /// <summary>The slide of the slider's row, or null.</summary>
    private Tween? _slide;

    /// <summary>The position that was last applied.</summary>
    private ReplayPosition _position;

    /// <summary>The recorded turn numbers.</summary>
    private ImmutableArray<int> _turns = [];

    /// <summary>The step that the slider chose and that still loaded at the last change, or null.</summary>
    private int? _thumb;

    /// <summary>The buttons of the bar that can lose focus when they become disabled, in the order that focus moves on.</summary>
    private readonly Button[] _focusOrder;

    /// <summary>Creates the panel and its bar.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the bar once, so a change of state only sets values.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A panel with every control disabled until <see cref="Apply"/> runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReplayPanel()
    {
        Name = "ReplayPanel";
        _expand = ExpandButton();
        _follow = BarButton("ReplayFollow", ChromeIcons.Follow, toggle: true);
        _rewind = BarButton("ReplayRewind", ChromeIcons.Rewind);
        _back = BarButton("ReplayStepBack", ChromeIcons.StepBack);
        _forward = BarButton("ReplayStepForward", ChromeIcons.StepForward);
        _play = BarButton("ReplayPlay", ChromeIcons.Play);
        _fastForward = BarButton("ReplayFastForward", ChromeIcons.FastForward);
        _focusOrder = [_rewind, _back, _forward, _play, _fastForward];
        _label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _follow.SetTip(ReplayPanelModel.FollowTip);
        _follow.Toggled += on => FollowToggled?.Invoke(on);
        _rewind.SetTip(ReplayPanelModel.RewindTip);
        _back.SetTip(ReplayPanelModel.StepBackTip);
        _forward.SetTip(ReplayPanelModel.StepForwardTip);
        _fastForward.SetTip(ReplayPanelModel.FastForwardTip);
        _play.SetTip(() => _playTip);
        _expand.SetTip(() => _expandTip);
        _rewind.Pressed += () => RewindPressed?.Invoke();
        _back.Pressed += () => StepBackPressed?.Invoke();
        _forward.Pressed += () => StepForwardPressed?.Invoke();
        _play.Pressed += () => PlayPressed?.Invoke();
        _fastForward.Pressed += () => FastForwardPressed?.Invoke();
        _follow.AddThemeStyleboxOverride("pressed", FollowOnBox());
        _follow.AddThemeStyleboxOverride("hover_pressed", FollowOnBox());
        _follow.AddThemeColorOverride("icon_pressed_color", Colors.White);
        _follow.AddThemeColorOverride("icon_hover_pressed_color", Colors.White);

        ClipContents = true;
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        CustomMinimumSize = new Vector2(Width, 0f);
        var bar = new HBoxContainer { Name = "ReplayBar", CustomMinimumSize = new Vector2(0f, BarHeight) };
        bar.AddThemeConstantOverride("separation", Gap);
        bar.AddChild(_expand);
        bar.AddChild(_follow);
        bar.AddChild(_label);
        foreach (Button button in _focusOrder)
        {
            bar.AddChild(button);
        }

        bar.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 0f), MouseFilter = MouseFilterEnum.Ignore });
        _seek.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        _seek.Visible = false;
        _seekClip.CustomMinimumSize = new Vector2(0f, 0f);
        _seekClip.AddChild(_seek);
        Content = new VBoxContainer { Name = "ReplayRows", MouseFilter = MouseFilterEnum.Ignore };
        Content.AddThemeConstantOverride("separation", 0);
        Content.AddChild(_seekClip);
        Content.AddChild(bar);
        AddChild(Content);
        AddChild(_grip);
        _grip.Dragged += delta => GripDragged?.Invoke(delta);
        _expand.Disabled = false;
        _expand.Pressed += Toggle;
        _seek.Pressed += step => SliderPressed?.Invoke(step);
        _seek.Moved += step => SliderMoved?.Invoke(step);
        _seek.Released += () => SliderReleased?.Invoke();
        _seek.Keyed += step => SliderKeyed?.Invoke(step);
        _seek.TurnEntered += step => TurnEntered?.Invoke(step);
    }

    /// <summary>Gets or sets what the steps are, so the label, the field and the slider say Turn or Beat.</summary>
    public ReplayNoun Noun { get; set; } = ReplayNoun.Turn;

    /// <summary>The column that holds the rows of the panel, with the bar as its last row.</summary>
    public VBoxContainer Content { get; }

    /// <summary>Raised when Rewind is pressed.</summary>
    public event Action? RewindPressed;

    /// <summary>Raised when Step back is pressed.</summary>
    public event Action? StepBackPressed;

    /// <summary>Raised when Step forward is pressed.</summary>
    public event Action? StepForwardPressed;

    /// <summary>Raised when Fast forward is pressed.</summary>
    public event Action? FastForwardPressed;

    /// <summary>Raised when Play or Pause is pressed.</summary>
    public event Action? PlayPressed;

    /// <summary>Raised when the thumb is pressed, with the step under it.</summary>
    public event Action<int>? SliderPressed;

    /// <summary>Raised when the thumb moves during a drag.</summary>
    public event Action<int>? SliderMoved;

    /// <summary>Raised when the thumb is let go.</summary>
    public event Action? SliderReleased;

    /// <summary>Raised when a key moves the slider.</summary>
    public event Action<int>? SliderKeyed;

    /// <summary>Raised when a valid turn was entered in the field.</summary>
    public event Action<int>? TurnEntered;

    /// <summary>Raised with the pointer's movement while the grip is dragged.</summary>
    public event Action<Vector2>? GripDragged;

    /// <summary>Raised when Follow units is switched, with its new state.</summary>
    public event Action<bool>? FollowToggled;

    /// <summary>Whether Follow units is on.</summary>
    public bool Follow
    {
        get => _follow.ButtonPressed;
        set => _follow.SetPressedNoSignal(value);
    }

    /// <summary>Whether the slider's row is open or opening.</summary>
    public bool IsExpanded => _expanded;

    /// <summary>The slider's row, for keys and tests.</summary>
    public ReplaySeekRow Seek => _seek;

    /// <summary>Keeps the panel as wide as the map allows.</summary>
    /// <remarks>
    /// <para>Purpose: The style sheet caps the width at the map's width minus 24 px.</para>
    /// <para>When to use: Called by the engine every frame.</para>
    /// <para>Expected outcome: The minimum width is 440 px or less.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        float wanted = Math.Min(Width, Math.Max(0f, GetViewport().GetVisibleRect().Size.X - SideRoom));
        if (!Mathf.IsEqualApprox(CustomMinimumSize.X, wanted))
        {
            CustomMinimumSize = new Vector2(wanted, 0f);
        }
    }

    /// <summary>Shows a model.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the label, the names, the tips and the enabled states. A focused button that this change disables hands its focus on, so keys still reach the panel.</para>
    /// <para>When to use: After every change of the position, and after a press that changed nothing.</para>
    /// <para>Expected outcome: The bar matches the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="position">The position.</param>
    /// <param name="turns">The recorded turn numbers.</param>
    /// <param name="thumb">The step that the slider chose and that still loads, or null.</param>
    public void Apply(ReplayPosition position, ImmutableArray<int> turns, int? thumb)
    {
        _position = position;
        _thumb = thumb;
        _turns = turns;
        ReplayPanelModel model = ReplayPanelModel.Of(position, turns, _expanded, thumb, Noun);
        Control? focused = GetViewport()?.GuiGetFocusOwner();
        _label.Text = model.Label;
        _rewind.Disabled = !model.CanStepBack;
        _back.Disabled = !model.CanStepBack;
        _forward.Disabled = !model.CanStepForward;
        _fastForward.Disabled = !model.CanStepForward;
        _play.Disabled = !model.CanPlay;
        _play.Icon = model.ShowsPause ? ChromeIcons.Pause : ChromeIcons.Play;
        _playTip = model.PlayTip;
        _expandTip = model.ExpandTip;
        _expand.Icon = _expanded ? ChromeIcons.ChevronDown : ChromeIcons.ChevronUp;
        _seek.Apply(model, turns);
        KeepFocus(focused);
    }

    /// <summary>Moves the focus off a button that is now disabled.</summary>
    /// <remarks>
    /// <para>Purpose: As <c>keepFocusInPanel</c> does in the reference: the slider when the row is open and enabled, else the first enabled button of the bar, else the expand control. Nothing moves otherwise, so a redraw never takes focus from elsewhere.</para>
    /// <para>When to use: At the end of <see cref="Apply"/>.</para>
    /// <para>Expected outcome: Focus is on an enabled control of the panel when it was on a button that is now disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="focused">The control that had focus before the change.</param>
    private void KeepFocus(Control? focused)
    {
        if (focused is not Button { Disabled: true } || !_focusOrder.Contains(focused))
        {
            return;
        }

        if (_expanded && _seek.Slider.Editable)
        {
            _seek.Slider.GrabFocus();
            return;
        }

        foreach (Button candidate in ((Button[])[.. _focusOrder, _expand]).Where(button => !button.Disabled))
        {
            candidate.GrabFocus();
            return;
        }
    }

    /// <summary>Lays out the content and the grip.</summary>
    /// <remarks>
    /// <para>Purpose: The content fills the panel inside its border, and the grip sits over the top right corner.</para>
    /// <para>When to use: Called by the engine when the panel's children must be placed.</para>
    /// <para>Expected outcome: Both children are placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="what">The notification.</param>
    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            FitChildInRect(Content, new Rect2(new Vector2(1f, 1f), Size - new Vector2(2f, 2f)));
            FitChildInRect(_grip, new Rect2(new Vector2(Size.X - ReplayGrip.Side - 1f, 1f), new Vector2(ReplayGrip.Side, ReplayGrip.Side)));
        }
        else if (what == NotificationDraw)
        {
            DrawStyleBox(_box, new Rect2(Vector2.Zero, Size));
        }
    }

    /// <summary>Gives the size that the content needs.</summary>
    /// <remarks>
    /// <para>Purpose: The panel is as tall as its rows and as wide as the width that was asked for.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The content's minimum size plus the border.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override Vector2 _GetMinimumSize() => Content.GetCombinedMinimumSize() + new Vector2(2f, 2f);

    /// <summary>Opens or closes the slider's row with a slide.</summary>
    /// <remarks>
    /// <para>Purpose: The expand button slides the row open upward over 150 ms, the time of the selection panel, and turns its arrow. A press during the slide sends it back from where it is.</para>
    /// <para>When to use: When the expand button is pressed.</para>
    /// <para>Expected outcome: The row's height tweens to open or shut.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Toggle()
    {
        _expanded = !_expanded;
        _seek.Visible = true;
        _slide?.Kill();
        _slide = CreateTween();
        float target = _expanded ? _seek.GetCombinedMinimumSize().Y : 0f;
        _slide.TweenMethod(Callable.From<float>(height => _seekClip.CustomMinimumSize = new Vector2(0f, height)), _seekClip.CustomMinimumSize.Y, target, Chrome.MotionSetting.Reduced ? 0.0 : SlideSeconds);
        _slide.TweenCallback(Callable.From(() => _seek.Visible = _expanded));
        Apply(_position, _turns, _thumb);
    }

    /// <summary>Makes the panel's box.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome background, a 1 px border, a radius of 6 and the shadow of the style sheet.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A flat box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static StyleBoxFlat PanelBox()
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ShadowColor = new Color(0f, 0f, 0f, 0.35f), ShadowSize = 10, ShadowOffset = new Vector2(0f, 2f) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        return box;
    }

    /// <summary>Makes a box for a bar button with no room inside.</summary>
    /// <remarks>
    /// <para>Purpose: The theme's buttons keep 10 px at the sides, which would not fit a 28 px square.</para>
    /// <para>When to use: For the states of a bar button.</para>
    /// <para>Expected outcome: A box with the given fill and border.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill.</param>
    /// <param name="border">The border.</param>
    /// <param name="outlineOnly">True for the focus outline.</param>
    private static StyleBoxFlat SmallBox(RgbColor fill, RgbColor border, bool outlineOnly = false)
    {
        var box = new StyleBoxFlat { DrawCenter = !outlineOnly, BgColor = ChromeTheme.ToColor(fill), BorderColor = ChromeTheme.ToColor(border) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(2);
        box.SetContentMarginAll(0f);
        return box;
    }

    /// <summary>Makes the box of Follow units while it is on.</summary>
    /// <remarks>
    /// <para>Purpose: The raised background and a 3 px accent line at the top, as the style sheet draws with an inset shadow.</para>
    /// <para>When to use: For the pressed states of the toggle.</para>
    /// <para>Expected outcome: A box with a thick top edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static StyleBoxFlat FollowOnBox()
    {
        StyleBoxFlat box = SmallBox(ChromeColors.Raised, ChromeColors.Accent);
        box.SetBorderWidth(Side.Left, 0);
        box.SetBorderWidth(Side.Right, 0);
        box.SetBorderWidth(Side.Bottom, 0);
        box.SetBorderWidth(Side.Top, 3);
        return box;
    }

    /// <summary>Makes a 28 px square button with an icon.</summary>
    /// <remarks>
    /// <para>Purpose: Every button of the bar shares its size, face and focus rule. It can take focus, so Space and Enter press it, and the arrow keys never move the focus away from it.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A button that is not yet part of the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The node name.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="toggle">Whether the button is a toggle.</param>
    private static Button BarButton(string name, Texture2D icon, bool toggle = false)
    {
        var button = new Button { Name = name, Icon = icon, ToggleMode = toggle, CustomMinimumSize = new Vector2(ButtonSide, ButtonSide), SizeFlagsVertical = SizeFlags.ShrinkCenter, IconAlignment = HorizontalAlignment.Center, ExpandIcon = false, FocusMode = FocusModeEnum.All };
        button.AddThemeStyleboxOverride("normal", SmallBox(ChromeColors.ButtonFace, ChromeColors.ButtonBorder));
        button.AddThemeStyleboxOverride("hover", SmallBox(ChromeColors.ButtonHover, ChromeColors.ButtonBorder));
        button.AddThemeStyleboxOverride("pressed", SmallBox(ChromeColors.ButtonHover, ChromeColors.ButtonBorder));
        button.AddThemeStyleboxOverride("disabled", SmallBox(ChromeColors.ButtonDisabled, ChromeColors.ButtonDisabledBorder));
        button.AddThemeStyleboxOverride("focus", SmallBox(ChromeColors.ButtonFace, ChromeColors.Text, outlineOnly: true));
        button.AddThemeColorOverride("icon_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
        KeepFocusInPlace(button);
        return button;
    }

    /// <summary>Makes the expand button.</summary>
    /// <remarks>
    /// <para>Purpose: 32 px wide, with a line on its right and no face, and raised on hover.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A flat button that stretches over the height of the bar.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Button ExpandButton()
    {
        var button = new Button { Name = "ReplayExpand", Icon = ChromeIcons.ChevronUp, CustomMinimumSize = new Vector2(32f, 0f), SizeFlagsVertical = SizeFlags.Fill, IconAlignment = HorizontalAlignment.Center, ExpandIcon = false, FocusMode = FocusModeEnum.All };
        var flat = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider) };
        flat.SetBorderWidth(Side.Right, 1);
        flat.SetContentMarginAll(0f);
        StyleBoxFlat raised = (StyleBoxFlat)flat.Duplicate();
        raised.BgColor = ChromeTheme.ToColor(ChromeColors.Raised);
        button.AddThemeStyleboxOverride("normal", flat);
        button.AddThemeStyleboxOverride("disabled", flat);
        button.AddThemeStyleboxOverride("hover", raised);
        button.AddThemeStyleboxOverride("pressed", raised);
        button.AddThemeStyleboxOverride("focus", SmallBox(ChromeColors.ButtonFace, ChromeColors.Text, outlineOnly: true));
        button.AddThemeColorOverride("icon_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
        KeepFocusInPlace(button);
        return button;
    }

    /// <summary>Stops the arrow keys from moving the focus between the buttons.</summary>
    /// <remarks>
    /// <para>Purpose: The arrow keys pan the map, so a focused button must not also hand its focus to a neighbor.</para>
    /// <para>When to use: For every focusable button.</para>
    /// <para>Expected outcome: The four direction neighbors are the button itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    private static void KeepFocusInPlace(Button button)
    {
        button.Ready += () =>
        {
            NodePath self = button.GetPath();
            button.FocusNeighborLeft = self;
            button.FocusNeighborRight = self;
            button.FocusNeighborTop = self;
            button.FocusNeighborBottom = self;
        };
    }
}
