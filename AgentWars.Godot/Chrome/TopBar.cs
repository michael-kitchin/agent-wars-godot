using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The bar along the top of a match.</summary>
/// <remarks>
/// <para>Purpose: Shows a chip for each seat with its flag, name and status, View as, the date and turn, Settings and Help. It draws a <see cref="TopBarModel"/> and decides nothing.</para>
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
    private readonly HBoxContainer _chips = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The View as dropdown, shown only while observing.</summary>
    /// <remarks>
    /// <para>Purpose: The match chrome listens to its choice.</para>
    /// <para>When to use: Read once.</para>
    /// <para>Expected outcome: A picker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ViewAsPicker ViewAs { get; } = new() { Name = "ViewAsPicker" };

    /// <summary>The button that opens the Settings dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Settings opens from the top bar.</para>
    /// <para>When to use: The chrome listens to its press.</para>
    /// <para>Expected outcome: A button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Button SettingsButton { get; } = new() { Text = "Settings", Name = "Settings", FocusMode = FocusModeEnum.None };

    /// <summary>The Help button, disabled until Help exists.</summary>
    private readonly Button _help = new() { Text = "Help", Name = "Help", FocusMode = FocusModeEnum.None, Disabled = true };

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
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), ContentMarginLeft = 12f, ContentMarginRight = 12f, ContentMarginTop = 0f, ContentMarginBottom = 0f };
        box.BorderWidthBottom = 1;
        AddThemeStyleboxOverride("panel", box);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        _chips.AddThemeConstantOverride("separation", 16);
        _chips.SizeFlagsHorizontal = SizeFlags.Fill;
        row.AddChild(_chips);
        row.AddChild(ViewAs);
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var when = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        when.AddThemeConstantOverride("separation", 0);
        _date.HorizontalAlignment = HorizontalAlignment.Right;
        _turn.HorizontalAlignment = HorizontalAlignment.Right;
        _turn.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _date.AddThemeFontSizeOverride("font_size", 14);
        _turn.AddThemeFontSizeOverride("font_size", 11);
        when.AddChild(_date);
        when.AddChild(_turn);
        row.AddChild(when);
        row.AddChild(SettingsButton);
        row.AddChild(_help);
        AddChild(row);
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
        ViewAs.Show(model.ViewAs);
        _date.Text = model.Date;
        _turn.Text = model.Turn;
        foreach (Node child in _chips.GetChildren())
        {
            _chips.RemoveChild(child);
            child.QueueFree();
        }

        foreach (TopBarChip chip in model.Chips)
        {
            var box = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            box.AddThemeConstantOverride("separation", 6);
            var badge = new SeatBadge();
            badge.Show(chip.Seat.Number);
            box.AddChild(badge);
            string name = chip.IsYou ? $"{chip.Name} (You)" : chip.Name;
            var label = new Label { Text = chip.KnockoutTurn is { } turn ? $"{name} (T{turn})" : name };
            if (chip.IsMuted)
            {
                label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.DisabledText));
                box.Modulate = new Color(1f, 1f, 1f, 0.6f);
            }

            box.AddChild(label);
            if (chip.Status != SeatStatusKind.KnockedOut)
            {
                box.AddChild(new SeatStatusMark { Status = chip.Status, Tint = ChromeTheme.ToColor(SeatPalettes.Of(chip.Seat).Text) });
            }

            _chips.AddChild(box);
        }

    }
}
