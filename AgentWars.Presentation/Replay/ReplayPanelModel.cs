using System.Globalization;

namespace AgentWars.Presentation.Replay;

/// <summary>What the replay panel shows: its label, which controls work, and every name and tip.</summary>
/// <remarks>
/// <para>Purpose: Ports the rendering rules of <c>replayPanel.ts</c> and the names and tips of <c>index.html</c>, so the screen decides nothing. Where Electron says turn, the port says step, because its timeline holds battle beats as well as turns.</para>
/// <para>When to use: Built for every redraw of the panel from the sequence's position.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReplayPanelModel
{
    /// <summary>The name of the Follow units button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Follow units".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FollowName = "Follow units";

    /// <summary>The tip of the Follow units button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FollowTip = "Fit the map to the visible units on every step. Click again to stop.";

    /// <summary>The name of the Rewind button.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Rewind to the first step".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RewindName = "Rewind to the first step";

    /// <summary>The tip of the Rewind button.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RewindTip = "Go to the first step.";

    /// <summary>The name of the Step back button.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Step back".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepBackName = "Step back";

    /// <summary>The tip of the Step back button.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepBackTip = "Go back one step.";

    /// <summary>The name of the Step forward button.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Step forward".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepForwardName = "Step forward";

    /// <summary>The tip of the Step forward button.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepForwardTip = "Go forward one step.";

    /// <summary>The name of the Fast forward button.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Fast forward to the last step".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FastForwardName = "Fast forward to the last step";

    /// <summary>The tip of the Fast forward button.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FastForwardTip = "Go to the last step.";

    /// <summary>The name of the step field and of the slider.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Step".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepName = "Step";

    /// <summary>The tip of the step field.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepFieldTip = "Type a step number and press Enter to go to that step.";

    /// <summary>The tip of the slider.</summary>
    /// <remarks>
    /// <para>Purpose: The timeline counts turns and battle beats, so the panel says step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SliderTip = "Drag to a step. The map follows the thumb.";

    /// <summary>The tip of the grip that moves the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string GripTip = "Drag to move this panel.";

    /// <summary>The label of the replay, such as "Replay · Step 12 of 60".</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>replayLabel</c>. It names the place of the shown step and the number of steps.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A text with a middle dot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Label { get; init; }

    /// <summary>The number that the step field shows when it is not being edited.</summary>
    /// <remarks>
    /// <para>Purpose: The shown step's place, counted from 1.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: Digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string StepText { get; init; }

    /// <summary>The slider's largest value.</summary>
    /// <remarks>
    /// <para>Purpose: The slider has one stop for each step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: The step count minus 1, and never below 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int SliderMax { get; init; }

    /// <summary>The slider's value while no drag pins it.</summary>
    /// <remarks>
    /// <para>Purpose: The shown step.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int SliderValue { get; init; }

    /// <summary>Whether Rewind and Step back work.</summary>
    /// <remarks>
    /// <para>Purpose: Enabled state.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: See <see cref="ReplayPosition.CanStepBack"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanStepBack { get; init; }

    /// <summary>Whether Step forward and Fast forward work.</summary>
    /// <remarks>
    /// <para>Purpose: Enabled state.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: See <see cref="ReplayPosition.CanStepForward"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanStepForward { get; init; }

    /// <summary>Whether Play or Pause works.</summary>
    /// <remarks>
    /// <para>Purpose: Enabled state.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: See <see cref="ReplayPosition.CanPlay"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanPlay { get; init; }

    /// <summary>Whether the slider and the turn field work.</summary>
    /// <remarks>
    /// <para>Purpose: Enabled state.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: See <see cref="ReplayPosition.CanSeek"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanSeek { get; init; }

    /// <summary>Whether the button shows Pause and not Play.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the glyph.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: True while the replay plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ShowsPause { get; init; }

    /// <summary>The name of the Play or Pause button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's text, "Play" or "Pause".</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string PlayName { get; init; }

    /// <summary>The tip of the Play or Pause button.</summary>
    /// <remarks>
    /// <para>Purpose: Says what Play does. Pause says "Stop after this step."</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string PlayTip { get; init; }

    /// <summary>The name of the expand button.</summary>
    /// <remarks>
    /// <para>Purpose: It shows or hides the slider's row.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: The text for the open or the closed state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ExpandName { get; init; }

    /// <summary>The tip of the expand button.</summary>
    /// <remarks>
    /// <para>Purpose: It shows or hides the slider's row.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: The text for the open or the closed state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ExpandTip { get; init; }

    /// <summary>Builds the model of the panel.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that turns the replay's position into what the panel shows.</para>
    /// <para>When to use: On every redraw.</para>
    /// <para>Expected outcome: A model. The label reads "Replay · Step 0 of 0" when there are no steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="position">Where the replay stands.</param>
    /// <param name="isExpanded">Whether the slider's row is open.</param>
    /// <param name="thumb">The step that the slider chose and that still loads, or null. The thumb and the field stay on it, as in the reference, while the label names the step on screen.</param>
    public static ReplayPanelModel Of(ReplayPosition position, bool isExpanded, int? thumb = null)
    {
        int count = Math.Max(0, position.StepCount);
        int PlaceOf(int index) => count == 0 ? 0 : Math.Clamp(index, 0, count - 1) + 1;
        return new ReplayPanelModel
        {
            Label = string.Create(CultureInfo.InvariantCulture, $"Replay · {StepName} {PlaceOf(position.Index)} of {count}"),
            StepText = PlaceOf(thumb ?? position.Index).ToString(CultureInfo.InvariantCulture),
            SliderMax = Math.Max(0, position.StepCount - 1),
            SliderValue = thumb ?? position.Index,
            CanStepBack = position.CanStepBack,
            CanStepForward = position.CanStepForward,
            CanPlay = position.CanPlay,
            CanSeek = position.CanSeek,
            ShowsPause = position.IsPlaying,
            PlayName = position.IsPlaying ? "Pause" : "Play",
            PlayTip = position.IsPlaying ? "Stop after this step." : "Play the steps forward with their animations.",
            ExpandName = isExpanded ? "Hide the step slider" : "Show the step slider",
            ExpandTip = isExpanded ? "Hide the slider and the step field." : "Show the slider and the step field.",
        };
    }

    /// <summary>Tells whether the result of the match shows with the step that is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: The result belongs to the match, and it shows only with the last step: from the moment its animation starts, after a step, a jump or Fast forward, and in a slider preview of it.</para>
    /// <para>When to use: Whenever a frame is shown.</para>
    /// <para>Expected outcome: True only on the last step of a replay whose match has a result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The place of the step on screen, from 0.</param>
    /// <param name="count">How many steps there are.</param>
    /// <param name="hasResult">Whether the match has a result.</param>
    public static bool ShowsResult(int index, int count, bool hasResult) => hasResult && count > 0 && index == count - 1;
}
