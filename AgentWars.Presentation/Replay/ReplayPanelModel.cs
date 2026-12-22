using System.Collections.Immutable;
using System.Globalization;

namespace AgentWars.Presentation.Replay;

/// <summary>What the replay panel shows: its label, which controls work, and every name and tip.</summary>
/// <remarks>
/// <para>Purpose: Ports the rendering rules of <c>replayPanel.ts</c> and the names and tips of <c>index.html</c>, so the screen decides nothing. Only the slider's tip differs from Electron's, because the port's replay opens no dialogs.</para>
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
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Rewind to the first turn".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RewindName = "Rewind to the first turn";

    /// <summary>The tip of the Rewind button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RewindTip = "Go to the first turn.";

    /// <summary>The name of the Step back button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Step back one turn".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepBackName = "Step back one turn";

    /// <summary>The tip of the Step back button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepBackTip = "Go back one turn.";

    /// <summary>The name of the Step forward button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Step forward one turn".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepForwardName = "Step forward one turn";

    /// <summary>The tip of the Step forward button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepForwardTip = "Go forward one turn.";

    /// <summary>The name of the Fast forward button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Fast forward to the last turn".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FastForwardName = "Fast forward to the last turn";

    /// <summary>The tip of the Fast forward button.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FastForwardTip = "Go to the last turn.";

    /// <summary>The name of the turn field and of the slider.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text for a strategic replay.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: "Turn".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TurnName = "Turn";

    /// <summary>The name of the beat field and of the slider inside a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>replayPanel.ts</c> changes only the label, the field and the slider inside a battle.</para>
    /// <para>When to use: By the panel, through <see cref="FieldName"/>.</para>
    /// <para>Expected outcome: "Beat".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BeatName = "Beat";

    /// <summary>The tip of the turn field.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TurnFieldTip = "Type a turn number and press Enter to go to that turn.";

    /// <summary>The tip of the slider.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's tip without its half sentence about dialogs, which the port's replay does not open.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SliderTip = "Drag to a turn. The map follows the thumb.";

    /// <summary>The tip of the grip that moves the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own text.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string GripTip = "Drag to move this panel.";

    /// <summary>The label of the replay, such as "Replay · Turn 12 of 30".</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>replayLabel</c>. It names the shown turn and the last one.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A text with a middle dot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Label { get; init; }

    /// <summary>The accessible name of the field and the slider, "Turn" or "Beat".</summary>
    /// <remarks>
    /// <para>Purpose: The screen reads the word from the model and decides nothing.</para>
    /// <para>When to use: By the panel and the seek row.</para>
    /// <para>Expected outcome: <see cref="TurnName"/> for turns and <see cref="BeatName"/> for beats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string FieldName { get; init; }

    /// <summary>The number that the turn field shows when it is not being edited.</summary>
    /// <remarks>
    /// <para>Purpose: The shown turn.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: Digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string TurnText { get; init; }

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
    /// <para>Purpose: Electron's text. Pause says "Stop after this turn."</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string PlayTip { get; init; }

    /// <summary>The name of the expand button.</summary>
    /// <remarks>
    /// <para>Purpose: It shows or hides the slider's row.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: Electron's text for the open or the closed state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ExpandName { get; init; }

    /// <summary>The tip of the expand button.</summary>
    /// <remarks>
    /// <para>Purpose: It shows or hides the slider's row.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: Electron's text for the open or the closed state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ExpandTip { get; init; }

    /// <summary>Builds the model of the panel.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that turns the replay's position into what the panel shows.</para>
    /// <para>When to use: On every redraw.</para>
    /// <para>Expected outcome: A model. The label reads "Replay · Turn 0 of 0" when there are no turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="position">Where the replay stands.</param>
    /// <param name="turns">The turn number of each step, in order.</param>
    /// <param name="isExpanded">Whether the slider's row is open.</param>
    /// <param name="thumb">The step that the slider chose and that still loads, or null. The thumb and the field stay on it, as in the reference, while the label names the turn on screen.</param>
    /// <param name="noun">What the steps are. Inside a battle they are beats: the label, the field and the slider say Beat, and the button names stay as they are, as in the reference.</param>
    public static ReplayPanelModel Of(ReplayPosition position, ImmutableArray<int> turns, bool isExpanded, int? thumb = null, ReplayNoun noun = ReplayNoun.Turn)
    {
        string word = noun == ReplayNoun.Beat ? BeatName : TurnName;
        int TurnAt(int step) => !turns.IsDefaultOrEmpty && step >= 0 && step < turns.Length ? turns[step] : 0;
        int shown = TurnAt(position.Index);
        int last = turns.IsDefaultOrEmpty ? 0 : turns[^1];
        return new ReplayPanelModel
        {
            Label = string.Create(CultureInfo.InvariantCulture, $"Replay · {word} {shown} of {last}"),
            FieldName = word,
            TurnText = TurnAt(thumb ?? position.Index).ToString(CultureInfo.InvariantCulture),
            SliderMax = Math.Max(0, position.StepCount - 1),
            SliderValue = thumb ?? position.Index,
            CanStepBack = position.CanStepBack,
            CanStepForward = position.CanStepForward,
            CanPlay = position.CanPlay,
            CanSeek = position.CanSeek,
            ShowsPause = position.IsPlaying,
            PlayName = position.IsPlaying ? "Pause" : "Play",
            PlayTip = position.IsPlaying ? "Stop after this turn." : "Play the turns forward with their animations.",
            ExpandName = isExpanded ? "Hide the turn slider" : "Show the turn slider",
            ExpandTip = isExpanded ? "Hide the slider and the turn field." : "Show the slider and the turn field.",
        };
    }

    /// <summary>Tells whether the result of the match shows with the turn that is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: A recording's result belongs to its last turn. It shows whenever that turn is on screen, from the moment its animation starts, after a step, a jump or Fast forward, and in a slider preview of it. It is hidden on every other turn, so a preview of an earlier turn hides it.</para>
    /// <para>When to use: Whenever a frame is shown.</para>
    /// <para>Expected outcome: True only for the last turn of a recording whose last view has a result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shownTurn">The turn on screen.</param>
    /// <param name="turns">The recorded turns, in order.</param>
    /// <param name="hasResult">Whether the view of that turn has a result.</param>
    public static bool ShowsResult(int shownTurn, ImmutableArray<int> turns, bool hasResult) =>
        hasResult && !turns.IsDefaultOrEmpty && shownTurn == turns[^1];
}
