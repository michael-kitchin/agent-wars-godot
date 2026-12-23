using AgentWars.Core.Diplomacy;
using AgentWars.Presentation.Chat;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The chat panel at the bottom right of the map.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="ChatPanelContent"/>: the tab row, the chosen tab's history, the staged lines and the bar with its field. It holds no rules and raises events for what the player does.</para>
/// <para>When to use: Add it to the match screen, then call <see cref="Show"/> when something changed and <see cref="Place"/> each frame it is visible.</para>
/// <para>Expected outcome: A panel that opens folded, slides 150 ms when it folds or unfolds, and resizes by its grip within the reference's limits. Nothing in it reaches the map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChatPanel : PanelContainer
{
    /// <summary>The height of the bar.</summary>
    private const float BarHeight = 50f;

    /// <summary>The length of the slide in seconds.</summary>
    private const double SlideSeconds = 0.15;

    /// <summary>The shortest history, in pixels, that a dragged height leaves.</summary>
    private const float MinHistory = 40f;

    /// <summary>The strip at the top that holds the grip.</summary>
    private readonly Control _gripStrip = new() { CustomMinimumSize = new Vector2(0f, 14f) };

    /// <summary>The tab row.</summary>
    private readonly ChatTabRow _tabs = new();

    /// <summary>The history.</summary>
    private readonly ChatHistoryView _history = new() { Visible = false };

    /// <summary>The staged lines.</summary>
    private readonly ChatStagedList _staged = new();

    /// <summary>The expand control.</summary>
    private readonly Button _expand = new() { Name = "Expand", Icon = ChromeIcons.ChevronUp };

    /// <summary>The title shown in place of the field when the seat cannot send.</summary>
    private readonly Label _title = new() { Name = "Title", Text = ChatTexts.Title, SizeFlagsHorizontal = SizeFlags.ExpandFill, Visible = false };

    /// <summary>The field.</summary>
    private readonly TextEdit _field = new() { Name = "Field", WrapMode = TextEdit.LineWrappingMode.Boundary, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(40f, 38f), ScrollFitContentHeight = false };

    /// <summary>The send control.</summary>
    private readonly Button _send = new() { Name = "Send", Icon = ChromeIcons.Send };

    /// <summary>The slide of the history's height.</summary>
    private Tween? _slide;

    /// <summary>The control that held the focus when the mouse was last pressed.</summary>
    private Control? _focusBeforeClick;

    /// <summary>Whether the last press came from the mouse and has not been answered.</summary>
    private bool _clickPending;

    /// <summary>Whether the panel is unfolded.</summary>
    private bool _unfolded;

    /// <summary>The history's height now, while sliding or at rest.</summary>
    private float _historyHeight;

    /// <summary>The width that the player dragged, or null for the default.</summary>
    private float? _userWidth;

    /// <summary>The height that the player dragged, or null for the default.</summary>
    private float? _userHeight;

    /// <summary>The map's size and the minimap's right edge, from the last <see cref="Place"/>.</summary>
    private (Vector2 Area, float MapWidth, float MinimapRight) _place;

    /// <summary>What the panel draws now.</summary>
    private ChatPanelContent? _content;

    /// <summary>The start of a drag of the grip.</summary>
    private (Vector2 At, float Width, float Height)? _dragging;

    /// <summary>Whether the next history fill must go to the latest line.</summary>
    private bool _toLatest;

    /// <summary>Raised when a tab is chosen.</summary>
    /// <remarks>
    /// <para>Purpose: The model chooses the tab.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the tab's key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ChatTabKey>? TabChosen;

    /// <summary>Raised when the panel folds or unfolds.</summary>
    /// <remarks>
    /// <para>Purpose: Unfolding reads the chosen tab.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<bool>? UnfoldToggled;

    /// <summary>Raised when the player stages the text of the field.</summary>
    /// <remarks>
    /// <para>Purpose: The match stages it with the host.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the text and the chosen tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string, ChatTabKey>? StageRequested;

    /// <summary>Raised when Edit is pressed on a staged line.</summary>
    /// <remarks>
    /// <para>Purpose: The match cancels the draft and puts its text in the field.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the draft's tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ChatTabKey>? EditRequested;

    /// <summary>Raised when cancel is pressed on a staged line.</summary>
    /// <remarks>
    /// <para>Purpose: The match cancels the draft.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the draft's tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ChatTabKey>? CancelRequested;

    /// <summary>Builds the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the grip, tabs, history, staged lines and bar, and joins their events.</para>
    /// <para>When to use: When the match screen is built.</para>
    /// <para>Expected outcome: A hidden panel that takes every mouse event over it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatPanel()
    {
        Name = "ChatPanel";
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeStyleboxOverride("panel", PanelBox());
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        GrowHorizontal = GrowDirection.Begin;
        GrowVertical = GrowDirection.Begin;
        var stack = new VBoxContainer();
        stack.AddThemeConstantOverride("separation", 2);
        var grip = new ResizeGrip(true) { Name = "Grip" };
        grip.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        grip.Dragged += OnGripDragged;
        _gripStrip.AddChild(grip);
        stack.AddChild(_gripStrip);
        var tabsPad = new MarginContainer();
        tabsPad.AddThemeConstantOverride("margin_left", 8);
        tabsPad.AddThemeConstantOverride("margin_right", 8);
        tabsPad.AddChild(_tabs);
        stack.AddChild(tabsPad);
        stack.AddChild(_history);
        stack.AddChild(_staged);
        stack.AddChild(BuildBar());
        AddChild(stack);
        _tabs.Chosen += key => AfterClick(null, () => TabChosen?.Invoke(key));
        _staged.EditPressed += key => AfterClick(null, () => EditRequested?.Invoke(key));
        _staged.CancelPressed += key => AfterClick(null, () => CancelRequested?.Invoke(key));
        ChatFocus.Enable(_expand);
        ChatFocus.Enable(_send);
        _field.TabInputMode = false;
        _expand.Pressed += () => AfterClick(_expand, Toggle);
        _send.Pressed += () => AfterClick(_send, Stage);
        _expand.SetTip(() => ControlTips.Text(_unfolded ? ControlTipKind.ChatCollapse : ControlTipKind.ChatExpand));
        _field.SetTip(() => ChatTexts.Tip(ControlTips.Text(ControlTipKind.ChatField), _content is { WithBeat: true }));
        _send.SetTip(() => _content is { IsReady: true } ? ChatTexts.ReadyBlock : ChatTexts.Tip(ControlTips.Text(ControlTipKind.ChatSend), _content is { WithBeat: true }));
        _field.GuiInput += OnFieldInput;
        _field.TextChanged += OnFieldChanged;
        VisibilityChanged += () =>
        {
            if (!Visible && _field.HasFocus())
            {
                _field.ReleaseFocus();
            }
        };
    }

    /// <summary>Draws new content.</summary>
    /// <remarks>
    /// <para>Purpose: The one way in which the model changes what is shown. Without the right to send, the bar shows the chevron and the title only.</para>
    /// <para>When to use: When the content changed.</para>
    /// <para>Expected outcome: The tabs, history, staged lines and bar match the content.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for null content.</para>
    /// </remarks>
    /// <param name="content">What to draw.</param>
    /// <summary>Notes the press of a mouse button, and answers Escape, before the controls see them.</summary>
    /// <remarks>
    /// <para>Purpose: A press with the mouse must not leave a button holding the focus, so the arrow keys still pan the map. The control that held the focus before the click is noted here, because the click moves it. Escape gives the focus back to the map.</para>
    /// <para>When to use: Called by the engine for each input event while the panel is visible.</para>
    /// <para>Expected outcome: <see cref="AfterClick"/> knows whether a press came from the mouse. Escape with the focus in the panel releases it and is consumed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The event.</param>
    public override void _Input(InputEvent @event)
    {
        if (!Visible)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
                _focusBeforeClick = GetViewport().GuiGetFocusOwner();
                _clickPending = true;
                break;
            case InputEventKey { Pressed: true } key:
                _clickPending = false;
                if (key.Keycode == Key.Escape && GetViewport().GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
                {
                    owner.ReleaseFocus();
                    GetViewport().SetInputAsHandled();
                }

                break;
            default:
                break;
        }
    }

    /// <summary>Runs a control's action, then undoes the focus that a mouse click gave it.</summary>
    /// <remarks>
    /// <para>Purpose: A click on a button or tab does not leave it focused. When the message field held the focus before the click, it gets it back, so the player can keep typing.</para>
    /// <para>When to use: In the handler of every press in the panel.</para>
    /// <para>Expected outcome: A keyboard press keeps its focus, and a mouse press leaves none on a button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pressed">The button that was pressed, or null when its row is rebuilt.</param>
    /// <param name="act">The action.</param>
    private void AfterClick(Control? pressed, Action act)
    {
        act();
        if (!_clickPending)
        {
            return;
        }

        _clickPending = false;
        if (GetViewport().GuiGetFocusOwner() is { } owner && owner != _field && IsAncestorOf(owner))
        {
            owner.ReleaseFocus();
        }

        pressed?.ReleaseFocus();
        if (_focusBeforeClick == _field && _field.IsVisibleInTree())
        {
            _field.GrabFocus();
        }
    }

    /// <summary>Sets the order that Tab visits the controls in.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's order: Expand, the recipient, the message field and Send, then each staged line's Edit and Cancel.</para>
    /// <para>When to use: After the content changed.</para>
    /// <para>Expected outcome: Tab and Shift+Tab walk those controls in a ring.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ChainFocus() => ChatFocus.Chain([_expand, .. _tabs.Buttons(), _field, _send, .. _staged.Buttons()]);

    public void Show(ChatPanelContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        bool changedTab = _content?.Chosen != content.Chosen;
        _content = content;
        _tabs.Fill(content.Tabs, content.Chosen);
        _staged.Fill(content.CanSend ? content.Staged : [], content.IsReady, content.WithBeat);
        _field.Visible = content.CanSend;
        _send.Visible = content.CanSend;
        _title.Visible = !content.CanSend;
        _field.PlaceholderText = content.Placeholder;
        bool canWrite = content.CanSend && content.ChosenWritable;
        _field.Editable = canWrite;
        _toLatest |= changedTab;
        if (_unfolded)
        {
            _history.Fill(content.History, _toLatest);
            _toLatest = false;
        }

        RefreshSend();
    }

    /// <summary>Clears the field when it still holds a text.</summary>
    /// <remarks>
    /// <para>Purpose: A stage that the host took empties the field, but a new text typed since stays.</para>
    /// <para>When to use: When a view proves that the stage landed.</para>
    /// <para>Expected outcome: An empty field when it held the same text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sent">The text that was staged.</param>
    public void ClearFieldIf(string sent)
    {
        if (string.Equals(_field.Text, sent, StringComparison.Ordinal))
        {
            _field.Text = string.Empty;
            RefreshSend();
        }
    }

    /// <summary>Puts a text in the field.</summary>
    /// <remarks>
    /// <para>Purpose: Edit puts a draft back to be changed.</para>
    /// <para>When to use: After the draft was cancelled.</para>
    /// <para>Expected outcome: The field holds the text with the caret at its end and has the focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public void SetFieldText(string text)
    {
        _field.Text = text;
        _field.SetCaretLine(_field.GetLineCount() - 1);
        _field.SetCaretColumn(_field.GetLine(_field.GetLineCount() - 1).Length);
        _field.GrabFocus();
        RefreshSend();
    }

    /// <summary>Places and sizes the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Its right edge is 12 px in from the map's right edge and its bottom 12 px in from the map's bottom. The width is the dragged one or the message band's, and the history takes its content up to half the map, or what a dragged height leaves.</para>
    /// <para>When to use: Each frame while the panel is visible.</para>
    /// <para>Expected outcome: The panel's offsets and minimum size follow the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapRight">The map's right edge, which is the console's left edge.</param>
    /// <param name="area">The whole match screen's size.</param>
    /// <param name="minimapRight">The right edge of the minimap panel.</param>
    public void Place(float mapRight, Vector2 area, float minimapRight)
    {
        _place = (area, mapRight, minimapRight);
        float width = _userWidth ?? ChatPanelSize.BandWidth(mapRight, minimapRight);
        OffsetRight = mapRight - ChatPanelSize.Inset - area.X;
        OffsetBottom = -ChatPanelSize.Inset;
        CustomMinimumSize = new Vector2(Math.Max(0f, Math.Min(width, mapRight - (2f * ChatPanelSize.Inset))), 0f);
        _staged.Fit();
        if (_unfolded && (_slide is null || !_slide.IsRunning()))
        {
            SetHistoryHeight(TargetHistoryHeight());
        }
    }

    /// <summary>Folds or unfolds the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Slides the history's height over 150 ms and tells the model, which reads the chosen tab.</para>
    /// <para>When to use: When the chevron is pressed.</para>
    /// <para>Expected outcome: The history shows with the latest line in view, or hides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Toggle()
    {
        _unfolded = !_unfolded;
        _expand.Icon = _unfolded ? ChromeIcons.ChevronDown : ChromeIcons.ChevronUp;
        _history.Visible = true;
        if (_unfolded && _content is { } content)
        {
            _history.Fill(content.History, true);
        }

        _slide?.Kill();
        _slide = CreateTween();
        _slide.TweenMethod(Callable.From<float>(SetHistoryHeight), _historyHeight, _unfolded ? TargetHistoryHeight() : 0f, MotionSetting.Reduced ? 0.0 : SlideSeconds);
        _slide.TweenCallback(Callable.From(() => _history.Visible = _unfolded));
        UnfoldToggled?.Invoke(_unfolded);
    }

    /// <summary>Works out the history's height at rest.</summary>
    /// <remarks>
    /// <para>Purpose: Without a dragged height, the content up to half the map. With one, whatever the dragged height leaves after the other parts.</para>
    /// <para>When to use: By <see cref="Place"/> and <see cref="Toggle"/>.</para>
    /// <para>Expected outcome: A height in pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private float TargetHistoryHeight()
    {
        if (_userHeight is not { } set)
        {
            return Math.Min(_history.ContentHeight, ChatPanelSize.MaxHistoryHeight(_place.Area.Y));
        }

        float others = _gripStrip.CustomMinimumSize.Y + _tabs.GetCombinedMinimumSize().Y + (_staged.Visible ? _staged.GetCombinedMinimumSize().Y : 0f) + BarHeight + 12f;
        return Math.Max(MinHistory, set - others);
    }

    /// <summary>Sets the history's height.</summary>
    /// <remarks>
    /// <para>Purpose: The target of the slide, and the resting height.</para>
    /// <para>When to use: By the slide and by <see cref="Place"/>.</para>
    /// <para>Expected outcome: The history takes the height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="height">The height in pixels.</param>
    private void SetHistoryHeight(float height)
    {
        _historyHeight = height;
        _history.CustomMinimumSize = new Vector2(0f, height);
    }

    /// <summary>Follows a drag of the grip.</summary>
    /// <remarks>
    /// <para>Purpose: The grip is at the top left, so dragging left or up grows the panel and its bottom right corner stays put. A drag of the folded panel changes the width only, and a press during the slide does nothing.</para>
    /// <para>When to use: When the grip raises its event.</para>
    /// <para>Expected outcome: The dragged size is kept within the reference's limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="started">Whether the drag has just started.</param>
    /// <param name="position">The pointer's window position.</param>
    private void OnGripDragged(bool started, Vector2 position)
    {
        if (started)
        {
            _dragging = _slide is { } slide && slide.IsRunning() ? null : (position, Size.X, Size.Y);
            return;
        }

        if (_dragging is { } drag)
        {
            (float width, float height) = ChatPanelSize.Clamp(drag.Width - (position.X - drag.At.X), drag.Height - (position.Y - drag.At.Y), _place.Area.Y);
            _userWidth = width;
            if (_unfolded)
            {
                _userHeight = height;
            }
        }
    }

    /// <summary>Stages the field's text.</summary>
    /// <remarks>
    /// <para>Purpose: The send control and Enter both stage, unless the field is blank, the tab cannot be written to or the seat is Ready.</para>
    /// <para>When to use: When the player presses send or Enter.</para>
    /// <para>Expected outcome: <see cref="StageRequested"/> is raised. The field keeps its text until the match proves the stage landed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Stage()
    {
        if (_content is { CanSend: true, ChosenWritable: true, IsReady: false, Chosen: { } tab } && ChatTexts.CanStage(_field.Text))
        {
            StageRequested?.Invoke(_field.Text, tab);
        }
    }

    /// <summary>Sends on Enter and starts a new line on Shift+Enter.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's field keys.</para>
    /// <para>When to use: Called by the field for each input event.</para>
    /// <para>Expected outcome: Enter without Shift stages and inserts nothing. While an input method composes, Enter is left to it, as in the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    private void OnFieldInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Keycode: Key.Enter or Key.KpEnter, ShiftPressed: false } && !_field.HasImeText())
        {
            _field.AcceptEvent();
            Stage();
        }
    }

    /// <summary>Cuts the field to its limit and updates the send control.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's field has a maximum length, which here is the host's.</para>
    /// <para>When to use: When the field's text changes.</para>
    /// <para>Expected outcome: At most 280 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnFieldChanged()
    {
        if (_field.Text.Length > HumanDrafts.MaxChars)
        {
            _field.Text = _field.Text[..HumanDrafts.MaxChars];
            _field.SetCaretLine(_field.GetLineCount() - 1);
            _field.SetCaretColumn(_field.GetLine(_field.GetLineCount() - 1).Length);
        }

        RefreshSend();
    }

    /// <summary>Enables the send control when staging is possible.</summary>
    /// <remarks>
    /// <para>Purpose: Blank text, a tab that cannot be written to and a Ready seat each disable it.</para>
    /// <para>When to use: When the field or the content changes.</para>
    /// <para>Expected outcome: The control matches the rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void RefreshSend()
    {
        _send.Disabled = _content is not { CanSend: true, ChosenWritable: true, IsReady: false } || !ChatTexts.CanStage(_field.Text);
        ChainFocus();
    }

    /// <summary>Builds the bar.</summary>
    /// <remarks>
    /// <para>Purpose: The chevron with its divider, the field or the title, and the send control.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A bar 50 px high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HBoxContainer BuildBar()
    {
        var bar = new HBoxContainer { CustomMinimumSize = new Vector2(0f, BarHeight) };
        bar.AddThemeConstantOverride("separation", 8);
        foreach (Button control in new[] { _expand, _send })
        {
            control.CustomMinimumSize = new Vector2(32f, control == _send ? 38f : 0f);
            control.SizeFlagsVertical = control == _send ? SizeFlags.ShrinkCenter : SizeFlags.Fill;
            control.IconAlignment = HorizontalAlignment.Center;
        }

        SelectionPanel.FlatEnd(_expand, true);
        _field.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var fieldPad = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        fieldPad.AddThemeConstantOverride("margin_right", 8);
        var content = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        content.AddThemeConstantOverride("separation", 8);
        content.AddChild(_title);
        content.AddChild(_field);
        content.AddChild(_send);
        fieldPad.AddChild(content);
        bar.AddChild(_expand);
        bar.AddChild(fieldPad);
        return bar;
    }

    /// <summary>Makes the panel's frame.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome's background and border with a 6 px radius.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A flat box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static StyleBoxFlat PanelBox()
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border) };
        box.SetContentMarginAll(0f);
        box.SetCornerRadiusAll(6);
        box.SetBorderWidthAll(1);
        return box;
    }
}
