using AgentWars.Godot.Chrome.Forms;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Forms;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The This computer tab of Settings.</summary>
/// <remarks>
/// <para>Purpose: Holds the player's own choices in the three groups of board 13: CAMERA (Rotation, Rotation speed), SOUND (the two chimes and Volume) and DISPLAY (Window, Relief exaggeration, Map palette). There is no tilt row, because the tilt is fixed. Each control saves when it changes, and the volume slider when it is let go.</para>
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

    /// <summary>The rows.</summary>
    private readonly FormColumns _form = SettingsRows.NewForm();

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
        AddChild(_form);
        ClientPreferences now = settings.Current;
        _form.AddWide(SettingsRows.Heading("CAMERA"));
        SettingsRows.AddRow(_form, "Rotation (Q / E)", Toggle(now.RotationOn, on => Change(p => p with { RotationOn = on })), FieldKind.Check);
        SettingsRows.AddRow(_form, "Rotation speed", Choice(["Slow", "Normal", "Fast"], (int)now.RotationSpeed, index => Change(p => p with { RotationSpeed = (RotationSpeed)index })), FieldKind.List);
        _form.AddWide(SettingsRows.Heading("SOUND"));
        SettingsRows.AddRow(_form, "Chime when Ready is available", Toggle(now.ReadyChime, on => Change(p => p with { ReadyChime = on })), FieldKind.Check);
        SettingsRows.AddRow(_form, "Double chime when the match ends", Toggle(now.EndChime, on => Change(p => p with { EndChime = on })), FieldKind.Check);
        SettingsRows.AddRow(_form, "Volume", VolumeControl(now.ClampedVolume), FieldKind.Other);
        _form.AddWide(SettingsRows.Heading("DISPLAY"));
        SettingsRows.AddRow(_form, "Window", Choice(["Windowed", "Borderless", "Full screen"], (int)now.Window, index => Change(p => p with { Window = (WindowChoice)index })), FieldKind.List);
        foreach (string name in new[] { "Off", "Default", "High" })
        {
            _relief.AddItem(name);
        }

        _relief.Select((int)now.Relief);
        _relief.ItemSelected += index => ReliefChosen?.Invoke((ReliefExaggeration)(int)index);
        SettingsRows.AddRow(_form, "Relief exaggeration", _relief, FieldKind.List);
        OptionButton palette = PaletteChoice(now.PaletteName);
        palette.TooltipText = "The colors of the map. A change shows on every map at once.";
        SettingsRows.AddRow(_form, "Map palette", palette, FieldKind.List);
        SettingsRows.AddRow(_form, "Reduce motion", Choice(["As the system asks", "On", "Off"], (int)now.Motion, index => Change(p => p with { Motion = (MotionChoice)index })), FieldKind.List);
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
    /// <para>Expected outcome: The file holds the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="change">Makes the changed copy.</param>
    private void Change(Func<ClientPreferences, ClientPreferences> change)
    {
        _settings.Save(change(_settings.Current));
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
        var list = new OptionButton();
        foreach (string item in items)
        {
            list.AddItem(item);
        }

        list.Select(selected);
        list.ItemSelected += index => changed((int)index);
        return list;
    }

    /// <summary>Makes the map palette list.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player pick one of the map's palettes. The choice is saved at once and takes force when the next map loads, so the map on screen keeps its colors.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A list of the palettes, with each one's purpose as its tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name of the palette in use.</param>
    private OptionButton PaletteChoice(string name)
    {
        var list = new OptionButton { Name = "MapPalette" };
        int selected = 0;
        for (int index = 0; index < MapPalettes.All.Length; index++)
        {
            MapPalette palette = MapPalettes.All[index];
            list.AddItem(string.Concat(char.ToUpperInvariant(palette.Name[0]).ToString(), palette.Name[1..]));
            list.SetItemTooltip(index, palette.Purpose);
            if (string.Equals(palette.Name, name, StringComparison.Ordinal))
            {
                selected = index;
            }
        }

        list.Select(selected);
        list.ItemSelected += index => Change(p => p with { PaletteName = MapPalettes.All[(int)index].Name });
        return list;
    }

    /// <summary>Makes the volume slider with its number.</summary>
    /// <remarks>
    /// <para>Purpose: The number follows the slider, and the choice is saved when the slider is let go. The wheel does not move it, because a turn of the wheel ends no drag and would not be saved.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A slider from 0 to 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="volume">The volume in use.</param>
    private HBoxContainer VolumeControl(int volume)
    {
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        _volume = new HSlider { MinValue = 0, MaxValue = 100, Step = 1, Value = volume, CustomMinimumSize = new Vector2(150f, 0f), SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.None, Scrollable = false };
        _volumeText = new Label { Text = $"{volume}%", CustomMinimumSize = new Vector2(40f, 0f), HorizontalAlignment = HorizontalAlignment.Right };
        _volume.ValueChanged += value => _volumeText.Text = $"{(int)value}%";
        _volume.DragEnded += _ => Change(p => p with { Volume = (int)_volume.Value });
        box.AddChild(_volume);
        box.AddChild(_volumeText);
        return box;
    }
}
