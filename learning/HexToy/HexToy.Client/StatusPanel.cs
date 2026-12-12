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
    /// <summary>Milliseconds between updates of the frame label.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number on screen long enough to read.</para>
    /// <para>When to use: When deciding whether to refresh the label.</para>
    /// <para>Expected outcome: One update a second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double UpdateIntervalMs = 1000.0;

    /// <summary>Microseconds in a millisecond.</summary>
    /// <remarks>
    /// <para>Purpose: Converts the engine clock's unit to the one shown.</para>
    /// <para>When to use: When measuring a frame.</para>
    /// <para>Expected outcome: Always 1000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double MicrosecondsPerMillisecond = 1000.0;

    /// <summary>Engine clock at the previous frame, in microseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the true length of a frame. The <c>delta</c> argument cannot, because Godot caps it after a long stall.</para>
    /// <para>When to use: In <c>_Process</c> only.</para>
    /// <para>Expected outcome: Updated on every frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ulong _previousFrameUsec;

    /// <summary>Time since the frame label last changed, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Paces the label.</para>
    /// <para>When to use: In <c>_Process</c> only.</para>
    /// <para>Expected outcome: Returns to zero at each label update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private double _sinceUpdateMs;

    /// <summary>The longest frame since the label last changed, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a short stall from hiding behind the average.</para>
    /// <para>When to use: In <c>_Process</c> only.</para>
    /// <para>Expected outcome: Returns to zero at each label update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private double _longestFrameMs;

    /// <summary>The label for the longest frame.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every update.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The <c>Rows/FrameLabel</c> node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Label _frameLabel = null!;

    /// <summary>The label for the survey's status.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every report.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The <c>Rows/SurveyLabel</c> node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Label _surveyLabel = null!;

    /// <summary>The button that starts or cancels the survey.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every report.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The <c>Rows/SurveyButton</c> node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Button _surveyButton = null!;

    /// <summary>The label for the peer connection's status.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every status change.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The <c>Rows/PeerLabel</c> node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Label _peerLabel = null!;

    /// <summary>Raised when the player presses the survey button.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the main script start or cancel the survey without the panel knowing about it.</para>
    /// <para>When to use: Subscribe with <c>+=</c>.</para>
    /// <para>Expected outcome: Raised on the main thread, once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Signal]
    public delegate void SurveyToggledEventHandler();

    public override void _Ready()
    {
        _frameLabel = GetNode<Label>("Rows/FrameLabel");
        _surveyLabel = GetNode<Label>("Rows/SurveyLabel");
        _surveyButton = GetNode<Button>("Rows/SurveyButton");
        _peerLabel = GetNode<Label>("Rows/PeerLabel");
        _surveyButton.Pressed += OnSurveyPressed;
        _previousFrameUsec = Time.GetTicksUsec();
    }

    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksUsec();
        double frameMs = (now - _previousFrameUsec) / MicrosecondsPerMillisecond;
        _previousFrameUsec = now;
        _longestFrameMs = Math.Max(_longestFrameMs, frameMs);
        _sinceUpdateMs += frameMs;
        if (_sinceUpdateMs < UpdateIntervalMs)
        {
            return;
        }

        _frameLabel.Text = string.Create(
            CultureInfo.InvariantCulture,
            $"Longest frame: {_longestFrameMs:F1} ms");
        _sinceUpdateMs = 0.0;
        _longestFrameMs = 0.0;
    }

    /// <summary>Shows the survey's status and labels the button by what it will do.</summary>
    /// <remarks>
    /// <para>Purpose: Displays the runner's latest status.</para>
    /// <para>When to use: On each status change, on the main thread.</para>
    /// <para>Expected outcome: The survey label holds the text, and the button offers to cancel while a survey runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ShowSurvey(SurveyStatus status)
    {
        _surveyLabel.Text = status.Text;
        _surveyButton.Text = status.IsRunning ? "Cancel survey" : "Start survey";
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
        _peerLabel.Text = text;
    }

    /// <summary>Forwards a button press as <see cref="SurveyToggled"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the engine's button signal into the panel's own signal.</para>
    /// <para>When to use: Connected once in the ready callback.</para>
    /// <para>Expected outcome: One <see cref="SurveyToggled"/> for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnSurveyPressed() => EmitSignal(SignalName.SurveyToggled);
}
