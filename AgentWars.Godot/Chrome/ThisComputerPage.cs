using AgentWars.Godot.Play;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The This computer tab of Settings.</summary>
/// <remarks>
/// <para>Purpose: Holds the player's own choices in the three groups of board 13: CAMERA (Rotation, Rotation speed), SOUND (the two chimes and Volume) and DISPLAY (Window, Relief exaggeration). There is no tilt row, because the tilt is fixed. Each control saves when it changes, and the volume slider when it is let go.</para>
/// <para>When to use: <see cref="SettingsDialog"/> adds one.</para>
/// <para>Expected outcome: A change is saved through <see cref="ClientSettings"/>, and a relief pick also raises <see cref="ReliefChosen"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ThisComputerPage : VBoxContainer
{
    /// <summary>The choices on disk.</summary>
    private readonly ClientSettings _settings;

    /// <summary>The relief list.</summary>
    private readonly OptionButton _relief = new() { Name = "Relief" };

    /// <summary>Whether the controls are being set, so no save runs.</summary>
    private bool _setting;

    /// <summary>The volume slider.</summary>
    private HSlider _volume = null!;

    /// <summary>The volume's number.</summary>
    private Label _volumeText = null!;

    /// <summary>Builds the page.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the rows from the saved choices.</para>
    /// <para>When to use: Once, from the dialog.</para>
    /// <para>Expected outcome: The page shows the saved choices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The saved choices.</param>
    public ThisComputerPage(ClientSettings settings)
    {
        _settings = settings;
        AddThemeConstantOverride("separation", 2);
        ClientPreferences now = settings.Current;
        AddChild(Heading("CAMERA"));
        AddRow("Rotation (Q / E)", Toggle(now.RotationOn, on => Change(p => p with { RotationOn = on })));
        AddRow("Rotation speed", Choice(["Slow", "Normal", "Fast"], (int)now.RotationSpeed, index => Change(p => p with { RotationSpeed = (RotationSpeed)index })));
        AddChild(Heading("SOUND"));
        AddRow("Chime when Ready is available", Toggle(now.ReadyChime, on => Change(p => p with { ReadyChime = on })));
        AddRow("Double chime when the match ends", Toggle(now.EndChime, on => Change(p => p with { EndChime = on })));
        AddRow("Volume", VolumeControl(now.ClampedVolume));
        AddChild(Heading("DISPLAY"));
        AddRow("Window", Choice(["Windowed", "Borderless", "Full screen"], (int)now.Window, index => Change(p => p with { Window = (WindowChoice)index })));
        foreach (string name in new[] { "Off", "Default", "High" })
        {
            _relief.AddItem(name);
        }

        _relief.Select((int)now.Relief);
        _relief.ItemSelected += index => ReliefChosen?.Invoke((ReliefExaggeration)(int)index);
        AddRow("Relief exaggeration", _relief);
    }

    /// <summary>Raised when the player picks a relief value.</summary>
    /// <remarks>
    /// <para>Purpose: The client applies the relief to the map, and saves it unless a launch option sets it.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised only for a pick by the player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReliefExaggeration>? ReliefChosen;

    /// <summary>Shows the relief in use without raising the event.</summary>
    /// <remarks>
    /// <para>Purpose: The list must match what the map draws, also when a launch option set it.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: The list shows the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The value in use.</param>
    public void ShowRelief(ReliefExaggeration relief) => _relief.Select((int)relief);

    /// <summary>Saves a changed copy of the choices.</summary>
    /// <remarks>
    /// <para>Purpose: Each control calls it once for its change.</para>
    /// <para>When to use: From a control's event.</para>
    /// <para>Expected outcome: The file holds the change, unless the controls are being set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="change">Makes the changed copy.</param>
    private void Change(Func<ClientPreferences, ClientPreferences> change)
    {
        if (!_setting)
        {
            _settings.Save(change(_settings.Current));
        }
    }

    /// <summary>Makes a group heading.</summary>
    /// <remarks>
    /// <para>Purpose: The muted small caps of board 13.</para>
    /// <para>When to use: Once for each group.</para>
    /// <para>Expected outcome: A label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The heading.</param>
    private static Label Heading(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }

    /// <summary>Adds a row with its label at the left, its control at the right and a rule under it.</summary>
    /// <remarks>
    /// <para>Purpose: The rows of board 13.</para>
    /// <para>When to use: Once for each setting.</para>
    /// <para>Expected outcome: A row 34 px high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The label.</param>
    /// <param name="control">The control.</param>
    private void AddRow(string text, Control control)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 34f) };
        row.AddChild(new Label { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center });
        control.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(control);
        AddChild(row);
        AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider) });
    }

    /// <summary>Makes an On or Off box.</summary>
    /// <remarks>
    /// <para>Purpose: A check box with the word On beside it, as the board shows.</para>
    /// <para>When to use: For each yes or no setting.</para>
    /// <para>Expected outcome: A button that calls back with its state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="on">The state.</param>
    /// <param name="changed">Called with the new state.</param>
    private static CheckBox Toggle(bool on, Action<bool> changed)
    {
        var box = new CheckBox { Text = "On", ButtonPressed = on, FocusMode = FocusModeEnum.None };
        box.Toggled += pressed => changed(pressed);
        return box;
    }

    /// <summary>Makes a list.</summary>
    /// <remarks>
    /// <para>Purpose: A drop-down for a setting with a few values.</para>
    /// <para>When to use: For each choice setting.</para>
    /// <para>Expected outcome: A list that calls back with the index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The values.</param>
    /// <param name="selected">The index in use.</param>
    /// <param name="changed">Called with the picked index.</param>
    private static OptionButton Choice(string[] items, int selected, Action<int> changed)
    {
        var list = new OptionButton { CustomMinimumSize = new Vector2(120f, 0f) };
        foreach (string item in items)
        {
            list.AddItem(item);
        }

        list.Select(selected);
        list.ItemSelected += index => changed((int)index);
        return list;
    }

    /// <summary>Makes the volume slider with its number.</summary>
    /// <remarks>
    /// <para>Purpose: The number follows the slider, and the choice is saved when the slider is let go.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A slider from 0 to 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="volume">The volume in use.</param>
    private HBoxContainer VolumeControl(int volume)
    {
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        _volume = new HSlider { MinValue = 0, MaxValue = 100, Step = 1, Value = volume, CustomMinimumSize = new Vector2(150f, 0f), SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.None };
        _volumeText = new Label { Text = $"{volume}%", CustomMinimumSize = new Vector2(40f, 0f), HorizontalAlignment = HorizontalAlignment.Right };
        _volume.ValueChanged += value => _volumeText.Text = $"{(int)value}%";
        _volume.DragEnded += _ => Change(p => p with { Volume = (int)_volume.Value });
        box.AddChild(_volume);
        box.AddChild(_volumeText);
        return box;
    }
}
