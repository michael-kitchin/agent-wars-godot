using System.Globalization;
using Godot;

namespace HexToy.Client;

/// <summary>The top-left panel with the frame readout, the survey control and the peer status.</summary>
/// <remarks>
/// <para>Purpose: Shows that the interface stays responsive: the longest frame of the last second is always visible, even during a survey.</para>
/// <para>When to use: It sits under the interface layer, with its rows in a <c>Rows</c> container.</para>
/// <para>Expected outcome: The frame label updates once a second, and the survey button raises <see cref="SurveyToggled"/>.</para>
/// </remarks>
public sealed partial class StatusPanel : PanelContainer
{
    /// <summary>Seconds between updates of the frame label.</summary>
    private const double UpdateInterval = 1.0;

    /// <summary>Time since the frame label last changed, in seconds.</summary>
    private double _sinceUpdate;

    /// <summary>The longest frame since the label last changed, in milliseconds.</summary>
    private double _longestFrameMs;

    /// <summary>Raised when the player presses the survey button.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the main script start or cancel the survey without the panel knowing about it.</para>
    /// <para>When to use: Subscribe with <c>+=</c>.</para>
    /// <para>Expected outcome: Raised on the main thread, once for each press.</para>
    /// </remarks>
    [Signal]
    public delegate void SurveyToggledEventHandler();

    public override void _Ready()
    {
        GetNode<Button>("Rows/SurveyButton").Pressed += OnSurveyPressed;
    }

    public override void _Process(double delta)
    {
        _longestFrameMs = Math.Max(_longestFrameMs, delta * 1000.0);
        _sinceUpdate += delta;
        if (_sinceUpdate < UpdateInterval)
        {
            return;
        }

        GetNode<Label>("Rows/FrameLabel").Text = string.Create(
            CultureInfo.InvariantCulture,
            $"Longest frame: {_longestFrameMs:F1} ms");
        _sinceUpdate = 0.0;
        _longestFrameMs = 0.0;
    }

    /// <summary>Shows the survey's status and labels the button by what it will do.</summary>
    /// <remarks>
    /// <para>Purpose: Displays the runner's latest status.</para>
    /// <para>When to use: On each status change, on the main thread.</para>
    /// <para>Expected outcome: The survey label holds the text, and the button offers to cancel while a survey runs.</para>
    /// </remarks>
    public void ShowSurvey(SurveyStatus status)
    {
        GetNode<Label>("Rows/SurveyLabel").Text = status.Text;
        GetNode<Button>("Rows/SurveyButton").Text = status.IsRunning ? "Cancel survey" : "Start survey";
    }

    /// <summary>Shows the peer connection's status.</summary>
    /// <remarks>
    /// <para>Purpose: Displays what the peer link is doing.</para>
    /// <para>When to use: On each peer status change, on the main thread.</para>
    /// <para>Expected outcome: The peer label holds the text.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The text is null.</exception>
    public void ShowPeer(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        GetNode<Label>("Rows/PeerLabel").Text = text;
    }

    /// <summary>Forwards a button press as <see cref="SurveyToggled"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the engine's button signal into the panel's own signal.</para>
    /// <para>When to use: Connected once in the ready callback.</para>
    /// <para>Expected outcome: One <see cref="SurveyToggled"/> for each press.</para>
    /// </remarks>
    private void OnSurveyPressed() => EmitSignal(SignalName.SurveyToggled);
}
