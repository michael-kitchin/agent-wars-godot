using AgentWars.Core.Logging;
using AgentWars.Godot.Play;
using AgentWars.Godot.Replay;
using AgentWars.Host.Clients;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Replay;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>What the replay of a battle's beats needs from the match.</summary>
/// <remarks>
/// <para>Purpose: Names the parts once, so the replay node takes one argument.</para>
/// <para>When to use: Made by <see cref="LiveReplay"/> when it builds the beat replay.</para>
/// <para>Expected outcome: A plain record with every part set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record BeatReplayParts
{
    /// <summary>Gets what the battle screen lets the replay do, or null while no battle host exists.</summary>
    public required Func<BeatReplayLinks?> Links { get; init; }

    /// <summary>Gets the match's session, which sends the requests.</summary>
    public required IMatchSession Session { get; init; }

    /// <summary>Gets the interface over the match.</summary>
    public required MatchChrome Chrome { get; init; }

    /// <summary>Gets the control that the replay panel is added to.</summary>
    public required Control InterfaceRoot { get; init; }

    /// <summary>Gets what hands a held update back to the screen's reader.</summary>
    public required Action<ClientUpdate> Release { get; init; }

    /// <summary>Gets whether the match has ended or the connection closed, so that the host serves no more requests.</summary>
    public required Func<bool> MatchOver { get; init; }

    /// <summary>Gets the update toast and the message window of the steps, or null.</summary>
    public ReplayDialogs? Dialogs { get; init; }

    /// <summary>Gets the newest world view, which names the sides, or null.</summary>
    public Func<AgentWars.Core.Views.MatchView?>? Strategic { get; init; }

    /// <summary>Gets the seat that plays, or null for an observer.</summary>
    public Func<AgentWars.Core.Seats.SeatId?>? Viewer { get; init; }
}

/// <summary>The replay of the beats of the battle on screen.</summary>
/// <remarks>
/// <para>Purpose: Steps through the recorded beats of the open battle with the replay panel, as the turn replay does through turns. It draws on the battle's own scene through <see cref="BeatReplayLinks"/>, and while it is on the live battle waits: no update is applied, no Ready is pressed and Exit Battle is disabled.</para>
/// <para>When to use: One for each match, a child of <see cref="LiveReplay"/>, which stays the one entry point for P, Escape and the menu.</para>
/// <para>Expected outcome: Leaving draws the live battle again with its drafts, then the updates that waited go on in their order. A battle that ends under the replay closes it.</para>
/// <para>Exceptions: None. A beat or list that cannot be read toasts a sentence, and the replay stays off or on the beat that showed.</para>
/// </remarks>
internal sealed partial class BeatReplay : Node
{
    /// <summary>How far the replay has come.</summary>
    private enum Stage
    {
        /// <summary>No replay.</summary>
        Off,

        /// <summary>The list of beats was asked for.</summary>
        Opening,

        /// <summary>The newest beat is being read.</summary>
        Reading,

        /// <summary>The panel is up.</summary>
        On,
    }

    /// <summary>The parts of the match.</summary>
    private readonly BeatReplayParts _parts;

    /// <summary>The updates that wait for the leave, in the order they came.</summary>
    private readonly List<ClientUpdate> _held = [];

    /// <summary>The links of the battle screen while the replay runs.</summary>
    private BeatReplayLinks? _links;

    /// <summary>How far the replay has come.</summary>
    private Stage _stage;

    /// <summary>The source of the beats.</summary>
    private HostBeatSource? _source;

    /// <summary>The wait for the list of beats.</summary>
    private Task<string?>? _opened;

    /// <summary>The wait for the newest beat.</summary>
    private Task<BeatFrame>? _first;

    /// <summary>The rules of the steps.</summary>
    private ReplaySequence? _sequence;

    /// <summary>The read that runs, or null.</summary>
    private Task<BeatFrame>? _read;

    /// <summary>The step that the running read is for.</summary>
    private int _readStep;

    /// <summary>The last frame that was read, which waits for its hold to end.</summary>
    private (int Step, BeatFrame Frame)? _ready;

    /// <summary>Plays the dice of a beat on the scene.</summary>
    private BattlePlayer? _player;

    /// <summary>The panel.</summary>
    private ReplayPanel? _panel;

    /// <summary>The box that holds the panel.</summary>
    private VBoxContainer? _corner;

    /// <summary>The position that was last announced.</summary>
    private ReplayPosition _announced;

    /// <summary>The units on screen, which Follow units frames.</summary>
    private BattleUnitBoard? _board;

    /// <summary>The step under the thumb during a drag.</summary>
    private int _dragStep;

    /// <summary>Whether an ended notice was held, so the battle is over.</summary>
    private bool _battleOver;

    /// <summary>Makes the replay of a match's battles.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the parts of the match.</para>
    /// <para>When to use: Once, when the live replay is built.</para>
    /// <para>Expected outcome: A replay that is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The parts of the match.</param>
    public BeatReplay(BeatReplayParts parts)
    {
        _parts = parts;
        Name = "BeatReplay";
    }

    /// <summary>Gets whether the replay is on, from the moment it is asked for until it is left.</summary>
    public bool On => _stage != Stage.Off;

    /// <summary>Turns the replay on for the battle on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the host for the battle's beats. The live battle waits from here on.</para>
    /// <para>When to use: After <see cref="ReplayAvailability"/> allowed it.</para>
    /// <para>Expected outcome: The request is sent, or nothing happens when no battle is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Start()
    {
        if (_stage != Stage.Off || _parts.Links() is not { } links || links.Shown() is not { } shown)
        {
            return;
        }

        _links = links;
        _battleOver = false;
        _source = new HostBeatSource(_parts.Session, shown.Id);
        _opened = _source.OpenAsync();
        _stage = Stage.Opening;
    }

    /// <summary>Holds a live battle update back while the replay is on.</summary>
    /// <remarks>
    /// <para>Purpose: A beat that arrives must not change the scene under a past beat, so it waits in its order.</para>
    /// <para>When to use: For each battle update that the reader gets.</para>
    /// <para>Expected outcome: True when the update was kept, and it is handed back at the leave. An ended notice closes the replay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public bool Holds(ClientUpdate update)
    {
        if (_stage == Stage.Off)
        {
            return false;
        }

        _held.Add(update);
        _battleOver |= update is BattleArrived { Notice.Ended: true };
        return true;
    }

    /// <summary>Takes an update that may be the host's answer.</summary>
    /// <param name="update">The update.</param>
    public void Take(ClientUpdate update) => _source?.Take(update);

    /// <summary>Leaves the replay and draws the live battle again.</summary>
    /// <remarks>
    /// <para>Purpose: P, Escape, the menu and a battle that ends leave.</para>
    /// <para>When to use: Any time. Nothing happens while the replay is off.</para>
    /// <para>Expected outcome: The live view is drawn with its drafts, and what waited goes on in its order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Leave()
    {
        if (_stage == Stage.Off)
        {
            return;
        }

        _player?.Stop();
        _player = null;
        _panel = null;
        _corner?.QueueFree();
        _corner = null;
        _source?.Close();
        _source = null;
        _sequence = null;
        _opened = null;
        _first = null;
        _read = null;
        _ready = null;
        _board = null;
        _stage = Stage.Off;
        _parts.Dialogs?.Close();
        _links?.RedrawLive();
        _links?.EscapeUsed();
        ClientUpdate[] waiting = [.. _held];
        _held.Clear();
        foreach (ClientUpdate update in waiting)
        {
            _parts.Release(update);
        }
    }

    /// <summary>Moves the work on.</summary>
    /// <remarks>
    /// <para>Purpose: Polls the waits, runs the steps and closes a replay whose battle or match ended.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The replay goes from asking to showing, or gives up with a sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_stage == Stage.Off)
        {
            return;
        }

        if (_parts.MatchOver())
        {
            _parts.Chrome.Toast(ReplayAvailability.EndedUnderReplay);
            Leave();
            return;
        }

        if (_battleOver || _source?.BattleEnded == true || _links?.Scene() is null)
        {
            _parts.Chrome.Toast(ReplayAvailability.BattleEnded);
            Leave();
            return;
        }

        switch (_stage)
        {
            case Stage.Opening when _opened is { IsCompleted: true } opened:
                Opened(opened);
                break;
            case Stage.Reading when _first is { IsCompleted: true } first:
                Begin(first);
                break;
            case Stage.On:
                Step(delta);
                break;
            default:
                break;
        }
    }

    /// <summary>Frees what the replay holds when the match screen goes.</summary>
    public override void _ExitTree() => _source?.Close();

    /// <summary>Handles the answer with the list of beats.</summary>
    private void Opened(Task<string?> opened)
    {
        if (opened.IsFaulted || opened.IsCanceled)
        {
            GameLog.Info("The beats of the battle could not be read ({0})", opened.Exception?.GetBaseException().GetType().Name ?? "canceled");
            GiveUp(_source?.Problem ?? ReplayAvailability.BeatFailed);
        }
        else if (opened.Result is { } sentence)
        {
            GiveUp(sentence);
        }
        else if (_source!.Beats.IsEmpty)
        {
            GiveUp(ReplayAvailability.NoBeats);
        }
        else
        {
            _first = ReadOfAsync(_source.Beats.Length - 1);
            _stage = Stage.Reading;
        }
    }

    /// <summary>Puts the panel up on the newest beat.</summary>
    private void Begin(Task<BeatFrame> first)
    {
        if (first.IsFaulted || first.IsCanceled)
        {
            GameLog.Info("The newest beat could not be read ({0})", first.Exception?.GetBaseException().GetType().Name ?? "canceled");
            GiveUp(_source?.Problem ?? ReplayAvailability.BeatFailed);
            return;
        }

        int last = _source!.Beats.Length - 1;
        _sequence = new ReplaySequence(_source.Beats.Length, last);
        _announced = _sequence.Position;
        _player = _links!.NewPlayer();
        _corner = new VBoxContainer { Name = "BeatReplayCorner", MouseFilter = Control.MouseFilterEnum.Ignore };
        _panel = new ReplayPanel { Follow = ReplayFollow.On, Noun = ReplayNoun.Beat };
        _corner.AddChild(_panel);
        _parts.InterfaceRoot.AddChild(_corner);
        Connect(_panel);
        _stage = Stage.On;
        Draw(first.Result.View);
        ShowPanel();
    }

    /// <summary>Joins the panel's presses to the sequence.</summary>
    private void Connect(ReplayPanel panel)
    {
        panel.RewindPressed += () => GoTo(0);
        panel.StepBackPressed += () => GoTo(_sequence!.Position.Index - 1);
        panel.StepForwardPressed += () => GoTo(_sequence!.Position.Index + 1);
        panel.FastForwardPressed += () => GoTo(_sequence!.Position.StepCount - 1);
        panel.PlayPressed += TogglePlay;
        panel.SliderPressed += step => _dragStep = step;
        panel.SliderMoved += step => _dragStep = step;
        panel.SliderReleased += () => GoTo(_dragStep);
        panel.SliderKeyed += GoTo;
        panel.TurnEntered += GoTo;
        panel.GripDragged += delta => ReplayCorner.Shift += delta;
        panel.FollowToggled += on =>
        {
            ReplayFollow.On = on;
            if (on && _board is not null)
            {
                _links?.Scene()?.FitUnits(_board);
            }
        };
    }

    /// <summary>Goes to a step at once.</summary>
    private void GoTo(int step)
    {
        _sequence?.GoTo(step);
        Announce();
    }

    /// <summary>Starts playing, or asks playing to stop after this beat.</summary>
    private void TogglePlay()
    {
        if (_sequence is null)
        {
            return;
        }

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

    /// <summary>Runs the steps for one frame.</summary>
    private void Step(double delta)
    {
        PollRead();
        _player?.Advance(delta);
        Handle(_sequence!.Tick(delta * 1000.0));
        StartRead();
        Announce();
        ReplayCorner.Place(_corner, _parts.InterfaceRoot, _parts.Chrome);
    }

    /// <summary>Starts the read of a step, or faults when it cannot be asked for.</summary>
    private Task<BeatFrame> ReadOfAsync(int index) => _source!.ReadAsync(index);

    /// <summary>Takes the frame of a finished read.</summary>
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
            GameLog.Info("A recorded beat could not be read ({0})", read.Exception?.GetBaseException().GetType().Name ?? "canceled");
            if (_sequence!.WantedStep == step)
            {
                _parts.Chrome.Toast(_source?.Problem ?? ReplayAvailability.BeatFailed);
            }

            _sequence.StepFailed(step);
            return;
        }

        BeatFrame frame = read.Result;
        _ready = (step, frame);
        Handle(_sequence!.StepLoaded(step, frame.Before is not null && frame.Playback is not null));
    }

    /// <summary>Starts a read when the sequence wants a step that is neither loaded nor loading.</summary>
    private void StartRead()
    {
        if (_read is not null || _sequence!.WantedStep is not { } wanted || _ready is { } known && known.Step == wanted)
        {
            return;
        }

        _readStep = wanted;
        _read = ReadOfAsync(wanted);
    }

    /// <summary>Does what a change of the sequence asks.</summary>
    private void Handle(ReplayChange change)
    {
        if (!change.IsChange || _ready is not { } ready || ready.Step != change.Step)
        {
            return;
        }

        _ready = null;
        if (change.Kind == ReplayChangeKind.Animate)
        {
            Animate(ready.Frame);
        }
        else
        {
            _player?.Stop();
            Draw(ready.Frame.View);
            Dialogs(ready.Frame);
        }
    }

    /// <summary>Plays the beat that led into a step, then shows the step.</summary>
    private void Animate(BeatFrame frame)
    {
        BattleMap? scene = _links!.Scene();
        if (scene is null || frame.Before is not { } before || frame.Playback is not { } playback)
        {
            Draw(frame.View);
            _sequence!.AnimationEnded();
            return;
        }

        BattleUnitBoard start = _links.BoardOf(before);
        BattleUnitBoard end = _links.BoardOf(frame.View);
        _links.ShowPast(before, start, true);
        _board = start;
        _player!.Start(scene, start, end, playback, frame.Beat - 1, () =>
        {
            Show(frame.View, end);
            Dialogs(frame);
            _sequence!.AnimationEnded();
        });
    }

    /// <summary>Shows the toast and the words of a beat step, except for the first recorded beat.</summary>
    private void Dialogs(BeatFrame frame)
    {
        if (_parts.Dialogs is { } dialogs && frame.Before is not null)
        {
            dialogs.Beat(frame, _parts.Strategic?.Invoke(), _parts.Viewer?.Invoke());
        }
    }

    /// <summary>Draws a past view on the battle scene.</summary>
    private void Draw(AgentWars.Core.Views.BattleView view) => Show(view, _links!.BoardOf(view));

    /// <summary>Draws a past view with its board, and frames the units when Follow units is on.</summary>
    private void Show(AgentWars.Core.Views.BattleView view, BattleUnitBoard board)
    {
        _links!.ShowPast(view, board, false);
        _board = board;
        if (ReplayFollow.On)
        {
            _links.Scene()?.FitUnits(board);
        }
    }

    /// <summary>Draws the panel from the sequence's position.</summary>
    private void ShowPanel() => _panel?.Apply(_sequence!.Position, _source!.Beats, null);

    /// <summary>Redraws the panel when the position changed.</summary>
    private void Announce()
    {
        if (_sequence is null)
        {
            return;
        }

        ReplayPosition now = _sequence.Position;
        if (now != _announced)
        {
            _announced = now;
            ShowPanel();
        }
    }

    /// <summary>Ends a replay that did not get to show.</summary>
    private void GiveUp(string sentence)
    {
        _parts.Chrome.Toast(sentence);
        Leave();
    }
}
