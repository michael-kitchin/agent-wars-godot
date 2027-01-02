namespace AgentWars.Presentation.Replay;

/// <summary>The state machine of a replay: which step shows, which one to load, and how playing goes on.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>replayPlayback.ts</c> and the step rules of <c>replayNavigation.ts</c> as a plain class that is told what happened and says what is wanted. It owns no task, no timer and no thread, so tests pass it elapsed milliseconds and never wait. While playing, the next step is wanted as soon as the hold begins, so that its load hides inside the hold. The step changes when the hold is over and the step is loaded.</para>
/// <para>When to use: One for each open replay, driven from one thread: the client's frame loop.</para>
/// <para>Expected outcome: <see cref="WantedStep"/> says what to load, and each call that can change the screen returns a <see cref="ReplayChange"/>.</para>
/// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a step count below 1 or an index outside it.</para>
/// </remarks>
/// <param name="stepCount">How many steps the replay has.</param>
/// <param name="index">The step on screen.</param>
public sealed class ReplaySequence(int stepCount, int index)
{
    /// <summary>How long each step is held while playing, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>REPLAY_PLAYBACK_DWELL_MS</c>.</para>
    /// <para>When to use: By tests and by the hold.</para>
    /// <para>Expected outcome: 500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double HoldMs = 500;

    /// <summary>The least time that Play leaves a step's update or messages on screen, in milliseconds.</summary>
    public const double ReadMs = 3000;

    /// <summary>The part of the playing loop that the sequence is in.</summary>
    private enum Stage
    {
        /// <summary>Not playing.</summary>
        Idle,

        /// <summary>Holding the shown turn, and then waiting for the next one to load.</summary>
        Holding,

        /// <summary>Running the animation into the shown turn.</summary>
        Animating,
    }

    /// <summary>The step on screen.</summary>
    private int _index = CheckedIndex(stepCount, index);

    /// <summary>The step to load, or null.</summary>
    private int? _wanted;

    /// <summary>Whether the replay plays on by itself.</summary>
    private bool _playing;

    /// <summary>Whether Pause was pressed.</summary>
    private bool _stopRequested;

    /// <summary>The part of the playing loop.</summary>
    private Stage _stage;

    /// <summary>What is left of the hold, in milliseconds.</summary>
    private double _holdLeft;

    /// <summary>What is left of the time to read the step's popups, in milliseconds.</summary>
    private double _readLeft;

    /// <summary>Whether the wanted step has loaded while playing.</summary>
    private bool _loaded;

    /// <summary>Whether the loaded step has an animation.</summary>
    private bool _loadedHasAnimation;

    /// <summary>Where the replay stands.</summary>
    /// <remarks>
    /// <para>Purpose: The rules of the controls read it.</para>
    /// <para>When to use: For every redraw of the panel.</para>
    /// <para>Expected outcome: A value. A load that a request started makes it busy, and a load that playing started does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReplayPosition Position => new(stepCount, _index, _wanted is not null && !_playing, _playing);

    /// <summary>The step to load now, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The client reads it on each tick and starts a read when it differs from the one that runs. It stays set until the step loaded or failed.</para>
    /// <para>When to use: On each tick.</para>
    /// <para>Expected outcome: A step or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? WantedStep => _wanted;

    /// <summary>Tells whether the animation into the shown turn runs.</summary>
    /// <remarks>
    /// <para>Purpose: The client ticks the animation only then.</para>
    /// <para>When to use: On each tick.</para>
    /// <para>Expected outcome: True between an <see cref="ReplayChangeKind.Animate"/> and <see cref="AnimationEnded"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsAnimating => _stage == Stage.Animating;

    /// <summary>Asks to show a step, as a button or the step field does.</summary>
    /// <remarks>
    /// <para>Purpose: Stepping and jumping show the turn at once, with no animation.</para>
    /// <para>When to use: When a step button, the step field or a released slider asks for a step.</para>
    /// <para>Expected outcome: <see cref="WantedStep"/> names the step. Ignored while playing, while another load is wanted, for the shown step and for a step that does not exist.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public void GoTo(int step)
    {
        if (_playing || _wanted is not null || step == _index || !Exists(step))
        {
            return;
        }

        _wanted = step;
    }

    /// <summary>Shows the step under the slider's thumb.</summary>
    /// <remarks>
    /// <para>Purpose: Like <see cref="GoTo"/>, except that it also works while another preview loads. Asking for the shown step takes the wanted step back.</para>
    /// <para>When to use: When the slider's preview schedule starts a preview.</para>
    /// <para>Expected outcome: <see cref="WantedStep"/> names the step, or is null for the shown one. Ignored while playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public void Preview(int step)
    {
        if (_playing || !Exists(step))
        {
            return;
        }

        _wanted = step == _index ? null : step;
    }

    /// <summary>Starts playing.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the shown turn for <see cref="HoldMs"/>, then shows the next one with its animation, and goes on until the last step.</para>
    /// <para>When to use: When Play is pressed.</para>
    /// <para>Expected outcome: Playing, with the next step wanted. Ignored on the last step, while a load is wanted and while already playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Play()
    {
        if (!Position.CanPlay || _playing)
        {
            return;
        }

        _playing = true;
        _stopRequested = false;
        BeginHold();
    }

    /// <summary>Asks playing to stop.</summary>
    /// <remarks>
    /// <para>Purpose: Pause takes effect when the running animation or hold ends, as the tip says: "Stop after this turn."</para>
    /// <para>When to use: When Pause is pressed.</para>
    /// <para>Expected outcome: Playing ends at the end of the hold or the animation. Ignored when not playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void RequestStop()
    {
        if (_playing)
        {
            _stopRequested = true;
        }
    }

    /// <summary>Tells the sequence that the step being shown put up an update or messages.</summary>
    /// <remarks>
    /// <para>Purpose: A beat with nothing to animate would pass in half a second, too soon to read what it shows.</para>
    /// <para>When to use: When the screen shows a popup for a step.</para>
    /// <para>Expected outcome: While playing, the next step waits until <see cref="ReadMs"/> has passed, the time of the animation included. Nothing otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void PopupShown()
    {
        if (_playing)
        {
            _readLeft = ReadMs;
        }
    }

    /// <summary>Tells the sequence that a step has loaded.</summary>
    /// <remarks>
    /// <para>Purpose: Shows a requested step, or lets playing go on when its hold is over.</para>
    /// <para>When to use: When a read finished.</para>
    /// <para>Expected outcome: A change. A result for a step that is no longer wanted gives none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step that loaded.</param>
    /// <param name="hasAnimation">Whether an animation leads into it.</param>
    public ReplayChange StepLoaded(int step, bool hasAnimation)
    {
        if (_wanted != step)
        {
            return ReplayChange.Nothing;
        }

        if (!_playing)
        {
            _index = step;
            _wanted = null;
            return new ReplayChange(ReplayChangeKind.Show, step);
        }

        _loaded = true;
        _loadedHasAnimation = hasAnimation;
        return TryAdvance();
    }

    /// <summary>Tells the sequence that a step could not be loaded.</summary>
    /// <remarks>
    /// <para>Purpose: A step that fails ends playing and leaves the last good step on screen.</para>
    /// <para>When to use: When a read failed.</para>
    /// <para>Expected outcome: The step is no longer wanted, and playing has ended. A failure for a step that is no longer wanted does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step that failed.</param>
    public void StepFailed(int step)
    {
        if (_wanted != step)
        {
            return;
        }

        _wanted = null;
        _loaded = false;
        if (_playing)
        {
            EndPlaying();
        }
    }

    /// <summary>Lets time pass.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the hold. A hold that ends before the load waits for it.</para>
    /// <para>When to use: On each tick, with the milliseconds since the last one.</para>
    /// <para>Expected outcome: A change when the hold is over and the next step is loaded. Nothing when not playing or animating.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="milliseconds">The time that passed.</param>
    public ReplayChange Tick(double milliseconds)
    {
        if (!_playing)
        {
            return ReplayChange.Nothing;
        }

        _readLeft = Math.Max(0, _readLeft - Math.Max(0, milliseconds));
        if (_stage != Stage.Holding)
        {
            return ReplayChange.Nothing;
        }

        _holdLeft = Math.Max(0, _holdLeft - Math.Max(0, milliseconds));
        return TryAdvance();
    }

    /// <summary>Goes back to the step that is still on screen after the shown one could not be.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's scene can fail after its frame was read, and the count must name what is on screen.</para>
    /// <para>When to use: When the screen could not show the step.</para>
    /// <para>Expected outcome: The position is that step, and playing has ended.</para>
    /// <para>Exceptions: None. A step outside the list changes nothing.</para>
    /// </remarks>
    /// <param name="step">The step on screen.</param>
    public void ShowFailed(int step)
    {
        if (!Exists(step))
        {
            return;
        }

        if (_playing)
        {
            EndPlaying();
        }

        _index = step;
    }

    /// <summary>Tells the sequence that the animation has ended.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the next hold, or ends playing on the last step and after a stop request.</para>
    /// <para>When to use: When the running animation is over, or was ended by the screen.</para>
    /// <para>Expected outcome: The state of the playing loop moves on. Ignored when no animation runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void AnimationEnded()
    {
        if (_stage == Stage.Animating)
        {
            AfterShownStep();
        }
    }

    /// <summary>Shows the next step when the hold is over and the step is loaded.</summary>
    /// <remarks>
    /// <para>Purpose: The one place where playing moves on. A stop request ends playing when the hold ends, before the next step shows.</para>
    /// <para>When to use: After a tick or a load while playing.</para>
    /// <para>Expected outcome: A change, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ReplayChange TryAdvance()
    {
        if (_stage != Stage.Holding || _holdLeft > 0 || (_readLeft > 0 && !_stopRequested))
        {
            return ReplayChange.Nothing;
        }

        if (_stopRequested)
        {
            EndPlaying();
            return ReplayChange.Nothing;
        }

        if (!_loaded || _wanted is not { } step)
        {
            return ReplayChange.Nothing;
        }

        _index = step;
        _wanted = null;
        _loaded = false;
        if (_loadedHasAnimation)
        {
            _stage = Stage.Animating;
            return new ReplayChange(ReplayChangeKind.Animate, step);
        }

        AfterShownStep();
        return new ReplayChange(ReplayChangeKind.Show, step);
    }

    /// <summary>Goes on after a step has been shown and its animation is over.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the step, or stops on the last step and after a stop request.</para>
    /// <para>When to use: After an animation, and after a step without one.</para>
    /// <para>Expected outcome: A new hold or the end of playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AfterShownStep()
    {
        if (_stopRequested || _index >= stepCount - 1)
        {
            EndPlaying();
            return;
        }

        BeginHold();
    }

    /// <summary>Starts holding the shown step and wants the next one.</summary>
    /// <remarks>
    /// <para>Purpose: The load of the next step hides inside the hold.</para>
    /// <para>When to use: When playing starts and after each step.</para>
    /// <para>Expected outcome: A full hold, and the next step wanted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void BeginHold()
    {
        _stage = Stage.Holding;
        _holdLeft = HoldMs;
        _wanted = _index + 1;
        _loaded = false;
    }

    /// <summary>Ends playing.</summary>
    /// <remarks>
    /// <para>Purpose: Forgets every part of the playing loop.</para>
    /// <para>When to use: On the last step, after a stop request and after a failed load.</para>
    /// <para>Expected outcome: Not playing, with nothing wanted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void EndPlaying()
    {
        _playing = false;
        _stopRequested = false;
        _readLeft = 0;
        _stage = Stage.Idle;
        _wanted = null;
        _loaded = false;
    }

    /// <summary>Tells whether a step exists.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every request inside the replay.</para>
    /// <para>When to use: By the requests.</para>
    /// <para>Expected outcome: True for 0 up to the step count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    private bool Exists(int step) => step >= 0 && step < stepCount;

    /// <summary>Checks the arguments of the constructor.</summary>
    /// <remarks>
    /// <para>Purpose: A replay has at least one step, and the shown one is among them.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: The index.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a bad count or index.</para>
    /// </remarks>
    /// <param name="count">The step count.</param>
    /// <param name="shown">The shown step.</param>
    private static int CheckedIndex(int count, int shown)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(shown);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(shown, count);
        return shown;
    }
}
