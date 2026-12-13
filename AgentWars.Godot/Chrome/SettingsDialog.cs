using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The Settings dialog, with the Relief exaggeration choice.</summary>
/// <remarks>
/// <para>Purpose: Lets the player choose Off, Default or High at any time in a match. It is a display setting of this client.</para>
/// <para>When to use: The top bar's Settings button toggles it, and Escape closes it before anything else.</para>
/// <para>Expected outcome: A choice is applied at once through <see cref="ReliefChosen"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class SettingsDialog : PanelContainer
{
    /// <summary>The choice list.</summary>
    private readonly OptionButton _relief = new() { Name = "Relief" };

    /// <summary>Raised when the player picks a relief value.</summary>
    /// <remarks>
    /// <para>Purpose: The client applies and saves it.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised only for a pick by the player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReliefExaggeration>? ReliefChosen;

    /// <summary>Builds the dialog, closed.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the title, the choice and the close control.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A hidden dialog in the middle of the window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Both;
        Visible = false;
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 12);
        var head = new HBoxContainer();
        head.AddChild(new Label { Text = "Settings", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var close = new Button { Icon = ChromeIcons.Cross, Flat = true, FocusMode = FocusModeEnum.None };
        close.Pressed += () => Visible = false;
        head.AddChild(close);
        content.AddChild(head);
        content.AddChild(new Label { Text = "Display" });
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        row.AddChild(new Label { Text = "Relief exaggeration" });
        foreach (string name in new[] { "Off", "Default", "High" })
        {
            _relief.AddItem(name);
        }

        _relief.Select(1);
        _relief.ItemSelected += index => ReliefChosen?.Invoke((ReliefExaggeration)(int)index);
        row.AddChild(_relief);
        content.AddChild(row);
        AddChild(content);
    }

    /// <summary>Shows the current choice without raising the event.</summary>
    /// <remarks>
    /// <para>Purpose: The list must match what the map draws.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: The list shows the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The value in use.</param>
    public void Show(ReliefExaggeration relief) => _relief.Select((int)relief);

    /// <summary>Opens the dialog when closed, and closes it when open.</summary>
    /// <remarks>
    /// <para>Purpose: The Settings button works both ways.</para>
    /// <para>When to use: When the button is pressed.</para>
    /// <para>Expected outcome: The visibility flips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Toggle() => Visible = !Visible;

    /// <summary>Closes the dialog on Escape.</summary>
    /// <remarks>
    /// <para>Purpose: Settings is the first thing that Escape closes.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: An open dialog closes and the key goes no further.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _Input(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Visible = false;
            GetViewport().SetInputAsHandled();
        }
    }
}
