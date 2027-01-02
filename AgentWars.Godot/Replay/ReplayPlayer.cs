using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Replay;

/// <summary>Joins the replay's rules to the map, the interface and a worker.</summary>
/// <remarks>
/// <para>Purpose: Runs a <see cref="ReplaySequence"/>. It reads frames on a worker, one at a time, and hands each one to a <see cref="StepDirector"/> with its plan. It decides nothing about steps: the sequence does.</para>
/// <para>When to use: The replay screen makes one and calls <see cref="Process"/> every frame and a command method for each press.</para>
/// <para>Expected outcome: The screen shows the step that the sequence says, and <see cref="Changed"/> is raised each time the position changes.</para>
/// <para>Exceptions: None. A frame that cannot be read, or a battle that cannot be shown, ends playing, keeps the last good step on screen and shows a toast.</para>
/// </remarks>
internal sealed class ReplayPlayer
{
    /// <summary>The rules.</summary>
    private readonly ReplaySequence _sequence;

    /// <summary>Reads the frames.</summary>
    private readonly IReplayFrameSource _frames;

    /// <summary>The map, for the sight lines of a turn that will play.</summary>
    private readonly MatchMap _map;

    /// <summary>The interface, for the toast.</summary>
    private readonly MatchChrome _chrome;

    /// <summary>Puts the steps on the screen.</summary>
    private readonly StepDirector _director;

    /// <summary>The last frame that was shown in full, which a failed battle goes back to.</summary>
    private ReplayFrame? _good;

    /// <summary>The read that runs on the worker, or null.</summary>
    private Task<ReplayFrame>? _read;

    /// <summary>The step that the running read is for.</summary>
    private int _readStep;

    /// <summary>The last frame that was read, which waits for its hold to end.</summary>
    private (int Step, ReplayFrame Frame)? _ready;

    /// <summary>The position that was last announced.</summary>
    private ReplayPosition _announced;

    /// <summary>The schedule of the slider's previews.</summary>
    private readonly SliderPreview _preview = new();

    /// <summary>The step that a released drag or a key chose and that waits for a running load, or null.</summary>
    private int? _chosen;

    /// <summary>Whether the slider asked for the step that loads, and not a button or the field.</summary>
    private bool _isFromSlider;

    /// <summary>The time since the player started, in milliseconds, which the preview schedule reads.</summary>
    private double _nowMs;

    /// <summary>Creates a player.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the parts. The first frame is shown with <see cref="ShowFirst"/>.</para>
    /// <para>When to use: Once for each open recording.</para>
    /// <para>Expected outcome: A player on the given step with nothing running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frames">Reads the frames.</param>
    /// <param name="step">The step that is on screen first, counted from 0.</param>
    /// <param name="map">The map.</param>
    /// <param name="chrome">The interface.</param>
    /// <param name="updateChrome">Shows a frame's view in the interface.</param>
    /// <param name="past">The stage of past battles, or null where no step is a beat.</param>
    public ReplayPlayer(IReplayFrameSource frames, int step, MatchMap map, MatchChrome chrome, Action<ReplayFrame> updateChrome, PastBattleStage? past = null)
    {
        _frames = frames;
        _map = map;
        _chrome = chrome;
        _director = new StepDirector(map, chrome, past) { ShowChrome = updateChrome, ShowOwnEnd = frame => OwnEndReached?.Invoke(frame), Completed = StepDone };
        _sequence = new ReplaySequence(frames.Steps.Length, step);
        _announced = _sequence.Position;
    }

    /// <summary>Raised when the position, and so the panel, changed.</summary>
    /// <remarks>
    /// <para>Purpose: The screen draws the panel from <see cref="Position"/>.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised after a press, a loaded step and the end of playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Changed;

    /// <summary>Raised when the last step's own battle is to say how it ended.</summary>
    /// <remarks>
    /// <para>Purpose: No later step can put up that battle's result and its last losses.</para>
    /// <para>When to use: The replay over a match listens. A recording shows no updates.</para>
    /// <para>Expected outcome: Raised once each time the step shows, after its last beat when Play runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReplayFrame>? OwnEndReached;

    /// <summary>The position of the replay.</summary>
    public ReplayPosition Position => _sequence.Position;

    /// <summary>The step that the slider chose and that is not on screen yet.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sliderThumbPinned</c>. The thumb stays where a key or a release put it while the steps behind it load, so a held key keeps moving it.</para>
    /// <para>When to use: For every redraw of the panel.</para>
    /// <para>Expected outcome: A step, or null when the thumb belongs on the step on screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? ThumbStep => _isFromSlider ? _chosen ?? _sequence.WantedStep : null;

    /// <summary>Whether Follow units is on.</summary>
    /// <remarks>
    /// <para>Purpose: Switching it on fits the map to the visible units at once. While on, the map is fitted after every shown step and after each animation.</para>
    /// <para>When to use: When the toggle is pressed.</para>
    /// <para>Expected outcome: The camera never moves by itself otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Follow
    {
        get => _director.Follow;
        set => _director.Follow = value;
    }

    /// <summary>Gets whether the first step is on screen, or could not be shown.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot of a recording that opens on a beat waits for the battle's scene.</para>
    /// <para>When to use: After <see cref="ShowFirst"/>.</para>
    /// <para>Expected outcome: False until the first run has ended, and true from then on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasOpened { get; private set; }

    /// <summary>Shows the frame that opens the recording.</summary>
    /// <remarks>
    /// <para>Purpose: The first picture frames the camera as a watched match's first view and honors the <c>look</c> option.</para>
    /// <para>When to use: Once, before the first <see cref="Process"/>.</para>
    /// <para>Expected outcome: The map and the interface show the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="look">The hex that the <c>look</c> option names, or null.</param>
    public void ShowFirst(ReplayFrame frame, HexCell? look)
    {
        // A recording that opens on a beat has no world map yet, and the camera goes back to that map after the battle.
        if (!frame.Step.IsBeat || !_map.IsDrawn)
        {
            _director.Open(frame.Board, look);
        }

        _director.Run(frame, StepPlans.For(frame, _director.Shown, false, true, IsLast(frame)));
    }

    /// <summary>Goes to a step at once.</summary>
    /// <remarks>
    /// <para>Purpose: Rewind, the step buttons and Fast forward show the step without an animation.</para>
    /// <para>When to use: When one of them is pressed. It is ignored while playing or loading.</para>
    /// <para>Expected outcome: The step loads and is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public void GoTo(int step)
    {
        _isFromSlider = false;
        _sequence.GoTo(step);
        Announce();
    }

    /// <summary>Starts a drag of the slider.</summary>
    /// <remarks>
    /// <para>Purpose: The drag previews each step it passes, at most one start every 250 ms.</para>
    /// <para>When to use: When the thumb is pressed.</para>
    /// <para>Expected outcome: The drag is known, with the step on screen as its origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void SliderPressed()
    {
        _chosen = null;
        _isFromSlider = false;
        _preview.Press(_sequence.Position.Index);
    }

    /// <summary>Moves the thumb of a drag.</summary>
    /// <remarks>
    /// <para>Purpose: The latest position is the one the preview schedule heads for.</para>
    /// <para>When to use: When the thumb moves during a drag.</para>
    /// <para>Expected outcome: A preview of the step starts when the schedule allows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step under the thumb.</param>
    public void SliderMoved(int step) => _preview.Move(step);

    /// <summary>Lets go of the thumb.</summary>
    /// <remarks>
    /// <para>Purpose: A press without a move changes nothing. Otherwise the chosen step is shown after a preview that is still loading, and the one that waits behind it is dropped. That holds also for the step where the drag began.</para>
    /// <para>When to use: When the thumb is released.</para>
    /// <para>Expected outcome: The chosen step is on screen once the loads are over.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void SliderReleased()
    {
        SliderRelease release = _preview.Release();
        _chosen = release.Step;
        _isFromSlider = true;
        ShowChosenWhenFree();
        Announce();
    }

    /// <summary>Goes to the step that the slider's keys chose.</summary>
    /// <remarks>
    /// <para>Purpose: Arrow keys, Home, End, Page Up and Page Down move the focused slider directly, with no previews. A key that comes while an earlier step still loads is not lost: the newest step is shown next.</para>
    /// <para>When to use: When a key changed the slider's value.</para>
    /// <para>Expected outcome: The step loads and is shown, and the thumb stays on it until then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public void SliderKeyed(int step)
    {
        if (_sequence.Position.IsPlaying)
        {
            return;
        }

        _chosen = step;
        _isFromSlider = true;
        ShowChosenWhenFree();
        Announce();
    }

    /// <summary>Whether the recording plays over and over by itself, which a frame-time measurement needs.</summary>
    /// <remarks>
    /// <para>Purpose: With <see cref="LoopStep"/>, Process starts playing from that step and, at the last step, goes back to it and plays again.</para>
    /// <para>When to use: Only for a measurement.</para>
    /// <para>Expected outcome: The recording never stays stopped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Loops { get; set; }

    /// <summary>The step that a looping recording starts again from.</summary>
    /// <remarks>
    /// <para>Purpose: The first measured step.</para>
    /// <para>When to use: With <see cref="Loops"/>.</para>
    /// <para>Expected outcome: The step that playing starts from.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int LoopStep { get; set; }

    /// <summary>Starts playing, or asks playing to stop after this step.</summary>
    /// <remarks>
    /// <para>Purpose: The one button is Play, and Pause while playing.</para>
    /// <para>When to use: When Play or Pause is pressed.</para>
    /// <para>Expected outcome: Playing starts, or stops when the running hold or animation ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void TogglePlay()
    {
        _isFromSlider = false;
        if (_sequence.Position.IsPlaying)
        {
            _sequence.RequestStop();
            _director.Hurry();
        }
        else
        {
            _sequence.Play();
        }

        Announce();
    }

    /// <summary>Notes that the step being shown put up an update or messages.</summary>
    /// <remarks>
    /// <para>Purpose: Play waits long enough for them to be read.</para>
    /// <para>When to use: When the interface shows a popup for a step.</para>
    /// <para>Expected outcome: See <see cref="ReplaySequence.PopupShown"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void PopupShown() => _sequence.PopupShown();

    /// <summary>Moves the work on.</summary>
    /// <remarks>
    /// <para>Purpose: Polls the worker, runs the animation and counts the hold, in that order.</para>
    /// <para>When to use: Every frame.</para>
    /// <para>Expected outcome: A finished read, the animation and the hold are handled, and the next read starts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Process(double delta)
    {
        _nowMs += delta * 1000.0;
        PollRead();
        if (_preview.IsDragging && _preview.Next(_nowMs) is { } previewed)
        {
            _sequence.Preview(previewed);
            if (_sequence.WantedStep != previewed)
            {
                _preview.Finished();
            }
        }

        ShowChosenWhenFree();
        _director.Advance(delta);

        Handle(_sequence.Tick(delta * 1000.0));
        KeepLooping();
        StartRead();
        Announce();
    }

    /// <summary>Starts playing from the loop's first step, and again when the recording has ended.</summary>
    /// <remarks>
    /// <para>Purpose: A measurement plays the steps by itself for as long as it measures.</para>
    /// <para>When to use: Every frame, after the sequence has moved on.</para>
    /// <para>Expected outcome: Nothing changes unless <see cref="Loops"/> is set and the player is idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void KeepLooping()
    {
        ReplayPosition now = _sequence.Position;
        if (!Loops || now.IsPlaying || now.IsBusy || _sequence.WantedStep is not null || _director.IsBusy)
        {
            return;
        }

        if (now.Index != LoopStep)
        {
            _sequence.GoTo(LoopStep);
        }
        else if (now.CanPlay)
        {
            _sequence.Play();
        }
    }

    /// <summary>Stops the animation and drops the work that runs.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving the replay clears the playback from the map and the chips, and a read that ends later is never used.</para>
    /// <para>When to use: When the screen closes.</para>
    /// <para>Expected outcome: Nothing of the replay is left on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        _director.Stop();
        _read = null;
        _ready = null;
    }

    /// <summary>Takes the frame of a finished read.</summary>
    /// <remarks>
    /// <para>Purpose: A read that failed ends playing, keeps the last good step on screen and shows the toast. A read for a step that is no longer wanted is dropped by the sequence.</para>
    /// <para>When to use: Every frame.</para>
    /// <para>Expected outcome: The sequence knows that the step loaded or failed.</para>
    /// <para>Exceptions: None. Only the type of an error is logged, because its message can quote the file.</para>
    /// </remarks>
    private void PollRead()
    {
        if (_read is not { IsCompleted: true } read)
        {
            return;
        }

        int step = _readStep;
        _read = null;
        if (read.IsFaulted || read.IsCanceled)
        {
            GameLog.Info("A recorded step could not be read ({0})", TaskFaults.NameOf(read, "canceled"));
            if (_sequence.WantedStep == step)
            {
                _chrome.Toast(ReplayAvailability.StepFailed);
            }

            _sequence.StepFailed(step);
            FinishPreview();
            return;
        }

        ReplayFrame frame = read.Result;
        _ready = (step, frame);
        if (_sequence.Position.IsPlaying && frame.Script is not null && !frame.Sights.IsEmpty)
        {
            _map.PrepareSights(frame.Sights);
        }

        Handle(_sequence.StepLoaded(step, Plan(frame, _sequence.Position.IsPlaying).TakesTime));
        FinishPreview();
    }

    /// <summary>Tells the preview schedule that the preview it started has ended.</summary>
    /// <remarks>
    /// <para>Purpose: The next preview may start once nothing is wanted any more.</para>
    /// <para>When to use: After a read finished, with or without success.</para>
    /// <para>Expected outcome: The schedule is free again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FinishPreview()
    {
        if (_preview.IsRunning && _sequence.WantedStep is null)
        {
            _preview.Finished();
        }
    }

    /// <summary>Shows the step that a released drag or a key chose, once no preview is loading.</summary>
    /// <remarks>
    /// <para>Purpose: Letting go waits for a preview that is still loading and then shows the chosen step.</para>
    /// <para>When to use: After a release and every frame.</para>
    /// <para>Expected outcome: The chosen step is wanted, or already on screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ShowChosenWhenFree()
    {
        if (_chosen is { } chosen && !_preview.IsRunning && _sequence.WantedStep is null)
        {
            _chosen = null;
            _sequence.Preview(chosen);
        }
    }

    /// <summary>Starts a read when the sequence wants a step that is neither loaded nor loading.</summary>
    /// <remarks>
    /// <para>Purpose: At most one read runs at a time, on a worker, so the main thread never builds a frame.</para>
    /// <para>When to use: Every frame.</para>
    /// <para>Expected outcome: A read runs for the wanted step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void StartRead()
    {
        if (_read is not null || _sequence.WantedStep is not { } wanted || _ready is { } known && known.Step == wanted)
        {
            return;
        }

        _readStep = wanted;
        _read = _frames.ReadAsync(wanted, CancellationToken.None);
    }

    /// <summary>Does what a change of the sequence asks.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the step to the director with its plan.</para>
    /// <para>When to use: After the sequence gave a change.</para>
    /// <para>Expected outcome: The director shows the step, with its animations while playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="change">The change.</param>
    private void Handle(ReplayChange change)
    {
        if (!change.IsChange || _ready is not { } ready || ready.Step != change.Step)
        {
            return;
        }

        _ready = null;
        _director.Run(ready.Frame, Plan(ready.Frame, change.Kind == ReplayChangeKind.Animate));
    }

    /// <summary>Makes the plan of a frame from what is on screen. A slider drag and reduced motion cut.</summary>
    private StepPlan Plan(ReplayFrame frame, bool playing) =>
        StepPlans.For(frame, _director.Shown, playing, _preview.IsDragging || AgentWars.Godot.Chrome.MotionSetting.Reduced, IsLast(frame));

    /// <summary>Tells whether a frame is that of the last step.</summary>
    private bool IsLast(ReplayFrame frame) => _frames.Steps[^1] == frame.Step;

    /// <summary>Lets the sequence go on after a step was shown, or goes back to the last good step.</summary>
    private void StepDone(ReplayFrame frame, bool shown)
    {
        HasOpened = true;
        if (shown)
        {
            _good = frame;
            if (_sequence.IsAnimating)
            {
                _sequence.AnimationEnded();
            }

            return;
        }

        _chrome.Toast(ReplayAvailability.StepFailed);
        if (_good is { } good && good.Step != frame.Step)
        {
            _sequence.ShowFailed(_frames.Steps.IndexOf(good.Step));
            _director.Run(good, Plan(good, false));
        }
        else if (_sequence.Position.IsPlaying)
        {
            _sequence.ShowFailed(_sequence.Position.Index);
        }

        FinishPreview();
    }

    /// <summary>Raises <see cref="Changed"/> when the position differs from the last one announced.</summary>
    /// <remarks>
    /// <para>Purpose: The panel redraws for every change, and only then.</para>
    /// <para>When to use: After a press and every frame.</para>
    /// <para>Expected outcome: One event for each change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Announce()
    {
        ReplayPosition now = _sequence.Position;
        if (now != _announced)
        {
            _announced = now;
            Changed?.Invoke();
        }
    }
}
