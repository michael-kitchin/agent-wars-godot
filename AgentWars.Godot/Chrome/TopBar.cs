using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The bar along the top of a match.</summary>
/// <remarks>
/// <para>Purpose: Shows the date and turn, a chip for each seat with its flag, name and status, and the Ready button. It draws a <see cref="TopBarModel"/> and decides nothing.</para>
/// <para>When to use: Add it to the interface, call <see cref="Show"/> when a view or a status changes.</para>
/// <para>Expected outcome: One row of controls, the viewer's chip first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class TopBar : PanelContainer
{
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

    /// <summary>The checkbox that starts each turn by itself, shown only while observing.</summary>
    /// <remarks>
    /// <para>Purpose: With it ticked, the next turn starts once every commander is ready and playback is over.</para>
    /// <para>When to use: Read each frame while observing.</para>
    /// <para>Expected outcome: Unticked at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CheckBox AutoAdvance { get; } = new()
    {
        Text = "Start the next turn when every commander is ready",
        Name = "AutoAdvance",
        FocusMode = FocusModeEnum.None,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new Vector2(270f, 0f),
        Visible = false,
    };

    /// <summary>The button that opens the Settings dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Settings opens from the top bar.</para>
    /// <para>When to use: The chrome listens to its press.</para>
    /// <para>Expected outcome: A button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Button SettingsButton { get; } = new() { Text = "Settings", Name = "Settings", FocusMode = FocusModeEnum.None };

    /// <summary>Gets the Ready button.</summary>
    /// <remarks>
    /// <para>Purpose: The game client listens to its presses.</para>
    /// <para>When to use: After the bar is created.</para>
    /// <para>Expected outcome: The one button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReadyButton ReadyControl { get; } = new() { Name = "Ready" };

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
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        var when = new VBoxContainer();
        when.AddChild(_date);
        when.AddChild(_turn);
        row.AddChild(when);
        _chips.AddThemeConstantOverride("separation", 20);
        row.AddChild(_chips);
        row.AddChild(ViewAs);
        row.AddChild(AutoAdvance);
        row.AddChild(SettingsButton);
        row.AddChild(ReadyControl);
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
    /// <param name="ready">The Ready button's state.</param>
    public void Show(TopBarModel model, ReadyState ready)
    {
        ViewAs.Show(model.ViewAs);
        AutoAdvance.Visible = !model.ViewAs.IsDefaultOrEmpty;
        _date.Text = model.Date;
        _turn.Text = model.Turn;
        foreach (Node child in _chips.GetChildren())
        {
            _chips.RemoveChild(child);
            child.QueueFree();
        }

        foreach (TopBarChip chip in model.Chips)
        {
            var box = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipContents = true };
            box.AddThemeConstantOverride("separation", 6);
            var badge = new SeatBadge();
            badge.Show(chip.Seat.Number);
            box.AddChild(badge);
            var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            text.AddChild(new Label { Text = chip.IsYou ? $"{chip.Name} (You)" : chip.Name, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, CustomMinimumSize = new Vector2(40f, 0f) });
            var status = new Label { Text = chip.StatusText, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, CustomMinimumSize = new Vector2(40f, 0f) };
            status.AddThemeColorOverride("font_color", ChromeTheme.ToColor(chip.IsMuted ? ChromeColors.DisabledText : ChromeColors.MutedText));
            text.AddChild(status);
            box.AddChild(text);
            _chips.AddChild(box);
        }

        ReadyControl.Show(ready);
    }
}
