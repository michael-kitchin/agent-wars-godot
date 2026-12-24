using AgentWars.Godot.Replay;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The bar across the top of the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Holds Back, the screen's title, Load game…, Settings and Watch a recording…, as the reference's bar does.</para>
/// <para>When to use: One for the new-game screen, which hides it while the screen lies over a match.</para>
/// <para>Expected outcome: Each button raises its own event. Load game… takes its state and tip from <see cref="SaveLoadAvailability"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class NewGameBar : PanelContainer
{
    /// <summary>The Load game… button.</summary>
    private readonly Button _load = new() { Text = "Load game…", Name = "LoadGame", FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkCenter };

    /// <summary>The file dialog of Watch a recording….</summary>
    private readonly RecordingPicker _picker = new() { SizeFlagsVertical = SizeFlags.ShrinkCenter };

    /// <summary>Raised when Back is pressed.</summary>
    public event Action? BackRequested;

    /// <summary>Raised when Load game… is pressed.</summary>
    public event Action? LoadRequested;

    /// <summary>Raised when Settings is pressed.</summary>
    public event Action? SettingsRequested;

    /// <summary>Raised when a recording is chosen.</summary>
    public event Action<string>? RecordingChosen;

    /// <summary>Builds the bar.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the buttons in the bar's own style.</para>
    /// <para>When to use: When the new-game screen is built.</para>
    /// <para>Expected outcome: A bar that fills the top of its parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NewGameBar()
    {
        CustomMinimumSize = new Vector2(0f, TopBar.BarHeight);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthBottom = 1, ContentMarginLeft = ChromeMetrics.FrameInset });
        var back = new Button { Text = "Back", Name = "Back", FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        back.SetTip("Go back to the title screen.");
        back.Pressed += () => BackRequested?.Invoke();
        var title = new Label { Text = "New game", VerticalAlignment = VerticalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 15);
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(back);
        row.AddChild(title);
        _load.Pressed += () => LoadRequested?.Invoke();
        row.AddChild(_load);
        var settings = new Button { Text = "Settings", Name = "SettingsButton", FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        settings.SetTip("Open Settings.");
        settings.Pressed += () => SettingsRequested?.Invoke();
        row.AddChild(settings);
        _picker.Chosen += path => RecordingChosen?.Invoke(path);
        row.AddChild(_picker);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(4f, 0f) });
        AddChild(row);
        Show(Availability());
    }

    /// <summary>Opens the file dialog for a recording.</summary>
    /// <remarks>
    /// <para>Purpose: The title screen's Watch a recording uses this picker, so one dialog serves both.</para>
    /// <para>When to use: When the title screen chooses it.</para>
    /// <para>Expected outcome: The system's file dialog opens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void PickRecording() => _picker.Open();

    /// <summary>Sets the state and the tip of Load game….</summary>
    /// <remarks>
    /// <para>Purpose: The button follows <see cref="SaveLoadAvailability.Load"/>. The bar is hidden while the screen lies over a match, so it only ever shows the state with no match loaded.</para>
    /// <para>When to use: When the bar is built.</para>
    /// <para>Expected outcome: The button is enabled or disabled, with its tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="availability">The state and the tip.</param>
    private void Show(Availability availability)
    {
        _load.Disabled = !availability.Enabled;
        _load.SetTip(availability.Tip);
    }

    /// <summary>Gives the state of the button when no match is loaded.</summary>
    private static Availability Availability() => SaveLoadAvailability.Load(new SaveLoadInput(false, false, false, false, AgentWars.Presentation.Players.LeaveKind.Solo, false));
}
