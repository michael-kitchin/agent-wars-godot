using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Replay;

/// <summary>Joins the replay's rules to the map, the interface and a worker.</summary>
/// <remarks>
/// <para>Purpose: Runs a <see cref="ReplaySequence"/>. It reads frames on a worker, one at a time, shows a step on the map and the chrome, and plays the animation into a step with a <see cref="TurnAnimation"/>. It decides nothing about steps: the sequence does.</para>
/// <para>When to use: The replay screen makes one and calls <see cref="Process"/> every frame and a command method for each press.</para>
/// <para>Expected outcome: The screen shows the step that the sequence says, and <see cref="Changed"/> is raised each time the position changes.</para>
/// <para>Exceptions: None. A frame that cannot be read ends playing, keeps the last good turn on screen and shows a toast.</para>
/// </remarks>
internal sealed class ReplayPlayer
{
    /// <summary>The sentence of the toast when a turn cannot be read, as in the Electron build.</summary>
    public const string FailedToast = "That turn could not be loaded.";

    /// <summary>The rules.</summary>
    private readonly ReplaySequence _sequence;

    /// <summary>Reads the frames.</summary>
    private readonly ReplayFrames _frames;

    /// <summary>The map that shows the boards.</summary>
    private readonly MatchMap _map;

    /// <summary>The interface, for the dice chips and the toast.</summary>
    private readonly MatchChrome _chrome;

    /// <summary>Shows a frame's view in the interface.</summary>
    private readonly Action<ReplayFrame> _updateChrome;

    /// <summary>The read that runs on the worker, or null.</summary>
    private Task<ReplayFrame>? _read;

    /// <summary>The step that the running read is for.</summary>
    private int _readStep;

    /// <summary>The last frame that was read, which waits for its hold to end.</summary>
    private (int Step, ReplayFrame Frame)? _ready;

    /// <summary>The animation that runs, or null.</summary>
    private TurnAnimation? _animation;

    /// <summary>The frame that the running animation leads into.</summary>
    private ReplayFrame? _animated;

    /// <summary>The board that the map shows.</summary>
    private MapBoard? _onMap;

    /// <summary>The position that was last announced.</summary>
    private ReplayPosition _announced;

    /// <summary>Whether Follow units is on.</summary>
    private bool _follow;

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
    public ReplayPlayer(ReplayFrames frames, int step, MatchMap map, MatchChrome chrome, Action<ReplayFrame> updateChrome)
    {
        _frames = frames;
        _map = map;
        _chrome = chrome;
        _updateChrome = updateChrome;
        _sequence = new ReplaySequence(frames.Turns.Length, step);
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

    /// <summary>The position of the replay.</summary>
    public ReplayPosition Position => _sequence.Position;

    /// <summary>Whether Follow units is on.</summary>
    /// <remarks>
    /// <para>Purpose: Switching it on fits the map to the visible units at once. While on, the map is fitted after every shown step and after each animation.</para>
    /// <para>When to use: When the toggle is pressed.</para>
    /// <para>Expected outcome: The camera never moves by itself otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Follow
    {
        get => _follow;
        set
        {
            _follow = value;
            if (value && _onMap is not null)
            {
                _map.FrameUnits(_onMap);
            }
        }
    }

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
        _map.Show(frame.Board, look);
        _onMap = frame.Board;
        _updateChrome(frame);
    }

    /// <summary>Goes to a step at once.</summary>
    /// <remarks>
    /// <para>Purpose: Rewind, the step buttons and Fast forward show the turn without an animation.</para>
    /// <para>When to use: When one of them is pressed. It is ignored while playing or loading.</para>
    /// <para>Expected outcome: The step loads and is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public void GoTo(int step)
    {
        _sequence.GoTo(step);
        Announce();
    }

    /// <summary>Starts playing, or asks playing to stop after this turn.</summary>
    /// <remarks>
    /// <para>Purpose: The one button is Play, and Pause while playing.</para>
    /// <para>When to use: When Play or Pause is pressed.</para>
    /// <para>Expected outcome: Playing starts, or stops when the running hold or animation ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void TogglePlay()
    {
        if (_sequence.Position.IsPlaying)
        {
            _sequence.RequestStop();
        }
        else
        {
            _sequence.Play();
        }

        Announce();
    }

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
        PollRead();
        if (_animation is not null && _animated is { } leadingTo && _animation.Advance(delta))
        {
            EndAnimation(leadingTo);
        }

        Handle(_sequence.Tick(delta * 1000.0));
        StartRead();
        Announce();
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
        _animation?.Stop();
        _animation = null;
        _animated = null;
        _read = null;
        _ready = null;
    }

    /// <summary>Takes the frame of a finished read.</summary>
    /// <remarks>
    /// <para>Purpose: A read that failed ends playing, keeps the last good turn on screen and shows the toast. A read for a step that is no longer wanted is dropped by the sequence.</para>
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
            GameLog.Info("A recorded turn could not be read ({0})", read.Exception?.GetBaseException().GetType().Name ?? "canceled");
            if (_sequence.WantedStep == step)
            {
                _chrome.Toast(FailedToast);
            }

            _sequence.StepFailed(step);
            return;
        }

        ReplayFrame frame = read.Result;
        _ready = (step, frame);
        Handle(_sequence.StepLoaded(step, frame.Script is not null && frame.StartBoard is not null));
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
        ReplayFrames frames = _frames;
        _read = Task.Run(() => frames.Read(wanted));
    }

    /// <summary>Does what a change of the sequence asks.</summary>
    /// <remarks>
    /// <para>Purpose: Shows a step, or starts the animation into it.</para>
    /// <para>When to use: After the sequence gave a change.</para>
    /// <para>Expected outcome: The map and the interface show the step.</para>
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
        if (change.Kind == ReplayChangeKind.Animate)
        {
            StartAnimation(ready.Frame);
        }
        else
        {
            ShowStep(ready.Frame);
        }
    }

    /// <summary>Shows a step for good.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the board and the top bar and fits the camera when Follow units is on.</para>
    /// <para>When to use: When a step is shown without an animation.</para>
    /// <para>Expected outcome: The map and the interface show the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    private void ShowStep(ReplayFrame frame)
    {
        _animation?.Stop();
        _animation = null;
        _animated = null;
        PutOnMap(frame.Board);
        _updateChrome(frame);
        FitWhenFollowing(frame);
    }

    /// <summary>Starts the animation into a step.</summary>
    /// <remarks>
    /// <para>Purpose: The label, the top bar and the field change to the new turn at once. The animation starts from the newest snapshot of the turn before, which is not the board on the map after a battle turn, so that board is drawn first.</para>
    /// <para>When to use: When the sequence says Animate.</para>
    /// <para>Expected outcome: The animation runs until <see cref="EndAnimation"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame of the step that the animation leads into.</param>
    private void StartAnimation(ReplayFrame frame)
    {
        _updateChrome(frame);
        PutOnMap(frame.StartBoard!);
        _animation = new TurnAnimation(_map, _chrome.Chips, frame.Script!, frame.StartBoard!);
        _animated = frame;
    }

    /// <summary>Ends the running animation and shows the board that it led into.</summary>
    /// <remarks>
    /// <para>Purpose: The moments of an animation draw only units, lines and marks, so the new board brings the territory and the damage.</para>
    /// <para>When to use: When the animation reports that it is over.</para>
    /// <para>Expected outcome: The sequence goes on with its hold, and the camera follows the units when asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame that the animation led into.</param>
    private void EndAnimation(ReplayFrame frame)
    {
        _animation?.Stop();
        _animation = null;
        _animated = null;
        PutOnMap(frame.Board);
        _sequence.AnimationEnded();
        FitWhenFollowing(frame);
    }

    /// <summary>Draws a board on the map unless it is there already.</summary>
    /// <remarks>
    /// <para>Purpose: Saves the work of drawing the same board twice.</para>
    /// <para>When to use: When a step or an animation needs a board.</para>
    /// <para>Expected outcome: The map shows the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    private void PutOnMap(MapBoard board)
    {
        if (!ReferenceEquals(_onMap, board))
        {
            _map.Show(board, null);
            _onMap = board;
        }
    }

    /// <summary>Fits the camera to the visible units when Follow units is on.</summary>
    /// <remarks>
    /// <para>Purpose: The camera never moves by itself otherwise.</para>
    /// <para>When to use: After a step is shown and after an animation.</para>
    /// <para>Expected outcome: The camera targets the units of the frame's board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    private void FitWhenFollowing(ReplayFrame frame)
    {
        if (_follow)
        {
            _map.FrameUnits(frame.Board);
        }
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
