using AgentWars.Godot.Chrome.Progress;
using AgentWars.Presentation.Diagnostics;
using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Style;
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
    private readonly WorkBar _bar = new();

    private LoadKind _kind;

    private bool _failed;

    private double? _fraction;

    private DateTimeOffset _lastAdvance = DateTimeOffset.UtcNow;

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
            margin.AddThemeConstantOverride($"margin_{side}", ChromeMetrics.FrameInset);
        }

        panel.AddChild(margin);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", ChromeMetrics.FrameGap);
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

    /// <summary>Starts the screen for a load.</summary>
    /// <remarks>
    /// <para>Purpose: Names what loads and which steps its bar follows.</para>
    /// <para>When to use: When a load starts.</para>
    /// <para>Expected outcome: The title, an empty bar at the start of the first step, and the Cancel button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapName">What is loading, as the title shows it.</param>
    /// <param name="kind">Which steps the bar follows.</param>
    public void Begin(string mapName, LoadKind kind = LoadKind.Match)
    {
        _title.Text = $"Loading {mapName}";
        _kind = kind;
        _failed = false;
        _fraction = 0.0;
        _lastAdvance = DateTimeOffset.UtcNow;
        _bar.Show(new ProgressLook(ProgressKind.Bar, 0.0));
        _button.Text = "Cancel";
        _logButton.Visible = false;
    }

    /// <summary>Shows the step that the load is in.</summary>
    /// <remarks>
    /// <para>Purpose: The text stays as it was, and the bar moves to the start of the step. A step that the weights do not know leaves the bar flowing.</para>
    /// <para>When to use: Each frame while the load runs, or when the step changes.</para>
    /// <para>Expected outcome: The bar never goes back, and a step that advances it resets the stall time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The step's text.</param>
    public void SetStep(string text)
    {
        _step.Text = text;
        double? next = LoadSteps.Fraction(_kind, text);
        if (next is { } value && value > (_fraction ?? -1.0))
        {
            _fraction = value;
            _lastAdvance = DateTimeOffset.UtcNow;
        }
        else if (next is null && text.Length > 0)
        {
            _fraction = null;
        }
    }

    /// <summary>Redraws the bar from the load's progress.</summary>
    /// <remarks>
    /// <para>Purpose: The bar follows the shared rule, so a step that takes more than 5 seconds flows.</para>
    /// <para>When to use: By Godot, each frame.</para>
    /// <para>Expected outcome: A bar with no delay while the screen shows and has not failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (!Visible || !_button.Visible || _failed)
        {
            return;
        }

        var progress = new WorkProgress(WorkLength.Lengthy, _fraction, _step.Text, _lastAdvance);
        _bar.Show(ProgressLook.Of(progress, DateTimeOffset.UtcNow, TimeSpan.Zero, TimeSpan.Zero));
    }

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
        _failed = true;
        _step.Text = sentence;
        _bar.Visible = false;
        _button.Text = "Back";
        _logButton.Visible = true;
    }
}
