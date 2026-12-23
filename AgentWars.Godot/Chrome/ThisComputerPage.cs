using AgentWars.Godot.Chrome.Forms;
using AgentWars.Godot.Play;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Forms;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The This computer tab of Settings.</summary>
/// <remarks>
/// <para>Purpose: Holds the player's own choices in the four groups, the first three of board 13: CAMERA (Rotation, Rotation speed), SOUND (the two chimes and Volume), DISPLAY (Window, Relief exaggeration, Map palette, Reduce motion) and MAP EFFECTS (one On box for each visual effect of the map). There is no tilt row, because the tilt is fixed. Each control saves when it changes, and the volume slider when it is let go.</para>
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
        _scroll = new FormScroll(_form) { Name = "ThisComputerScroll" };
        AddChild(_scroll);
        ClientPreferences now = settings.Current;
        _form.AddWide(SettingsRows.Heading("CAMERA"));
        SettingsRows.AddRow(_form, "Rotation speed", Choice(["Slow", "Normal", "Fast"], (int)now.RotationSpeed, index => Change(p => p with { RotationSpeed = (RotationSpeed)index })), FieldKind.List);
        _form.AddSelfLabelled(Toggle("Rotation (Q / E)", now.RotationOn, on => Change(p => p with { RotationOn = on })));
        _form.AddWide(new Control { CustomMinimumSize = new Vector2(0f, 6f) });
        _form.AddWide(SettingsRows.Heading("SOUND"));
        SettingsRows.AddRow(_form, "Volume", VolumeControl(now.ClampedVolume), FieldKind.Other);
        _form.AddSelfLabelled(Toggle("Chime when Ready is available", now.ReadyChime, on => Change(p => p with { ReadyChime = on })));
        _form.AddSelfLabelled(Toggle("Double chime when the match ends", now.EndChime, on => Change(p => p with { EndChime = on })));
        _form.AddWide(new Control { CustomMinimumSize = new Vector2(0f, 6f) });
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
        _form.AddWide(SettingsRows.Heading("MAP EFFECTS"));
        foreach (EffectRow row in EffectRows.All)
        {
            _form.AddSelfLabelled(EffectBox(row, now.EffectsOff));
        }
    }

    /// <summary>The window height kept for the dialog's title, tabs and padding, so the rows scroll inside the rest.</summary>
    private const float ReservedHeight = 250f;

    /// <summary>The scroll area that holds the rows.</summary>
    private readonly FormScroll _scroll;

    /// <summary>Starts keeping the scroll area to the window's height.</summary>
    /// <remarks>
    /// <para>Purpose: The rows are taller than a small window, so they scroll when the dialog would be taller than the window.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The scroll area is as tall as its rows, or as tall as the window leaves, and follows a resized window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _EnterTree()
    {
        GetViewport().SizeChanged += FitLater;
        FitLater();
    }

    /// <summary>Stops listening to the window's size.</summary>
    /// <remarks>
    /// <para>Purpose: A page that left the tree must not fit itself.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: No handler stays on the viewport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree() => GetViewport().SizeChanged -= FitLater;

    /// <summary>Sizes the scroll area after the form has measured itself for the window's new size.</summary>
    private void FitLater() => Callable.From(Fit).CallDeferred();

    /// <summary>Sizes the scroll area to its rows or to the window, whichever is smaller.</summary>
    private void Fit()
    {
        if (!IsInsideTree())
        {
            return;
        }

        _scroll.FitHeight(Mathf.Max(160f, GetViewportRect().Size.Y - ReservedHeight));
    }

    /// <summary>Makes the box of one map effect.</summary>
    /// <remarks>
    /// <para>Purpose: Each effect applies at once. An effect that the launch option switched off shows Off and is locked, because the launch option wins for the run.</para>
    /// <para>When to use: For each row of the MAP EFFECTS group.</para>
    /// <para>Expected outcome: A box with the row's tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="off">The effects that are saved as off.</param>
    private CheckBox EffectBox(EffectRow row, EffectSet off)
    {
        bool locked = LookSwitches.LaunchedOff(row.Effect);
        CheckBox box = Toggle(row.Label, !locked && !off.Contains(row.Effect), on => Change(p => p with { EffectsOff = p.EffectsOff.With(row.Effect, !on) }));
        box.Name = $"Effect{row.Effect}";
        box.TooltipText = locked ? EffectRows.LockedTip : row.Tip;
        box.Disabled = locked;
        return box;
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
    /// <para>Purpose: A check box that carries its own label, with no word such as On after it.</para>
    /// <para>When to use: For each yes or no setting.</para>
    /// <para>Expected outcome: A button that calls back with its state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The box's own text.</param>
    /// <param name="on">The state.</param>
    /// <param name="changed">Called with the new state.</param>
    private static CheckBox Toggle(string label, bool on, Action<bool> changed)
    {
        var box = new CheckBox { Text = label, ButtonPressed = on, FocusMode = FocusModeEnum.None };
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
    /// <para>Purpose: Lets the player pick one of the map's palettes. The choice is saved at once and applies to every map on screen.</para>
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
