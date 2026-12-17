using AgentWars.Presentation.Diagnostics;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The screen that shows while a match loads.</summary>
/// <remarks>
/// <para>Purpose: Shows the map's name, the step that the load is on, an indicator that keeps moving, and Cancel. An error replaces the step with one sentence, Open log folder and a Back button.</para>
/// <para>When to use: Add it to the interface, call <see cref="Begin"/> when a load starts, <see cref="SetStep"/> as the step changes and <see cref="Fail"/> when it fails.</para>
/// <para>Expected outcome: <see cref="Cancelled"/> is raised by Cancel and by Back.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LoadingScreen : Control
{
    /// <summary>The map's name.</summary>
    private readonly Label _title = new();

    /// <summary>The step, or the error.</summary>
    private readonly Label _step = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(420f, 0f) };

    /// <summary>The moving indicator.</summary>
    private readonly ProgressBar _bar = new() { Indeterminate = true, ShowPercentage = false, CustomMinimumSize = new Vector2(420f, 12f) };

    /// <summary>Cancel, or Back after an error.</summary>
    private readonly Button _button = new() { Text = "Cancel" };

    /// <summary>Shows the folder of the log, after a failure.</summary>
    private readonly Button _logButton = new() { Text = FailureTexts.OpenLogFolder, Visible = false };

    /// <summary>Raised when the player cancels or goes back.</summary>
    /// <remarks>
    /// <para>Purpose: The game client frees the load and shows the new-game screen with its choices kept.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Cancelled;

    /// <summary>Builds the frame.</summary>
    /// <remarks>
    /// <para>Purpose: Centers a panel with the four parts.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A hidden-until-needed panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var backdrop = new ColorRect { Color = ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.Bar) };
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var panel = new PanelContainer();
        center.AddChild(panel);
        var margin = new MarginContainer();
        foreach (string side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 24);
        }

        panel.AddChild(margin);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 14);
        box.AddChild(_title);
        box.AddChild(_step);
        box.AddChild(_bar);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        buttons.AddThemeConstantOverride("separation", 8);
        _button.Pressed += () => Cancelled?.Invoke();
        _logButton.Pressed += LogFolder.Open;
        buttons.AddChild(_logButton);
        buttons.AddChild(_button);
        box.AddChild(buttons);
        margin.AddChild(box);
    }

    /// <summary>Starts a load on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Names the map and resets the indicator and the button.</para>
    /// <para>When to use: When a match starts to load.</para>
    /// <para>Expected outcome: The title, the first step and Cancel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapName">The map's display name.</param>
    public void Begin(string mapName)
    {
        _title.Text = $"Loading {mapName}";
        _bar.Visible = true;
        _button.Text = "Cancel";
        _logButton.Visible = false;
    }

    /// <summary>Shows the step that the load is on.</summary>
    /// <remarks>
    /// <para>Purpose: The worker writes the step to a volatile field, and the game client copies it here.</para>
    /// <para>When to use: When the step changes.</para>
    /// <para>Expected outcome: The step's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The step.</param>
    public void SetStep(string text) => _step.Text = text;

    /// <summary>Shows an error.</summary>
    /// <remarks>
    /// <para>Purpose: One sentence, a button that shows the log folder, and a Back button.</para>
    /// <para>When to use: When the load or the start fails.</para>
    /// <para>Expected outcome: The sentence replaces the step, and the indicator stops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence.</param>
    public void Fail(string sentence)
    {
        _step.Text = sentence;
        _bar.Visible = false;
        _button.Text = "Back";
        _logButton.Visible = true;
    }
}
