using AgentWars.Core.Geometry;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Replay;

/// <summary>Runs the parts of a <see cref="StepPlan"/> on the screen.</summary>
/// <remarks>
/// <para>Purpose: Owns the order of what happens on the way into a step: the world map's turn animation, the glides into and out of a past battle, and the beats on its scene. It decides nothing about steps or plans.</para>
/// <para>When to use: One for each replay player, which hands it every loaded frame and calls <see cref="Advance"/> each frame.</para>
/// <para>Expected outcome: <see cref="Completed"/> is raised once for each run that was not replaced by a newer one. A newer run takes over from what is on screen.</para>
/// <para>Exceptions: None; a battle that cannot be shown ends its run as failed.</para>
/// </remarks>
/// <param name="map">The world map.</param>
/// <param name="chrome">The interface, for the dice chips.</param>
/// <param name="past">The stage of past battles, or null where no frame is a beat.</param>
internal sealed class StepDirector(MatchMap map, MatchChrome chrome, PastBattleStage? past)
{
    /// <summary>The parts that have not started.</summary>
    private readonly Queue<StepPart> _parts = new();

    /// <summary>The frame of the run, or null when none runs.</summary>
    private ReplayFrame? _frame;

    /// <summary>The plan of the run.</summary>
    private StepPlan? _plan;

    /// <summary>Tells whether the running part is over, or null when none runs.</summary>
    private Func<bool>? _waiting;

    /// <summary>The wait for a battle's scene.</summary>
    private Task? _scene;

    /// <summary>The turn animation that runs, or null.</summary>
    private TurnAnimation? _animation;

    /// <summary>The board that the world map shows.</summary>
    private MapBoard? _onMap;

    /// <summary>Whether the interface has been given the frame of this run.</summary>
    private bool _chromeShown;

    /// <summary>Whether Follow units is on.</summary>
    private bool _follow;

    /// <summary>Gets or sets what shows a frame's view in the interface.</summary>
    public required Action<ReplayFrame> ShowChrome { get; init; }

    /// <summary>Puts up how the last step's own battle ended.</summary>
    public required Action<ReplayFrame> ShowOwnEnd { get; init; }

    /// <summary>Gets or sets what hears that a run ended, with false when its battle could not be shown.</summary>
    public required Action<ReplayFrame, bool> Completed { get; init; }

    /// <summary>Gets the ID of the battle on screen, or null on the world map.</summary>
    public string? Shown => past?.Battle;

    /// <summary>Gets whether a run is going on.</summary>
    public bool IsBusy => _frame is not null;

    /// <summary>Gets or sets whether Follow units is on, which fits the world map to its units after each move.</summary>
    public bool Follow
    {
        get => _follow;
        set
        {
            _follow = value;
            if (!value)
            {
                return;
            }

            if (past?.Covers == true)
            {
                past.FitUnits();
            }
            else if (_onMap is not null)
            {
                map.FrameUnits(_onMap);
            }
        }
    }

    /// <summary>Draws the first board of a playback, with the camera of the <c>look</c> option.</summary>
    /// <remarks>
    /// <para>Purpose: The first picture frames the camera as a watched match's first view.</para>
    /// <para>When to use: Once, before the first run.</para>
    /// <para>Expected outcome: The world map shows the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="look">The hex that the option names, or null.</param>
    public void Open(MapBoard board, HexCell? look)
    {
        map.Show(board, look);
        _onMap = board;
    }

    /// <summary>Starts the run of a plan, in place of any that runs.</summary>
    /// <remarks>
    /// <para>Purpose: A button, key or typed number that comes while an older run goes on takes over from what is on screen.</para>
    /// <para>When to use: For each loaded frame that is to show.</para>
    /// <para>Expected outcome: The parts that take no time are done at once. The rest runs in <see cref="Advance"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="plan">Its plan.</param>
    public void Run(ReplayFrame frame, StepPlan plan)
    {
        StopAnimation();
        _parts.Clear();
        foreach (StepPart part in plan.Parts)
        {
            _parts.Enqueue(part);
        }

        _frame = frame;
        _plan = plan;
        _waiting = null;
        _scene = null;
        _chromeShown = false;
        Pump();
    }

    /// <summary>Drops the animations that have not started, so that the run ends sooner.</summary>
    /// <remarks>
    /// <para>Purpose: Pause lets the running part finish and then shows the step.</para>
    /// <para>When to use: When Pause is pressed.</para>
    /// <para>Expected outcome: The moves between the maps and the picture still happen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Hurry()
    {
        StepPart[] kept = [.. _parts.Where(part => part is not (StepPart.PlayBattleEnd or StepPart.PlayTurn or StepPart.PlayBeat or StepPart.PlayOwnEnd))];
        _parts.Clear();
        foreach (StepPart part in kept)
        {
            _parts.Enqueue(part);
        }
    }

    /// <summary>Moves the run on.</summary>
    /// <remarks>
    /// <para>Purpose: The stage and the animation move only here.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: Finished parts give way to the next.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Advance(double delta)
    {
        past?.Advance(delta);
        if (_animation is not null && _animation.Advance(delta))
        {
            StopAnimation();
            if (_frame is { } frame)
            {
                PutOnMap(frame.Board);
            }
        }

        Pump();
    }

    /// <summary>Drops the run and takes any past battle off the screen at once.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving playback leaves nothing on the map.</para>
    /// <para>When to use: When the playback closes.</para>
    /// <para>Expected outcome: No run, no animation and no past scene.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        StopAnimation();
        _parts.Clear();
        _frame = null;
        _waiting = null;
        _scene = null;
        past?.Leave(StageEntry.Cut);
    }

    /// <summary>Starts parts until one takes time or none is left.</summary>
    private void Pump()
    {
        while (_frame is { } frame)
        {
            if (_animation is not null || _waiting is { } done && !done())
            {
                return;
            }

            _waiting = null;
            if (_scene is { IsFaulted: true })
            {
                _frame = null;
                _parts.Clear();
                _scene = null;
                Completed(frame, false);
                return;
            }

            _scene = null;
            if (_parts.Count == 0)
            {
                _frame = null;
                Completed(frame, true);
                return;
            }

            Begin(frame, _parts.Dequeue());
        }
    }

    /// <summary>Starts one part.</summary>
    private void Begin(ReplayFrame frame, StepPart part)
    {
        if (part != StepPart.PlayBattleEnd)
        {
            GiveChrome(frame);
        }

        StageEntry entry = _plan!.Cuts ? StageEntry.Cut : StageEntry.Glide;
        switch (part)
        {
            case StepPart.PlayBattleEnd when past is not null && frame.BattleEnd is { } end:
                past.PlayEnd(end);
                _waiting = () => !past.IsWorking;
                break;
            case StepPart.PlayOwnEnd when past is not null && frame.OwnBattleEnd is { } own:
                past.PlayEnd(own);
                _waiting = () => !past.IsWorking;
                break;
            case StepPart.ShowOwnEnd:
                ShowOwnEnd(frame);
                break;
            case StepPart.LeaveBattle:
                Leave(frame, entry);
                break;
            case StepPart.PlayTurn:
                Animate(frame);
                break;
            case StepPart.EnterBattle:
                ShowBeat(frame, entry);
                break;
            case StepPart.PlayBeat when past is not null && frame.Battle is { } beat:
                past.Play(beat, WorldOf(frame));
                _waiting = () => !past.IsWorking;
                break;
            case StepPart.Show:
                ShowStep(frame, entry);
                break;
            default:
                break;
        }
    }

    /// <summary>Takes the past battle off the screen, with the board that the world map should reveal under it.</summary>
    private void Leave(ReplayFrame frame, StageEntry entry)
    {
        // A cut to another battle keeps the picture until that battle's scene is ready.
        if (past is null || (entry == StageEntry.Cut && frame.Step.IsBeat && !_parts.Contains(StepPart.PlayTurn)))
        {
            return;
        }

        MapBoard? under = _parts.Contains(StepPart.PlayTurn) ? frame.StartBoard : frame.Step.IsBeat ? null : frame.Board;
        if (under is not null)
        {
            PutOnMap(under);
        }

        past.Leave(entry);
        if (under is not null)
        {
            Fit(under);
        }

        _waiting = () => !past.IsWorking;
    }

    /// <summary>Starts the turn animation on the world map.</summary>
    private void Animate(ReplayFrame frame)
    {
        MapBoard start = frame.StartBoard!;

        // The map stands still here, so a board that looks the same needs no drawing. After an animation that does not hold,
        // because its last picture may show a unit on its way.
        if (_onMap is null || !_onMap.LooksLike(start))
        {
            PutOnMap(start);
        }

        _onMap = start;
        _animation = new TurnAnimation(map, chrome.Chips, frame.Script!, start, frame.Sights);
    }

    /// <summary>Asks the stage for a beat, and waits for it.</summary>
    private void ShowBeat(ReplayFrame frame, StageEntry entry)
    {
        if (past is null || frame.Battle is not { } beat)
        {
            return;
        }

        Task scene = past.ShowAsync(beat, WorldOf(frame), entry);
        _scene = scene;
        _waiting = () => scene.IsCompleted;
    }

    /// <summary>Draws the step.</summary>
    private void ShowStep(ReplayFrame frame, StageEntry entry)
    {
        if (frame.Step.IsBeat)
        {
            ShowBeat(frame, entry);
            return;
        }

        // A battle that still loads would otherwise cover the map later.
        if (past?.Covers == true)
        {
            past.Leave(entry);
        }

        PutOnMap(frame.Board);
        Fit(frame.Board);
    }

    /// <summary>Gives the interface the frame, once for each run.</summary>
    private void GiveChrome(ReplayFrame frame)
    {
        if (!_chromeShown)
        {
            _chromeShown = true;
            ShowChrome(frame);
        }
    }

    /// <summary>The world around a beat.</summary>
    internal static StageWorld WorldOf(ReplayFrame frame) => new(frame.View, frame.Births.IsDefault ? [] : frame.Births);

    /// <summary>Stops the turn animation.</summary>
    private void StopAnimation()
    {
        _animation?.Stop();
        _animation = null;
    }

    /// <summary>Draws a board on the world map unless it is there already.</summary>
    private void PutOnMap(MapBoard board)
    {
        if (!ReferenceEquals(_onMap, board))
        {
            map.Show(board, null);
            _onMap = board;
        }
    }

    /// <summary>Fits the camera to the board's units when Follow units is on.</summary>
    private void Fit(MapBoard board)
    {
        if (_follow)
        {
            map.FrameUnits(board);
        }
    }
}
