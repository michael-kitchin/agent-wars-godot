using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Godot.Play;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Playback;

namespace AgentWars.Godot.Battles;

/// <summary>Opens, plays and closes the tactical battles that the match tells this client about.</summary>
/// <remarks>
/// <para>Purpose: The one owner of the battle sequence. It answers offers, takes the battle updates in order, glides the world map toward the hex while the scene loads, plays each beat with its dice, and gives the world map back when the battle ends. Views that arrive meanwhile are held, so a turn's report or a match result never opens over a battle.</para>
/// <para>When to use: One for each match. The match screen forwards battle updates and views to it and calls <see cref="Process"/> each frame.</para>
/// <para>Expected outcome: An observer watches a whole battle. A battle that cannot be drawn is left at once, so the host never waits for a client that shows nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleHost : IDisposable
{
    /// <summary>What the match offers.</summary>
    private readonly BattleHostParts _parts;

    /// <summary>The hand-overs to the rest of the screen.</summary>
    private readonly BattleWiring _wiring;

    /// <summary>The battle updates that wait, in the order that they arrived.</summary>
    private readonly List<BattleArrived> _items = [];

    /// <summary>The views and the report that wait until the battle has closed.</summary>
    private readonly BattleHolds _holds;

    /// <summary>What the newest world view says.</summary>
    private readonly BattleWorld _world;

    /// <summary>Remembers the viewer to bring back.</summary>
    private readonly ViewAsDuringBattle _viewAs = new();

    /// <summary>Decides when a launch match's picture may be taken.</summary>
    private readonly BattlePicture _picture;

    /// <summary>The glide and the load of the scene.</summary>
    private readonly BattleLoading _loading;

    /// <summary>The scene on screen, or null.</summary>
    private BattleMap? _map;

    /// <summary>The battle view on screen.</summary>
    private BattleView? _shown;

    /// <summary>The units on screen.</summary>
    private BattleUnitBoard? _board;

    /// <summary>The beat that plays.</summary>
    private readonly BattlePlayer _player;

    /// <summary>The result of a battle that has ended.</summary>
    private readonly BattleEnding _ending;

    private readonly BattleEntry _entry;

    /// <summary>Whether the scene could not be shown, so the battle is only waited out.</summary>
    private readonly BattleOpener _opener;

    /// <summary>The part of the battle that belongs to a player who fights it.</summary>
    private readonly HumanBattle _human;

    /// <summary>What this client has said about the beat on screen.</summary>
    private readonly BeatDesk _desk = new();

    /// <summary>The held battle of other players, until Watch.</summary>
    private readonly BattleWatching _watching = new();

    /// <summary>Gets the Ready button of the battle, which also names the beat whose orders are being given.</summary>
    public BeatPress Press { get; }

    /// <summary>The state that the Ready button shows.</summary>
    private ReadyState? _lastReady;

    /// <summary>Makes the host for a match.</summary>
    /// <remarks>
    /// <para>Purpose: Connects the host to the Ready button.</para>
    /// <para>When to use: Once, when the match's interface is built.</para>
    /// <para>Expected outcome: The Ready button asks the host while a battle is active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">What the match offers.</param>
    public BattleHost(BattleHostParts parts)
    {
        _parts = parts;
        _holds = new BattleHolds(parts.Map, Release, parts.Reports);
        _world = new BattleWorld(parts.Options.Observe);
        _picture = new BattlePicture(parts.Options);
        _loading = new BattleLoading(parts);
        _player = new BattlePlayer(parts);
        _entry = new BattleEntry(parts, _world, () => Active);
        _wiring = new BattleWiring(parts, PressBeat, Exit);
        _opener = new BattleOpener(parts, _loading, _items, new BattleOpenerHooks(Enter, Abort, Close, Exit));
        _human = new HumanBattle(parts, _wiring, _world);
        _ending = new BattleEnding(parts, Close, _human, _watching, _desk, _world);
        var links = new BattleOthersLinks(() => _shown, () => Stage, () => _map is not null, () => Active);
        Others = new BattleOthers(new BattleOthersParts { Host = parts, World = _world, Watching = _watching, Desk = _desk, Human = _human, Items = _items, Links = links });
        Press = new BeatPress(parts, _world, _desk, _human, links);
        Replay = new BeatReplayLinks { Scene = () => _map, Shown = () => _shown, BoardOf = BoardOf, ShowPast = ShowPast, RedrawLive = RedrawLive, CanStart = () => Stage == BattleStage.Planning && _items.Count == 0 && !_desk.Pressed, InBattleScene = () => _map is not null, NewPlayer = () => new BattlePlayer(_parts), EscapeUsed = _watching.EscapeUsed };
        _wiring.Listen();
        _wiring.SetReady(ReadyNow);
    }

    /// <summary>Whether a battle is waiting, opening, on screen or closing.</summary>
    /// <remarks>
    /// <para>Purpose: Views are held, and the world map's Ready and tips stand aside, while this is true.</para>
    /// <para>When to use: By the match screen.</para>
    /// <para>Expected outcome: True from the first battle update until the battle has closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Active => _items.Count > 0 || _map is not null || _loading.Running || _opener.Failed;

    /// <summary>Whether the screen is busy with a battle that opens or plays a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Messages and chat wait for the beat to finish.</para>
    /// <para>When to use: By the match screen each frame.</para>
    /// <para>Expected outcome: True while the scene loads or a beat plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Busy => _loading.Running || _player.Playing;

    /// <summary>Whether a screenshot may be taken, which a launch option may hold back for the first battle.</summary>
    /// <remarks>
    /// <para>Purpose: A picture of the match waits for a battle that has played a beat and waits for the next.</para>
    /// <para>When to use: By <see cref="PlayedMatch.IsDrawn"/>.</para>
    /// <para>Expected outcome: True when no battle is wanted, and otherwise once the first battle shows beat 2 or later.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PictureReady => _picture.IsReady(_shown, _map is not null && !_player.Playing, _world.ShowsBattle && !_opener.Failed);

    /// <summary>Whether the wait for a battle's picture has run out.</summary>
    /// <remarks>
    /// <para>Purpose: The screenshot fails when turn 40 comes without a battle that played a beat.</para>
    /// <para>When to use: By <see cref="PlayedMatch.HasFailed"/>.</para>
    /// <para>Expected outcome: True once, for good.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PictureFailed => _picture.HasFailed(_world.View, PictureReady);

    /// <summary>The loads that may still read the elevation pack.</summary>
    /// <remarks>
    /// <para>Purpose: The pack is disposed only after every worker is idle.</para>
    /// <para>When to use: When the match is left.</para>
    /// <para>Expected outcome: A task that completes when they have all ended, or null when none runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task? Workers => _loading.Workers;

    /// <summary>Notes the newest view that the host sent, shown or not.</summary>
    /// <remarks>
    /// <para>Purpose: The header's date and names, the seat to bring back and the answer to an offer all come from the newest view.</para>
    /// <para>When to use: When a view or a match result arrives.</para>
    /// <para>Expected outcome: The facts are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="seats">The seats' statuses, or default for a result.</param>
    /// <param name="viewer">The seat that looks, or null.</param>
    /// <param name="observing">Whether the client only watches.</param>
    /// <param name="births">The births of the units in the view.</param>
    public void Note(MatchView view, ImmutableArray<SeatStatus> seats, SeatId? viewer, bool observing, ImmutableArray<UnitBirth> births)
    {
        _world.Note(view, seats, viewer, observing, births);
        _entry.Changed();
    }

    /// <summary>Takes an offer or a battle update.</summary>
    /// <remarks>
    /// <para>Purpose: Hands an offer to the entry, because the host waits for the answer, and queues a battle update behind the ones before it.</para>
    /// <para>When to use: When one arrives.</para>
    /// <para>Expected outcome: The offer is answered or shown. A notice without a view for a battle that goes on turns an observer's view to every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public void Take(ClientUpdate update)
    {
        switch (update)
        {
            case BattleOffered offer:
                _entry.Take(offer);
                break;
            case BattleArrived arrived:
                _entry.Settled();
                if (!_world.Observing && _world.Viewer is { } seat && _watching.Holds(arrived, seat))
                {
                    break;
                }

                if (arrived.View is null && arrived.Notice is { Ended: false } && _world.Observing && _viewAs.OnNoticeOnly(_world.Viewer))
                {
                    _parts.Session.Observe(null);
                }

                _items.Add(arrived);
                break;
            default:
                break;
        }
    }

    /// <summary>Tells whether a refusal belongs to a battle that this client has already left.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="BattleRefusalRule"/>. A refused start request also ends the wait for it, and its text shows as a toast.</para>
    /// <para>When to use: When the host refuses a request.</para>
    /// <para>Expected outcome: True when the toast is not wanted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="refused">The refusal.</param>
    public bool Refused(RequestRefused refused)
    {
        _entry.Settled();
        return Others.Refusal(refused);
    }

    /// <summary>Queues a world view for playback, or keeps it while a battle is active.</summary>
    /// <remarks>
    /// <para>Purpose: A world view must not reach the world map while a battle covers it.</para>
    /// <para>When to use: For every view and every match result that arrives.</para>
    /// <para>Expected outcome: The view is kept until the battle has closed, or queued behind the views before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    public void Queue(PlaybackRunner.PendingView view)
    {
        if (!Active)
        {
            Release(view);
        }
        else if (_map is null && _opener.LetsPass(view.View.TurnNumber))
        {
            // The battle waits for its turn, or is not seen here, so the turn plays first, after the views that are held.
            _holds.DrainViews();
            Release(view);
        }
        else
        {
            _holds.Add(view);
        }
    }

    /// <summary>Gets what the replay of the battle's beats may ask of the battle screen.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the live replay draw past beats on the battle's scene, then give the live view back.</para>
    /// <para>When to use: By the live replay when P is pressed inside a battle.</para>
    /// <para>Expected outcome: Made with the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BeatReplayLinks Replay { get; }

    /// <summary>Gets what is kept until a battle has closed: world views and a turn's report.</summary>
    /// <remarks>
    /// <para>Purpose: A turn's report waits for the battle's end, and the match screen asks <see cref="BattleHolds.HoldReport"/> before it files one.</para>
    /// <para>When to use: Before a shown view's report is made.</para>
    /// <para>Expected outcome: Made with the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleHolds Holds => _holds;

    /// <summary>Leaves the battle on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Exit Battle, and the way out of a scene that could not be shown.</para>
    /// <para>When to use: When the button is pressed or the load failed.</para>
    /// <para>Expected outcome: One request is sent. The battle closes when its ending notice arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Exit()
    {
        if (_watching.Wanted)
        {
            LeaveWatch();
            return;
        }

        if (!_desk.ExitSent)
        {
            _desk.ExitSent = true;
            _parts.Session.ExitBattle();
        }
    }

    /// <summary>Advances the sequence by one frame.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a battle when its turn has played, plays beats, presses Ready by itself when asked, and closes at the end.</para>
    /// <para>When to use: From the match screen's frame.</para>
    /// <para>Expected outcome: The battle follows the host's updates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Process(double delta)
    {
        _entry.Process();
        bool replaying = _parts.ReplayOn() && !_player.Playing;
        if (_map is not null && _watching.EscapePressed(_parts.Chrome.PopupOpen || replaying))
        {
            LeaveWatch();
        }

        if (_player.Playing)
        {
            _player.Advance(delta);
        }
        else if (_map is null)
        {
            _opener.Step(delta);
        }
        else if (!replaying)
        {
            PlanStep(delta);
        }

        ReadyState? now = ReadyNow();
        if (now is not null && now != _lastReady)
        {
            _wiring.ShowReady(now);
        }

        _lastReady = now;
        if (_map is not null && _shown is { } view)
        {
            _wiring.ShowFrame(_world, view, Stage, _desk.Pressed);
        }
    }

    /// <summary>Frees the scene and cancels the loads.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving the match must not leave a worker reading a pack that is gone, nor a handler of the battle scene on the player's settings.</para>
    /// <para>When to use: When the match screen leaves the tree.</para>
    /// <para>Expected outcome: No more work starts, and nothing of the battle outlives the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <summary>What a player who does not fight the battle can do with it.</summary>
    /// <remarks>
    /// <para>Purpose: Watch, the banner's facts and the drafts for a beat clock that ran out.</para>
    /// <para>When to use: By the waiting strip and the update reader.</para>
    /// <para>Expected outcome: Made with the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleOthers Others { get; }

    private void LeaveWatch()
    {
        _items.Clear();
        Close();
    }

    public void Dispose()
    {
        _wiring.Detach();
        _loading.Dispose();
        _entry.Dispose();
    }

    /// <summary>Sends a world view to the screen and notes its turn.</summary>
    /// <remarks>
    /// <para>Purpose: A battle waits until the view of its turn was released.</para>
    /// <para>When to use: For every view that leaves the queue and the holds.</para>
    /// <para>Expected outcome: The view is queued for the world map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    private void Release(PlaybackRunner.PendingView view)
    {
        _opener.Released(view.View.TurnNumber);
        _parts.Release(view);
    }

    /// <summary>Takes the made scene and shows the first view.</summary>
    /// <remarks>
    /// <para>Purpose: The scene becomes the battle's map.</para>
    /// <para>When to use: By the opener.</para>
    /// <para>Expected outcome: The battle is on screen.</para>
    /// <para>Exceptions: Whatever entering throws, which the opener handles.</para>
    /// </remarks>
    /// <param name="map">The scene.</param>
    /// <param name="first">The first view.</param>
    private void Enter(BattleMap map, BattleView first)
    {
        _map = map;
        _wiring.Enter(map);
        Present(first);
    }

    /// <summary>Undoes the entry of a scene that could not be shown.</summary>
    /// <remarks>
    /// <para>Purpose: The world map, the header and the handlers go back as they do when a battle closes.</para>
    /// <para>When to use: By the opener, after a failure.</para>
    /// <para>Expected outcome: No scene is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="made">The scene that was made, or null.</param>
    private void Abort(BattleMap? made)
    {
        if (_map is not null)
        {
            _wiring.Leave(_map);
        }
        else
        {
            made?.QueueFree();
        }

        _map = null;
    }

    /// <summary>Gives the stage that the battle is in.</summary>
    private BattleStage Stage => _map is null ? BattleStage.Opening : _ending.Showing ? BattleStage.Result : _player.Playing || _parts.ReplayOn() ? BattleStage.Playing : BattleStage.Planning;

    /// <summary>Gives the Ready state while a battle is active.</summary>
    private ReadyState? ReadyNow() => Press.ReadyNow();

    /// <summary>Presses Ready for the beat on screen.</summary>
    private void PressBeat() => Press.Press();

    /// <summary>Takes the update that waits, while a battle is on screen, and plays the autoplay press.</summary>
    /// <param name="delta">The seconds since the last frame.</param>
    private void PlanStep(double delta)
    {
        _desk.Planning += delta;
        if (_ending.Showing)
        {
            _ending.Tick();
            return;
        }

        if (_items.Count > 0)
        {
            BattleArrived item = _items[0];
            _items.RemoveAt(0);
            Apply(item);
            return;
        }

        if (_shown is not { } view || ReadyNow() is not { } ready)
        {
            return;
        }

        bool hold = _picture.HoldsPresses(view);
        if (!hold && BattleAutoAdvance.ShouldPress(ready, _parts.Chrome.AutoAdvanceTicked, _parts.Chrome.Console.AutoAdvanceHeld, _human.IsParty(view), (view.Id, view.Beat), _desk.Asked))
        {
            PressBeat();
        }
    }

    /// <summary>Shows or plays one update on the open battle.</summary>
    /// <param name="item">The update.</param>
    private void Apply(BattleArrived item)
    {
        if (item.View is { } view)
        {
            if (_shown is { } shown && view.Id != shown.Id)
            {
                _items.Insert(0, item);
                Close();
                return;
            }

            bool newBeat = _shown is null || view.Beat != _shown.Beat;
            bool handed = BattleViewer.ChangedHands(_shown, view);
            if (item.Playback is { } playback && _shown is { } before && view.Beat > before.Beat)
            {
                if (_human.IsParty(view))
                {
                    _human.BeatStarts(before, view, playback);
                }

                _player.Start(_map!, _board!, BoardOf(view), playback, view.Beat - 1, () => Present(view));
            }
            else
            {
                Present(view);
            }

            if (handed)
            {
                // The host took back the beat's plans and a wish to leave, so both buttons and the automatic press work again.
                _desk.ExitSent = false;
                _desk.Asked = null;
            }

            if (newBeat || handed)
            {
                _desk.Pressed = false;
                _desk.Planning = 0.0;
            }

            return;
        }

        if (_watching.Wanted && item.Notice is { Ended: false })
        {
            // The seat lost sight of the hex, so there is nothing more to show of this battle.
            Close();
            return;
        }

        if (item.Notice is { Ended: true } notice)
        {
            if (item.Playback is { } last && _shown is { } onScreen)
            {
                BattleView over = BattleOutcome.Choose(item.Final, onScreen, last, notice.EndReason);
                if (_human.IsParty(onScreen))
                {
                    _human.BeatStarts(onScreen, over, last);
                }

                _player.Start(_map!, _board!, BoardOf(over), last, onScreen.Beat, () => _ending.Conclude(notice, _shown = over));
            }
            else
            {
                _ending.Conclude(notice, _shown);
            }
        }
    }

    /// <summary>Shows a battle view without a playback.</summary>
    /// <param name="view">The view.</param>
    private void Present(BattleView view)
    {
        _shown = view;
        _board = BoardOf(view);
        _map!.Show(_board, view);
        _wiring.ShowView(_map, view, _board, _world);
        _human.Shown(view);
        if (_parts.Chrome.AutoAdvanceTicked && !_human.IsParty(view))
        {
            _map.FitUnits(_board);
        }
    }

    /// <summary>Draws a past view on the scene and in the header, and leaves the live view, its board and the order drafts alone.</summary>
    /// <param name="view">The past view.</param>
    /// <param name="board">Its units.</param>
    /// <param name="playing">Whether the beat that led to it plays back.</param>
    private void ShowPast(BattleView view, BattleUnitBoard board, bool playing)
    {
        _map!.Show(board, view);
        _wiring.ShowPast(view, playing);
    }

    /// <summary>Draws the live view again, with the order drafts.</summary>
    private void RedrawLive()
    {
        _wiring.ShowLive();
        if (_map is not null && _shown is { } view)
        {
            Present(view);
        }
    }

    /// <summary>Makes the units of a battle view, as the newest world view's seats see them.</summary>
    /// <param name="view">The view.</param>
    private BattleUnitBoard BoardOf(BattleView view) =>
        BattleUnitBoard.Create(view, _world.Viewer, _world.AiSeats(), _world.Observing, BattleUnitOrigins.Of(_world.View, _world.Births));

    /// <summary>Closes the battle, gives the world map back and releases what was held.</summary>
    private void Close()
    {
        bool fought = _map is not null && !_opener.Failed && _human.IsParty(_shown);
        _player.Stop();
        _ending.Reset();
        if (_map is not null)
        {
            _wiring.Leave(_map);
            _map = null;
        }

        _loading.RestoreCamera();
        _shown = null;
        _board = null;
        _opener.Reset();
        _desk.Reset();
        if (_viewAs.OnClosed() is { } seat)
        {
            _parts.Session.Observe(seat);
        }

        _human.Reset();
        _watching.Stop();
        _holds.Release(_world.InBattle);
        if (fought)
        {
            _parts.PartyBattleClosed();
        }
    }
}
