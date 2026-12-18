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
using AgentWars.Presentation.Commanders;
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

    /// <summary>Whether the scene could not be shown, so the battle is only waited out.</summary>
    private bool _failed;

    /// <summary>Whether this client sent Exit Battle.</summary>
    private bool _exitSent;

    /// <summary>Whether Ready was pressed for the beat on screen.</summary>
    private bool _pressed;

    /// <summary>The beat that the automatic press asked for last.</summary>
    private (string BattleId, int Beat)? _asked;

    /// <summary>The seconds that this beat has been planned.</summary>
    private double _planning;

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
        _holds = new BattleHolds(parts.Map, parts.Release, parts.Reports);
        _world = new BattleWorld(parts.Options.Observe);
        _picture = new BattlePicture(parts.Options);
        _loading = new BattleLoading(parts);
        _player = new BattlePlayer(parts);
        _ending = new BattleEnding(parts, Close);
        _wiring = new BattleWiring(parts, PressBeat, Exit);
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
    public bool Active => _items.Count > 0 || _map is not null || _loading.Running || _failed;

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
    public bool PictureReady => _picture.IsReady(_shown, _map is not null && !_player.Playing);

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
    public void Note(MatchView view, ImmutableArray<SeatStatus> seats, SeatId? viewer, bool observing, ImmutableArray<UnitBirth> births) => _world.Note(view, seats, viewer, observing, births);

    /// <summary>Takes an offer or a battle update.</summary>
    /// <remarks>
    /// <para>Purpose: Answers an offer at once, because the host waits for the answer, and queues a battle update behind the ones before it.</para>
    /// <para>When to use: When one arrives.</para>
    /// <para>Expected outcome: The offer is answered. A notice without a view for a battle that goes on turns an observer's view to every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public void Take(ClientUpdate update)
    {
        switch (update)
        {
            case BattleOffered offer:
                _parts.Session.ChooseBattle(offer.TurnNumber, BattleOfferAnswer.For([.. offer.Offered.Select(row => row.Hex)], _world.Observing));
                break;
            case BattleArrived arrived:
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
        if (Active)
        {
            _holds.Add(view);
        }
        else
        {
            _parts.Release(view);
        }
    }

    /// <summary>Keeps a turn's report for later when a seat is in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Electron holds the whole update of the turn, its Reports entry and its toast included, until the battle has closed.</para>
    /// <para>When to use: Before a shown view's report is made.</para>
    /// <para>Expected outcome: True when the report is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view that is shown.</param>
    public bool HoldReport(PlaybackRunner.PendingView view) => _holds.HoldReport(view);

    /// <summary>Tells whether a refusal belongs to a battle that this client has already left.</summary>
    /// <remarks>
    /// <para>Purpose: A beat or an exit can cross the end of the battle, and the refusal is not worth a toast. A refused Ready that the host did not take also returns the button to its state before the press.</para>
    /// <para>When to use: When the host refuses a request.</para>
    /// <para>Expected outcome: True when the toast is not wanted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="refused">The refusal.</param>
    public bool Refused(RequestRefused refused)
    {
        if (!Active)
        {
            return false;
        }

        // Only a refusal that a beat's Ready can earn gives the button back. Others, such as a refused message, say nothing of the beat, and SeatReady says that the host has it.
        if (refused.Reason is RejectionReason.NotInBattle or RejectionReason.StaleTurn or RejectionReason.InvalidOrders)
        {
            _pressed = false;
        }

        return refused.Reason == RejectionReason.NotInBattle && (_exitSent || _items.Any(item => item.Notice is { Ended: true }));
    }

    /// <summary>Leaves the battle on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Exit Battle, and the way out of a scene that could not be shown.</para>
    /// <para>When to use: When the button is pressed or the load failed.</para>
    /// <para>Expected outcome: One request is sent. The battle closes when its ending notice arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Exit()
    {
        if (_exitSent)
        {
            return;
        }

        _exitSent = true;
        _parts.Session.ExitBattle();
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
        if (_player.Playing)
        {
            _player.Advance(delta);
        }
        else if (_map is null)
        {
            OpenStep(delta);
        }
        else
        {
            PlanStep(delta);
        }

        ReadyState? now = ReadyNow();
        if (now is not null && now != _lastReady)
        {
            _wiring.ShowReady(now);
        }

        _lastReady = now;
        if (_map is not null && _shown is { } view && _world.View is { } world)
        {
            _wiring.ShowHeader(BattleHeaderFacts.Of(_parts.Map, world, view, new BattleMoment(_player.Playing, view.Beat)), Stage);
        }
    }

    /// <summary>Frees the scene and cancels the loads.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving the match must not leave a worker reading a pack that is gone, nor a handler of the battle scene on the player's settings.</para>
    /// <para>When to use: When the match screen leaves the tree.</para>
    /// <para>Expected outcome: No more work starts, and nothing of the battle outlives the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _wiring.Detach();
        _loading.Dispose();
    }

    /// <summary>Gives the stage that the battle is in.</summary>
    private BattleStage Stage => _map is null ? BattleStage.Opening : _ending.Showing ? BattleStage.Result : _player.Playing ? BattleStage.Playing : BattleStage.Planning;

    /// <summary>Gives the Ready state while a battle is active.</summary>
    private ReadyState? ReadyNow()
    {
        if (!Active)
        {
            return null;
        }

        int planning = 0;
        if (_shown is { } view)
        {
            planning = _parts.Cards().Count(card => card.Phase == CommanderPhase.Planning && (card.Seat == view.Lead.Seat || card.Seat == view.Opposing.Seat));
        }

        return BattleReady.Of(new BattleReadyInput(Stage, planning, _pressed, (int)_planning));
    }

    /// <summary>Presses Ready for the beat on screen.</summary>
    private void PressBeat()
    {
        if (_shown is not { } view || Stage != BattleStage.Planning || _pressed)
        {
            return;
        }

        _asked = (view.Id, view.Beat);
        _pressed = true;
        _parts.Session.ReadyBeat(view.Beat);
    }

    /// <summary>Waits for the world map and the load, and opens the scene.</summary>
    /// <param name="delta">The seconds since the last frame.</param>
    private void OpenStep(double delta)
    {
        if (_failed)
        {
            // A scene that could not be shown only waits for the battle to end. A next battle behind the end stays queued, because the host waits for it.
            int end = _items.FindIndex(item => item.Notice is { Ended: true });
            _items.RemoveRange(0, end < 0 ? _items.Count : end + 1);
            if (end >= 0)
            {
                Close();
            }

            return;
        }

        if (!_loading.Running)
        {
            if (_items.Count == 0)
            {
                return;
            }

            BattleArrived head = _items[0];
            if (head.View is not { } view)
            {
                _items.RemoveAt(0);
                if (head.Notice is { Ended: true })
                {
                    Close();
                }

                return;
            }

            if (!_parts.WorldBusy())
            {
                _loading.Begin(view);
            }

            return;
        }

        if (_items.Any(item => item.Notice is { Ended: true } || (item.View is { } other && other.Id != _loading.BattleId)))
        {
            AbandonLoad();
            return;
        }

        if (_loading.Done(delta))
        {
            FinishOpen();
        }
    }

    /// <summary>Builds the scene from the finished load and shows the first view.</summary>
    private void FinishOpen()
    {
        SceneContent? content = _loading.Finish();
        BattleView first = _items[0].View!;
        BattleMap? map = null;
        try
        {
            if (content is null)
            {
                throw new InvalidOperationException("The battle scene was not made.");
            }

            map = new BattleMap { Name = "Battle" };
            _parts.Parent.AddChild(map);
            map.Build(content, _parts.World.Bands, 0.0);
            _items.RemoveAt(0);
            _map = map;
            _wiring.Enter(map);
            Present(first);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            GameLog.Error(exception, "The battle {0} could not be shown", first.Id);
            if (_map is not null)
            {
                // The scene was entered, so the world map, the header and the handlers go back as they do when a battle closes.
                _wiring.Leave(_map);
            }
            else
            {
                map?.QueueFree();
            }

            _map = null;
            _parts.Chrome.Toast("The battle could not be shown.");
            _loading.RestoreCamera();
            _failed = true;
            Exit();
        }
    }

    /// <summary>Stops a load whose battle ended or was replaced before the scene opened.</summary>
    private void AbandonLoad()
    {
        // Drop the updates of the battle that was loading, through its end, and keep a next battle's, because the host waits for it.
        string? loading = _loading.BattleId;
        _loading.Abandon();
        int cut = 0;
        while (cut < _items.Count && !(_items[cut].View is { } next && next.Id != loading))
        {
            cut++;
            if (_items[cut - 1].Notice is { Ended: true })
            {
                break;
            }
        }

        _items.RemoveRange(0, cut);
        Close();
    }

    /// <summary>Takes the update that waits, while a battle is on screen, and plays the autoplay press.</summary>
    /// <param name="delta">The seconds since the last frame.</param>
    private void PlanStep(double delta)
    {
        _planning += delta;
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
        if (!hold && BattleAutoAdvance.ShouldPress(ready, _parts.Chrome.AutoAdvanceTicked, _parts.Chrome.Console.AutoAdvanceHeld, view.Id, view.Beat, _asked))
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
            if (item.Playback is { } playback && _shown is { } before && view.Beat > before.Beat)
            {
                _player.Start(_map!, _board!, BoardOf(view), playback, view.Beat - 1, () => Present(view));
            }
            else
            {
                Present(view);
            }

            if (newBeat)
            {
                _pressed = false;
                _planning = 0.0;
            }

            return;
        }

        if (item.Notice is { Ended: true } notice)
        {
            if (item.Playback is { } last && _shown is { } onScreen)
            {
                BattleView over = BattleOutcome.After(onScreen, last, notice.EndReason);
                _player.Start(_map!, _board!, BoardOf(over), last, onScreen.Beat, () => Conclude(notice, over));
            }
            else
            {
                Conclude(notice, _shown);
            }
        }
    }

    /// <summary>Shows how the battle ended, or closes it at once.</summary>
    /// <param name="notice">The ending notice.</param>
    /// <param name="last">The battle's last view, or null when none was shown.</param>
    private void Conclude(BattleNotice notice, BattleView? last)
    {
        if (last is null || !_ending.Begin(notice, last, _world.View, _exitSent))
        {
            Close();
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
        if (_parts.Chrome.AutoAdvanceTicked)
        {
            _map.FitUnits(_board);
        }
    }

    /// <summary>Makes the units of a battle view, as the newest world view's seats see them.</summary>
    /// <param name="view">The view.</param>
    private BattleUnitBoard BoardOf(BattleView view) =>
        BattleUnitBoard.Create(view, _world.Viewer, _world.AiSeats(), _world.Observing);

    /// <summary>Closes the battle, gives the world map back and releases what was held.</summary>
    private void Close()
    {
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
        _failed = false;
        _exitSent = false;
        _pressed = false;
        _asked = null;
        if (_viewAs.OnClosed() is { } seat)
        {
            _parts.Session.Observe(seat);
        }

        _holds.Release(_world.InBattle);
    }
}
