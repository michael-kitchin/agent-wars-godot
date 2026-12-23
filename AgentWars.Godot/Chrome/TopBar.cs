using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The bar along the top of a match.</summary>
/// <remarks>
/// <para>Purpose: Shows a chip for each seat with its flag, name and status, View as, the readouts, the date and turn, and the Settings and Help cells, with a divider between the bar's parts as the reference's bar has. It draws a <see cref="TopBarModel"/> and decides nothing.</para>
/// <para>When to use: Add it to the interface, call <see cref="Show"/> when a view or a status changes.</para>
/// <para>Expected outcome: One row of controls, the viewer's chip first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class TopBar : PanelContainer
{
    /// <summary>The bar's height in pixels, as the reference's.</summary>
    public const float BarHeight = 44f;

    /// <summary>The date.</summary>
    private readonly Label _date = new();

    /// <summary>The turn and mode.</summary>
    private readonly Label _turn = new();

    /// <summary>The box that holds the seat chips.</summary>
    private readonly HBoxContainer _chips = new() { SizeFlagsHorizontal = SizeFlags.Fill };

    /// <summary>The box that holds the readouts.</summary>
    private readonly HBoxContainer _readouts = new();

    /// <summary>The width of the window from which a readout shows its caption, as the reference's 1,360 px. The bar's own width is not used, because it grows with its content and would keep the captions on once they overflowed.</summary>
    private const float CaptionWidth = 1360f;

    /// <summary>The side name labels with the width each would need in full.</summary>
    private readonly List<(Label Label, float Natural)> _names = [];

    /// <summary>The widest a side name gets, as in the reference.</summary>
    private const float NameWidth = 220f;

    /// <summary>The widest a side name gets on a window below <see cref="NarrowWindow"/>.</summary>
    private const float NarrowNameWidth = 120f;

    /// <summary>The window width below which the names are shortened sooner.</summary>
    private const float NarrowWindow = 1100f;

    /// <summary>The width of the parent when the names were last fitted.</summary>
    private float _fittedFor;

    /// <summary>The last model shown, redrawn when the window crosses <see cref="CaptionWidth"/>.</summary>
    private TopBarModel? _model;

    /// <summary>Whether the captions showed at the last draw.</summary>
    private bool _captions;

    /// <summary>The row that holds the bar's cells.</summary>
    private HBoxContainer _row = null!;

    /// <summary>The cells that a battle header takes the place of.</summary>
    private readonly List<Control> _swapped = [];

    /// <summary>The pill of the clock that the match runs, hidden while there is none.</summary>
    /// <remarks>
    /// <para>Purpose: A match between computers may run a turn, beat or offer clock, and the bar shows its time.</para>
    /// <para>When to use: Call <see cref="ClockPill.Show"/> when the clock's text or state changes.</para>
    /// <para>Expected outcome: Left of the date, hidden in solo play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ClockPill Clock { get; } = new();

    /// <summary>The bar's own style box, which a battle recolors.</summary>
    private StyleBoxFlat _barBox = null!;

    /// <summary>The header that shows now, or null.</summary>
    private Control? _header;

    /// <summary>The View as dropdown, shown only while observing.</summary>
    /// <remarks>
    /// <para>Purpose: The match chrome listens to its choice.</para>
    /// <para>When to use: Read once.</para>
    /// <para>Expected outcome: A picker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ViewAsPicker ViewAs { get; } = new() { Name = "ViewAsPicker" };

    /// <summary>The button that opens the game menu.</summary>
    /// <remarks>
    /// <para>Purpose: The menu hangs under it.</para>
    /// <para>When to use: By the game menu.</para>
    /// <para>Expected outcome: The bar's first button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Button MenuButton { get; } = IconCell(ChromeIcons.Menu, "GameMenuButton", tip: GameMenuModel.ButtonTip);

    /// <summary>The button that opens the Settings dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Settings opens from the top bar.</para>
    /// <para>When to use: The chrome listens to its press.</para>
    /// <para>Expected outcome: A button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Button SettingsButton { get; } = IconCell(ChromeIcons.Settings, "Settings");

    /// <summary>The Help button, which opens the How to play guide.</summary>
    public Button HelpButton { get; } = IconCell(ChromeIcons.Help, "Help", tip: HowToPlayGuide.Tip);

    /// <summary>Builds the row.</summary>
    /// <remarks>
    /// <para>Purpose: Lays the parts out once.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A bar across the top.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        CustomMinimumSize = new Vector2(0f, BarHeight);
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 0f, ContentMarginRight = 0f, ContentMarginTop = 0f, ContentMarginBottom = 0f };
        box.BorderWidthBottom = 1;
        _barBox = box;
        AddThemeStyleboxOverride("panel", box);
        var row = new HBoxContainer();
        _row = row;
        row.AddThemeConstantOverride("separation", 0);
        _chips.AddThemeConstantOverride("separation", 8);
        row.AddChild(MenuButton);
        var sides = new MarginContainer();
        sides.AddThemeConstantOverride("margin_left", 14);
        sides.AddThemeConstantOverride("margin_right", 14);
        sides.AddChild(_chips);
        row.AddChild(sides);
        _swapped.Add(sides);
        var viewAs = new MarginContainer();
        viewAs.AddThemeConstantOverride("margin_right", 14);
        viewAs.AddChild(ViewAs);
        row.AddChild(viewAs);
        _swapped.Add(viewAs);
        _readouts.AddThemeConstantOverride("separation", 0);
        row.AddChild(_readouts);
        _swapped.Add(_readouts);
        var spacer = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(8f, 0f) };
        row.AddChild(spacer);
        _swapped.Add(spacer);
        var when = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        when.AddThemeConstantOverride("separation", 4);
        _date.HorizontalAlignment = HorizontalAlignment.Right;
        _turn.HorizontalAlignment = HorizontalAlignment.Right;
        _turn.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _date.AddThemeFontSizeOverride("font_size", 14);
        _date.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _turn.AddThemeFontSizeOverride("font_size", 11);
        when.AddChild(_date);
        when.AddChild(_turn);
        PanelContainer whenCell = Cell(when, 14, 14);
        row.AddChild(Clock);
        row.AddChild(whenCell);
        _swapped.Add(whenCell);
        row.AddChild(SettingsButton);
        row.AddChild(HelpButton);
        AddChild(row);
        ItemRectChanged += () =>
        {
            if (_model is not null && (GetParentAreaSize().X >= CaptionWidth) != _captions)
            {
                Show(_model);
            }
            else if (_model is not null && !Mathf.IsEqualApprox(GetParentAreaSize().X, _fittedFor))
            {
                FitNames();
            }
        };
    }

    /// <summary>Puts a battle header in the place of the bar's sides, readouts and date, or takes it out.</summary>
    /// <remarks>
    /// <para>Purpose: The battle header replaces the bar as in the reference. The menu, Settings and Help buttons stay the same nodes, because the game menu and the settings dialog hold them.</para>
    /// <para>When to use: When a battle opens, with the header, and when it closes, with null.</para>
    /// <para>Expected outcome: With a header, the sides, View as, the readouts, the date block and the spacer are hidden, the header sits between the menu button and Settings, and the bar wears the battle colors. With null, all of that is undone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="header">The header to show, or null.</param>
    public void SetBattle(Control? header)
    {
        if (ReferenceEquals(header, _header))
        {
            return;
        }

        if (_header is not null && _header.GetParent() == _row)
        {
            _row.RemoveChild(_header);
        }

        _header = header;
        foreach (Control cell in _swapped)
        {
            cell.Visible = header is null;
        }

        if (header is not null)
        {
            header.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _row.AddChild(header);
            _row.MoveChild(header, 1);
        }

        _barBox.BgColor = ChromeTheme.ToColor(header is null ? ChromeColors.Bar : ChromeColors.BattleBar);
        _barBox.BorderColor = ChromeTheme.ToColor(header is null ? ChromeColors.Border : ChromeColors.BattleBorder);
    }

    /// <summary>Makes an icon-only cell of the bar.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>.topbar-icon-btn</c>: the bar's height wide, a divider on its left, transparent, lighter on hover and gray when disabled.</para>
    /// <para>When to use: For Settings and Help.</para>
    /// <para>Expected outcome: A flat button with an icon.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="icon">The icon.</param>
    /// <param name="name">The control's name.</param>
    /// <param name="disabled">Whether the cell starts disabled.</param>
    private static Button IconCell(Texture2D icon, string name, bool disabled = false, string? tip = null)
    {
        var button = new Button { Icon = icon, Name = name, FocusMode = FocusModeEnum.None, Disabled = disabled, CustomMinimumSize = new Vector2(BarHeight, 0f), IconAlignment = HorizontalAlignment.Center, ExpandIcon = false };
        button.SetTip(tip ?? (disabled ? ControlTips.Unavailable(name) : ControlTips.Text(ControlTipKind.SettingsButton)));
        foreach (string state in new[] { "normal", "pressed", "disabled", "focus" })
        {
            button.AddThemeStyleboxOverride(state, CellBox(ChromeColors.Bar));
        }

        foreach (string state in new[] { "hover", "hover_pressed" })
        {
            button.AddThemeStyleboxOverride(state, CellBox(ChromeColors.Raised));
        }

        button.AddThemeColorOverride("icon_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
        return button;
    }

    /// <summary>Makes the face of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A flat fill with a one pixel divider on the left.</para>
    /// <para>When to use: By <see cref="IconCell"/> and <see cref="Cell"/>.</para>
    /// <para>Expected outcome: A box with no corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill.</param>
    private static StyleBoxFlat CellBox(RgbColor fill) => new() { BgColor = ChromeTheme.ToColor(fill), BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthLeft = 1, ContentMarginLeft = 0f, ContentMarginRight = 0f };

    /// <summary>Wraps content in a cell with a left divider.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's readouts and date block have a divider on their left edge and 12 to 14 px of padding.</para>
    /// <para>When to use: For a readout and for the date block.</para>
    /// <para>Expected outcome: A panel as high as the bar.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The content.</param>
    /// <param name="left">The padding on the left.</param>
    /// <param name="right">The padding on the right.</param>
    private static PanelContainer Cell(Control content, int left, int right)
    {
        var cell = new PanelContainer();
        StyleBoxFlat box = CellBox(ChromeColors.Bar);
        box.ContentMarginLeft = left;
        box.ContentMarginRight = right;
        cell.AddThemeStyleboxOverride("panel", box);
        cell.AddChild(content);
        return cell;
    }

    /// <summary>Makes one readout.</summary>
    /// <remarks>
    /// <para>Purpose: A caption on a wide window, a 14 px semibold value and a dimmer suffix, 7 px apart.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="readout">The readout.</param>
    /// <param name="captions">Whether to show the caption.</param>
    private static PanelContainer ReadoutCell(TopBarReadout readout, bool captions)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 7);
        if (captions)
        {
            var caption = new Label { Text = readout.Caption.ToUpperInvariant() };
            caption.AddThemeFontSizeOverride("font_size", 10);
            caption.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            caption.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            row.AddChild(caption);
        }

        var value = new HBoxContainer();
        value.AddThemeConstantOverride("separation", 0);
        var number = new Label { Text = readout.Value };
        number.AddThemeFontSizeOverride("font_size", 14);
        number.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        value.AddChild(number);
        if (readout.Suffix.Length > 0)
        {
            var suffix = new Label { Text = readout.Suffix };
            suffix.AddThemeFontSizeOverride("font_size", 11);
            suffix.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            value.AddChild(suffix);
        }

        row.AddChild(value);
        PanelContainer cell = Cell(row, 12, 12);
        if (readout.Tip.Length > 0)
        {
            cell.SetTip(readout.Tip);
        }

        return cell;
    }

    /// <summary>Draws a model.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the chips and texts and the Ready button's state.</para>
    /// <para>When to use: When a view or a seat's status changes, and once a second while a time runs.</para>
    /// <para>Expected outcome: The bar shows the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The bar's model.</param>
    public void Show(TopBarModel model)
    {
        bool captions = GetParentAreaSize().X >= CaptionWidth;
        if (captions == _captions && model.HasSameLook(_model))
        {
            _model = model;
            return;
        }

        _model = model;
        _captions = captions;
        ViewAs.Show(model.ViewAs);
        _date.Text = model.Date;
        _turn.Text = model.Turn;
        foreach (Node child in _readouts.GetChildren())
        {
            _readouts.RemoveChild(child);
            child.QueueFree();
        }

        foreach (TopBarReadout readout in model.Readouts)
        {
            _readouts.AddChild(ReadoutCell(readout, _captions));
        }

        foreach (Node child in _chips.GetChildren())
        {
            _chips.RemoveChild(child);
            child.QueueFree();
        }

        _names.Clear();

        if (!model.ViewAs.IsDefaultOrEmpty)
        {
            var observing = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            observing.AddThemeConstantOverride("separation", 6);
            observing.AddChild(new TextureRect { Texture = ChromeIcons.Eye, CustomMinimumSize = new Vector2(14f, 14f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, Modulate = ChromeTheme.ToColor(ChromeColors.MutedText) });
            var word = new Label { Text = "Observing" };
            word.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            word.AddThemeFontSizeOverride("font_size", 12);
            word.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            observing.AddChild(word);
            _chips.AddChild(observing);
        }

        int index = 0;
        foreach (TopBarChip chip in model.Chips)
        {
            if (index == 1 && model.Chips[0].IsYou)
            {
                var versus = new Label { Text = "vs", SizeFlagsVertical = SizeFlags.ShrinkCenter };
                versus.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
                versus.AddThemeFontSizeOverride("font_size", 12);
                _chips.AddChild(versus);
            }

            index++;
            var box = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            box.AddThemeConstantOverride("separation", 6);
            var badge = new SeatBadge();
            badge.Show(chip.Seat.Number);
            box.AddChild(badge);
            var kind = new TextureRect { Texture = chip.IsAi ? ChromeIcons.SeatAi : ChromeIcons.SeatHuman, CustomMinimumSize = new Vector2(12f, 12f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, Modulate = ChromeTheme.ToColor(ChromeColors.MutedText), MouseFilter = MouseFilterEnum.Ignore };
            box.AddChild(kind);
            string name = chip.IsYou ? $"{chip.Name} (You)" : chip.Name;
            var label = new Label { Text = name };
            label.AddThemeFontSizeOverride("font_size", 14);
            label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            label.ClipText = true;
            float natural = ChromeTheme.SemiBold.GetStringSize(label.Text, HorizontalAlignment.Left, -1, 14).X + 2f;
            label.CustomMinimumSize = new Vector2(natural, 0f);
            _names.Add((label, natural));
            if (chip.IsMuted)
            {
                Color muted = ChromeTheme.ToColor(ChromeColors.MutedText);
                label.AddThemeColorOverride("font_color", muted);
                label.Draw += () => label.DrawLine(new Vector2(0f, (label.Size.Y / 2f) + 1f), new Vector2(Math.Min(label.Size.X, natural), (label.Size.Y / 2f) + 1f), muted, 1f);
                badge.Modulate = new Color(1f, 1f, 1f, 0.45f);
            }

            box.AddChild(label);
            if (chip.KnockoutTurn is { } turn)
            {
                var turnOut = new Label { Text = $"(T{turn})", SizeFlagsVertical = SizeFlags.ShrinkCenter };
                turnOut.AddThemeFontSizeOverride("font_size", 11);
                turnOut.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
                box.AddChild(turnOut);
            }

            if (chip.Status != SeatStatusKind.KnockedOut)
            {
                var mark = new SeatStatusMark { Status = chip.Status, Tint = ChromeTheme.ToColor(SeatPalettes.Of(chip.Seat).Text) };
                if (chip.Status is SeatStatusKind.Away or SeatStatusKind.StandIn or SeatStatusKind.Vacant)
                {
                    // Only the seats that people left have a word, because the mark alone does not say which of the three it is.
                    mark.MouseFilter = MouseFilterEnum.Stop;
                    mark.SetTip(chip.StatusText);
                }

                box.AddChild(mark);
            }

            if (chip.Counts is { } counts)
            {
                box.SetTip(() => counts.Tip);
            }

            _chips.AddChild(box);
        }

        CallDeferred(nameof(FitNames));
    }

    /// <summary>Shortens the side names when the bar is wider than the window.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's names are at most 220 px wide, 120 px on a narrow window, and shrink with an ellipsis before the date or the Settings and Help cells leave the bar.</para>
    /// <para>When to use: After the chips are built and when the window's width changes.</para>
    /// <para>Expected outcome: The bar's content is no wider than its parent, as far as the names can give.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FitNames()
    {
        if (_names.Count == 0)
        {
            return;
        }

        _fittedFor = GetParentAreaSize().X;
        float widest = _fittedFor < NarrowWindow ? NarrowNameWidth : NameWidth;
        float[] widths = [.. _names.Select(name => Math.Min(name.Natural, widest))];
        SetNameWidths(widths);
        SetNameWidths(TopBarFit.Shrink(widths, GetCombinedMinimumSize().X - _fittedFor));
    }

    /// <summary>Gives each side name its width.</summary>
    /// <remarks>
    /// <para>Purpose: A name that gets less than it needs ends in an ellipsis. Godot leaves the ellipsis out of a short text unless it is forced, so "C. Asia" would read "C. Asi".</para>
    /// <para>When to use: By <see cref="FitNames"/>.</para>
    /// <para>Expected outcome: The labels have the widths.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="widths">One width for each name.</param>
    private void SetNameWidths(float[] widths)
    {
        for (int index = 0; index < widths.Length; index++)
        {
            (Label label, float natural) = _names[index];
            label.CustomMinimumSize = new Vector2(widths[index], 0f);
            label.TextOverrunBehavior = widths[index] < natural ? TextServer.OverrunBehavior.TrimEllipsisForce : TextServer.OverrunBehavior.NoTrimming;
        }
    }
}
