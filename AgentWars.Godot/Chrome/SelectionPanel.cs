using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The panel at the map's bottom left that describes the selected units.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="SelectionPanelModel"/>: a summary bar with the expand control, two lines of text, the strike target list, the aim buttons and the close control, and under it, when expanded, the details. It decides nothing: every press leaves as an event.</para>
/// <para>When to use: The chrome adds one and calls <see cref="Show"/> with a model, or <see cref="HideSelection"/> when nothing is selected.</para>
/// <para>Expected outcome: A panel 12 pixels in from the left and bottom edges, 440 pixels wide unless resized, compact until the expand control is pressed. It slides open over 150 ms with its bottom left corner fixed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class SelectionPanel : PanelContainer
{
    /// <summary>The height of the summary bar in pixels.</summary>
    private const float BarHeight = 50f;

    /// <summary>The seconds that the panel takes to slide open or shut.</summary>
    private const double SlideSeconds = 0.15;

    /// <summary>The expand control.</summary>
    private readonly Button _expand = new() { Name = "Expand", Icon = ChromeIcons.ChevronUp };

    /// <summary>The line with the hex code and the count or the one unit.</summary>
    private readonly HBoxContainer _first = new();

    /// <summary>The line with the hint for the next gesture.</summary>
    private readonly Label _hint = new() { TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(60f, 0f) };

    /// <summary>The list of the targets of an air strike.</summary>
    private readonly OptionButton _strikeTargets = new() { Name = "StrikeTargets", Visible = false, FocusMode = FocusModeEnum.None };

    /// <summary>The aim button of a ranged attack, a strike or a launch.</summary>
    private readonly Button _support = new() { Name = "Aim", ToggleMode = true, FocusMode = FocusModeEnum.None };

    /// <summary>The aim button of an air drop.</summary>
    private readonly Button _drop = new() { Name = "Drop", ToggleMode = true, FocusMode = FocusModeEnum.None, Icon = ChromeIcons.AirDrop };

    /// <summary>The close control.</summary>
    private readonly Button _close = new() { Name = "Close", Icon = ChromeIcons.Cross, FocusMode = FocusModeEnum.None };

    /// <summary>The strip with the resize grip, shown only while expanded.</summary>
    private readonly Control _gripStrip = new() { CustomMinimumSize = new Vector2(0f, 14f), Visible = false };

    /// <summary>The part under the bar.</summary>
    private readonly ScrollContainer _details = new() { Name = "Details", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Visible = false };

    /// <summary>What the details hold.</summary>
    private readonly VBoxContainer _body = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The tween that slides the details.</summary>
    private Tween? _slide;

    /// <summary>Whether the details are open or opening.</summary>
    private bool _expanded;

    /// <summary>The height that the details have now, in pixels, while they slide.</summary>
    private float _detailsHeight;

    /// <summary>The panel's width in pixels.</summary>
    private float _width = 440f;

    /// <summary>The height set with the grip, or null while the panel fits its content up to half the map.</summary>
    private float? _userHeight;

    /// <summary>The model that is shown.</summary>
    private SelectionPanelModel? _model;

    /// <summary>The pointer position, width and height when a grip drag started, or null.</summary>
    private (Vector2 At, float Width, float Height)? _dragging;

    /// <summary>Builds the panel's frame once.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the grip strip, the bar and the details, and connects the controls.</para>
    /// <para>When to use: When the chrome is built.</para>
    /// <para>Expected outcome: A hidden panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SelectionPanel()
    {
        Name = "SelectionPanel";
        Visible = false;
        this.OverrideStylebox("panel", PanelBox(null));
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        OffsetLeft = 12f;
        OffsetBottom = -12f;
        GrowVertical = GrowDirection.Begin;
        var stack = new VBoxContainer();
        stack.AddThemeConstantOverride("separation", 2);
        var grip = new ResizeGrip { Name = "Grip" };
        grip.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        grip.Dragged += OnGripDragged;
        _gripStrip.AddChild(grip);
        stack.AddChild(_gripStrip);
        stack.AddChild(BuildBar());
        _body.AddThemeConstantOverride("separation", ChromeMetrics.CompactGap);
        var padding = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string side in new[] { "left", "right", "top", "bottom" })
        {
            padding.AddThemeConstantOverride($"margin_{side}", ChromeMetrics.CompactInset);
        }

        padding.AddChild(_body);
        _details.AddChild(padding);
        stack.AddChild(_details);
        AddChild(stack);
        _expand.Pressed += Toggle;
        _expand.SetTip(() => ControlTips.Text(_expanded ? ControlTipKind.SelectionCollapse : ControlTipKind.SelectionExpand));
        _close.SetTip(ControlTipKind.SelectionClose);
        _strikeTargets.SetTip(ControlTipKind.AirStrikeTarget);
        _close.Pressed += () => CloseRequested?.Invoke();
        _support.Pressed += () => AimPressed?.Invoke(_model?.Support.Kind ?? AimMode.None);
        _drop.Pressed += () => AimPressed?.Invoke(AimMode.Drop);
        _strikeTargets.ItemSelected += index => StrikeTarget = SelectionPanelModel.StrikeTargets[(int)index].Target;
        foreach ((StrikeTarget _, string label) in SelectionPanelModel.StrikeTargets)
        {
            _strikeTargets.AddItem(label);
        }
    }

    /// <summary>Raised when the close control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome clears the selection, as a right-click does.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once per press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CloseRequested;

    /// <summary>Raised when an aim button is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The map input turns the aim on, or off when it is on.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the kind of the button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<AimMode>? AimPressed;

    /// <summary>Raised when a row's cancel control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome cancels that unit's order, as the Orders tab does.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitId>? OrderCancelRequested;

    /// <summary>Raised when a Dismiss control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Dismiss asks for a confirmation. The chrome keeps the pending unit and sends the edit on Confirm.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the unit and a step: Confirming for Dismiss, None for Cancel, and Available for Confirm.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitId, DismissStep>? DismissPressed;

    /// <summary>The target of an air strike that the list shows.</summary>
    /// <remarks>
    /// <para>Purpose: The order input reads it when a strike is placed.</para>
    /// <para>When to use: Read when giving a strike.</para>
    /// <para>Expected outcome: Units until another is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StrikeTarget StrikeTarget { get; private set; } = StrikeTarget.Units;

    /// <summary>Shows a model.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the two lines, the buttons and the rows from the model. The expanded state and the size stay.</para>
    /// <para>When to use: When the selection, the view or an order changed.</para>
    /// <para>Expected outcome: The panel shows the selection, compact or expanded as before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="activeAim">The aim that is on.</param>
    /// <param name="dismissBusy">Whether a dismiss is waiting for the host's answer.</param>
    public void Show(SelectionPanelModel model, UnitFlags atlas, AimMode activeAim, bool dismissBusy)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(atlas);
        _model = model;
        Visible = true;
        FillFirstLine(model, atlas);
        _hint.Text = model.Hint;
        FillAim(model, activeAim);
        SelectionDetails.Fill(_body, model, atlas, dismissBusy, unit => OrderCancelRequested?.Invoke(unit), (unit, step) => DismissPressed?.Invoke(unit, step));
        this.OverrideStylebox("panel", PanelBox(model.AimOn ? ChromeTheme.ToColor(ChromeColors.Attack) : null));
    }

    /// <summary>Hides the panel.</summary>
    /// <remarks>
    /// <para>Purpose: The panel never shows while nothing is selected.</para>
    /// <para>When to use: When the selection is empty.</para>
    /// <para>Expected outcome: The panel is hidden. Its state is kept for the next selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void HideSelection()
    {
        _model = null;
        Visible = false;
    }

    /// <summary>Keeps the width and the details height right as the window and the content change.</summary>
    /// <remarks>
    /// <para>Purpose: The panel is never wider than the window minus 24 pixels, and its open details follow their content.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The size follows the window and the content.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        CustomMinimumSize = new Vector2(Math.Min(_width, GetViewportRect().Size.X - 24f), 0f);
        if (_expanded && (_slide is null || !_slide.IsRunning()))
        {
            SetDetailsHeight(TargetDetailsHeight());
        }
    }

    /// <summary>Builds the summary bar.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the expand control, the two lines, the strike list, the aim buttons and the close control in one row.</para>
    /// <para>When to use: Once, by the constructor.</para>
    /// <para>Expected outcome: A row 50 pixels high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HBoxContainer BuildBar()
    {
        var bar = new HBoxContainer { CustomMinimumSize = new Vector2(0f, BarHeight) };
        bar.AddThemeConstantOverride("separation", 8);
        var lines = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        lines.AddThemeConstantOverride("separation", 0);
        lines.AddChild(_first);
        _hint.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _hint.AddThemeFontSizeOverride("font_size", 11);
        lines.AddChild(_hint);
        foreach (Control control in new Control[] { _strikeTargets })
        {
            control.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }

        foreach (Button control in new[] { _expand, _close })
        {
            control.CustomMinimumSize = new Vector2(32f, 0f);
            control.SizeFlagsVertical = SizeFlags.Fill;
            control.IconAlignment = HorizontalAlignment.Center;
            FlatEnd(control, control == _expand);
        }

        foreach (Button control in new[] { _drop, _support })
        {
            control.CustomMinimumSize = new Vector2((float)ChromeMetrics.ButtonSide, (float)ChromeMetrics.ButtonSide);
            control.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            control.IconAlignment = HorizontalAlignment.Center;
        }

        bar.AddChild(_expand);
        bar.AddChild(lines);
        bar.AddChild(_strikeTargets);
        bar.AddChild(_drop);
        bar.AddChild(_support);
        bar.AddChild(_close);
        return bar;
    }

    /// <summary>Fills the first line.</summary>
    /// <remarks>
    /// <para>Purpose: The hex code, then the count, or the origin flag and name of the only unit, then how many are elsewhere.</para>
    /// <para>When to use: Each time a model is shown.</para>
    /// <para>Expected outcome: One line of labels and, for one unit, a flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="atlas">The flag index.</param>
    private void FillFirstLine(SelectionPanelModel model, UnitFlags atlas)
    {
        _first.FreeChildren();

        _first.AddThemeConstantOverride("separation", 6);
        _first.AddChild(SemiBoldLabel(model.IsHexOnly ? $"({model.HexCode})" : $"({model.HexCode}) ·"));
        if (model.OnlyUnit is { } only)
        {
            _first.AddChild(OnlyUnitPart(only, atlas));
        }
        else if (model.CountText is { } count)
        {
            _first.AddChild(SemiBoldLabel(count));
        }

        if (model.ElsewhereText is { } elsewhere)
        {
            _first.AddChild(SemiBoldLabel($"· {elsewhere}"));
        }
    }

    /// <summary>Makes the flag and name of the only selected unit.</summary>
    /// <remarks>
    /// <para>Purpose: The flag, the name and the gap between them are one target for the unit's tip, as a row of the stack callout is. A flag with its own copy would be a second target, which closes the tip and starts its delay again.</para>
    /// <para>When to use: By <see cref="FillFirstLine"/> with one unit selected.</para>
    /// <para>Expected outcome: A box with the line's own spacing, so the line looks as two separate pieces would.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="only">The unit.</param>
    /// <param name="atlas">The flag index.</param>
    private static HBoxContainer OnlyUnitPart(BoardUnit only, UnitFlags atlas)
    {
        var part = new HBoxContainer { Name = "OnlyUnit" };
        part.AddThemeConstantOverride("separation", 6);
        OriginFlag flag = atlas.Make(only.Id, only.OriginCode);
        flag.ClearTip();
        part.AddChild(flag);
        part.AddChild(SemiBoldLabel(only.Name));
        part.SetTip(() => atlas.TipFor(only.Id));
        return part;
    }

    /// <summary>Makes one piece of the first line, which the reference sets in semibold.</summary>
    /// <remarks>
    /// <para>Purpose: A font override on the row container does not reach its labels, so each label carries it.</para>
    /// <para>When to use: For each label of the first line.</para>
    /// <para>Expected outcome: A semibold label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static Label SemiBoldLabel(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        return label;
    }

    /// <summary>Shows the aim buttons and the strike target list.</summary>
    /// <remarks>
    /// <para>Purpose: The buttons are visible and enabled as the model says, read pressed in attack crimson while their aim is on, and give their reason as a tip when they are off.</para>
    /// <para>When to use: Each time a model is shown.</para>
    /// <para>Expected outcome: The buttons match the model and the active aim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="activeAim">The aim that is on.</param>
    private void FillAim(SelectionPanelModel model, AimMode activeAim)
    {
        _support.Icon = ChromeIcons.Reticle;
        _support.SetMeta("label", model.Support.Kind switch
        {
            AimMode.Strike => "Air strike",
            AimMode.Launch => "Missile launch",
            _ => "Ranged attack",
        });
        _drop.SetMeta("label", "Air drop");
        StyleAim(_support, model.Support, activeAim);
        StyleAim(_drop, model.Drop, activeAim);
        _strikeTargets.Visible = model.ShowsStrikeTargets;
        for (int index = 0; index < SelectionPanelModel.StrikeTargets.Length; index++)
        {
            if (SelectionPanelModel.StrikeTargets[index].Target == StrikeTarget)
            {
                _strikeTargets.Select(index);
            }
        }
    }

    /// <summary>Maps an aim to the kind of its tip.</summary>
    /// <remarks>
    /// <para>Purpose: The presentation's tips name four kinds of aim.</para>
    /// <para>When to use: By <see cref="StyleAim"/>.</para>
    /// <para>Expected outcome: The kind, ranged for anything else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The aim.</param>
    private static AimTipKind TipKindOf(AimMode kind) => kind switch
    {
        AimMode.Strike => AimTipKind.Strike,
        AimMode.Launch => AimTipKind.Launch,
        AimMode.Drop => AimTipKind.AirDrop,
        _ => AimTipKind.Ranged,
    };

    /// <summary>Sets one aim button from its model.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the model's visibility, enabled flag, pressed state and tip.</para>
    /// <para>When to use: Each time the panel is filled.</para>
    /// <para>Expected outcome: The button matches the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    /// <param name="model">Its model.</param>
    /// <param name="activeAim">The aim that is on.</param>
    private static void StyleAim(Button button, AimButton model, AimMode activeAim)
    {
        button.Visible = model.IsVisible;
        button.Disabled = !model.IsEnabled;
        button.SetPressedNoSignal(model.IsEnabled && activeAim == model.Kind);
        string? tip = model.IsEnabled ? ControlTips.Aim(TipKindOf(model.Kind), activeAim == model.Kind) : model.Reason;
        button.SetTip(() => tip);
        foreach (string state in new[] { "pressed", "hover_pressed" })
        {
            button.OverrideStylebox(state, CrimsonBox());
        }
    }

    /// <summary>Opens or closes the details with a slide.</summary>
    /// <remarks>
    /// <para>Purpose: The expand control slides the panel over 150 ms with its bottom left corner fixed. A press during the slide sends it back from where it is.</para>
    /// <para>When to use: When the expand control is pressed.</para>
    /// <para>Expected outcome: The details height tweens to open or shut.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Toggle()
    {
        _expanded = !_expanded;
        _expand.Icon = _expanded ? ChromeIcons.ChevronDown : ChromeIcons.ChevronUp;
        _gripStrip.Visible = _expanded;
        _details.Visible = true;
        _slide?.Kill();
        _slide = CreateTween();
        _slide.TweenMethod(Callable.From<float>(SetDetailsHeight), _detailsHeight, _expanded ? TargetDetailsHeight() : 0f, MotionSetting.Reduced ? 0.0 : SlideSeconds);
        _slide.TweenCallback(Callable.From(() => _details.Visible = _expanded));
    }

    /// <summary>Gives the height that the open details should have.</summary>
    /// <remarks>
    /// <para>Purpose: The details fit their content up to half the map's height, or take the height that the grip set.</para>
    /// <para>When to use: When the details open, and each frame while they are open.</para>
    /// <para>Expected outcome: A height in pixels, never negative.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private float TargetDetailsHeight()
    {
        float window = GetViewportRect().Size.Y;
        float used = BarHeight + 14f + 24f;
        float cap = Math.Max((_userHeight is { } set ? Math.Min(set, window - 24f) : window / 2f) - used, 0f);
        return _userHeight is null ? Math.Min(_body.GetParent<Control>().GetCombinedMinimumSize().Y, cap) : cap;
    }

    /// <summary>Sets the details' height.</summary>
    /// <remarks>
    /// <para>Purpose: The slide and the follow-up of the content both go through here.</para>
    /// <para>When to use: By the slide and <see cref="_Process"/>.</para>
    /// <para>Expected outcome: The details are that tall.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="height">The height in pixels.</param>
    private void SetDetailsHeight(float height)
    {
        _detailsHeight = height;
        _details.CustomMinimumSize = new Vector2(0f, height);
    }

    /// <summary>Resizes from the grip.</summary>
    /// <remarks>
    /// <para>Purpose: Dragging the top right corner sets a width from 400 to 640 pixels and a height from 140 pixels to the window's height minus 24.</para>
    /// <para>When to use: When the grip reports a drag.</para>
    /// <para>Expected outcome: The new size is kept until the client closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="started">Whether the drag has just started.</param>
    /// <param name="position">The pointer's window position.</param>
    private void OnGripDragged(bool started, Vector2 position)
    {
        if (started)
        {
            _dragging = (position, _width, _userHeight ?? Size.Y);
            return;
        }

        if (_dragging is { } drag)
        {
            _width = Math.Clamp(drag.Width + (position.X - drag.At.X), 400f, 640f);
            _userHeight = Math.Clamp(drag.Height - (position.Y - drag.At.Y), 140f, GetViewportRect().Size.Y - 24f);
        }
    }

    /// <summary>Makes the crimson box that marks an aim.</summary>
    /// <remarks>
    /// <para>Purpose: While an aim is on, its pressed button takes the attack crimson.</para>
    /// <para>When to use: When an aim is on.</para>
    /// <para>Expected outcome: A rounded crimson box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static StyleBoxFlat CrimsonBox()
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Attack), BorderColor = ChromeTheme.ToColor(ChromeColors.Attack), ContentMarginLeft = 10f, ContentMarginRight = 10f, ContentMarginTop = 6f, ContentMarginBottom = 6f };
        box.SetCornerRadiusAll(6);
        box.SetBorderWidthAll(2);
        return box;
    }

    /// <summary>Makes the panel's box.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's selection panel: `#1b2838` with a 1 px `#5a7090` border, 6 px corners and no inner margin, so the end controls reach the edge. While an aim is on the border is the attack crimson.</para>
    /// <para>When to use: When the panel is built and when an aim starts or ends.</para>
    /// <para>Expected outcome: A box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="aimBorder">The border color while aiming, or null.</param>
    private static StyleBoxFlat PanelBox(Color? aimBorder)
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = aimBorder ?? ChromeTheme.ToColor(ChromeColors.Border) };
        box.SetContentMarginAll(0f);
        box.SetCornerRadiusAll(ChromeMetrics.PanelRadius);
        box.SetBorderWidthAll(1);
        return box;
    }

    /// <summary>Gives an end control the flat look of the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: The expand and close controls are 32 px wide and as high as the bar, with no fill and a 1 px divider on the side that faces the text.</para>
    /// <para>When to use: When the bar is built.</para>
    /// <para>Expected outcome: A flat button that lightens when hovered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    /// <param name="dividerRight">Whether the divider is on the right side.</param>
    internal static void FlatEnd(Button button, bool dividerRight)
    {
        foreach ((string state, float alpha) in new[] { ("normal", 0f), ("hover", 0.08f), ("pressed", 0.14f), ("focus", 0f) })
        {
            var box = new StyleBoxFlat { BgColor = new Color(1f, 1f, 1f, alpha), BorderColor = ChromeTheme.ToColor(ChromeColors.Border) with { A = 0.45f } };
            if (dividerRight)
            {
                box.BorderWidthRight = 1;
            }
            else
            {
                box.BorderWidthLeft = 1;
            }

            button.OverrideStylebox(state, box);
        }
    }
}
