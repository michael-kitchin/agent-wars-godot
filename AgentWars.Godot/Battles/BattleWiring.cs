using AgentWars.Godot.Play;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>Joins a battle scene to the rest of the match screen while it is on screen.</summary>
/// <remarks>
/// <para>Purpose: Keeps the many small hand-overs that a battle needs, such as the camera, the keys, the scale bar, the build markers, the relief and the Ready button, out of <see cref="BattleHost"/>, which only decides the sequence.</para>
/// <para>When to use: One for each match, made by <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: <see cref="Enter"/> makes the battle the visible, controllable scene, and <see cref="Leave"/> gives all of it back to the world map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">What the match offers.</param>
/// <param name="pressed">Called when the Ready button asks for the next beat.</param>
internal sealed class BattleWiring(BattleHostParts parts, Action pressed, Action exit)
{
    /// <summary>Applies a changed choice to the battle camera.</summary>
    private Action<ClientPreferences>? _applyPreferences;

    /// <summary>Applies a changed relief to the battle scene.</summary>
    private Action<ReliefExaggeration>? _applyRelief;

    /// <summary>The top bar's contents while a battle is on screen.</summary>
    private readonly BattleHeader _header = MakeHeader(exit);

    /// <summary>The model that the header shows now.</summary>
    private BattleHeaderModel? _shown;

    /// <summary>The order input of the battle on screen, made when a shown view makes the client a party.</summary>
    private BattleOrderInput? _orders;

    private BattleTips? _tips;

    /// <summary>The hex tips of a battle that the client only watches, made with the first such view.</summary>
    private BattleWatchTips? _watch;

    /// <summary>What the match knew around the live view that was shown last, for the past beats that are shown over it.</summary>
    private (BattleWorld World, MatchView Strategic)? _match;

    /// <summary>The past beat that the replay of the beats shows, and whether it plays back, or null for the live beat.</summary>
    private (BattleView View, bool Playing)? _past;

    /// <summary>The order input of the battle on screen, or null for an observer's battle.</summary>
    /// <remarks>
    /// <para>Purpose: The human battle reads the drafts and locks the input.</para>
    /// <para>When to use: After a view is shown.</para>
    /// <para>Expected outcome: Null until the first view shows, and for a client that is not a party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleOrderInput? Orders => _orders;

    /// <summary>Listens to the Ready button once.</summary>
    /// <remarks>
    /// <para>Purpose: A press with <see cref="ReadyPress.NextBeat"/> is a beat's Ready and not a turn's.</para>
    /// <para>When to use: Once, when the host is made.</para>
    /// <para>Expected outcome: A press of the next-beat button calls the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Listen() => parts.Chrome.Events.ReadyChosen += (press, _) =>
    {
        if (press == ReadyPress.NextBeat)
        {
            pressed();
        }
    };

    /// <summary>Gives the Ready button a battle state to show.</summary>
    /// <remarks>
    /// <para>Purpose: While the function answers, the world map's Ready logic stands aside.</para>
    /// <para>When to use: Once, when the host is made.</para>
    /// <para>Expected outcome: The control asks the function whenever it redraws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">Gives the state, or null when no battle is active.</param>
    public void SetReady(Func<ReadyState?> state) => parts.Chrome.ReadyDriver.Battle = state;

    /// <summary>Shows a Ready state at once.</summary>
    /// <remarks>
    /// <para>Purpose: The button changes with the battle's stage and not a second later.</para>
    /// <para>When to use: When the state changed.</para>
    /// <para>Expected outcome: The button shows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public void ShowReady(ReadyState state) => parts.Chrome.Console.ReadyControl.Show(state);

    /// <summary>Makes the battle scene the one that the player sees and moves.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the world map, takes the camera, and hands the scene the keys, the preferences and the relief of the match.</para>
    /// <para>When to use: When the scene has been built and added to the tree.</para>
    /// <para>Expected outcome: The battle scene draws and answers the camera keys. The world map does nothing until <see cref="Leave"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The battle scene.</param>
    public void Enter(BattleMap map)
    {
        map.ViewShift = parts.World.ViewShift;
        map.Rig.KeysBlocked = parts.World.Rig.KeysBlocked;
        PreferenceEffects.Apply(map.Rig, parts.Settings.Current);
        _applyPreferences = preferences => PreferenceEffects.Apply(map.Rig, preferences);
        parts.Settings.Changed += _applyPreferences;
        _applyRelief = map.SetRelief;
        parts.Chrome.Options.Dialog.ReliefChosen += _applyRelief;
        parts.World.SetCovered(true);
        _shown = null;
        parts.Chrome.Bar.SetBattle(_header);
        map.MakeCurrent();
        parts.Chrome.Markers.Visible = false;
        parts.Chrome.ScaleBar.Attach(() => map.MetersPerPixel(parts.Chrome.Size.Y), parts.Chrome.ConsoleLeft);
    }

    /// <summary>Gives the world map back and frees the battle scene.</summary>
    /// <remarks>
    /// <para>Purpose: The world map's camera becomes current before the battle's camera leaves the tree.</para>
    /// <para>When to use: When the battle closes.</para>
    /// <para>Expected outcome: The world map runs again, with its scale bar and markers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The battle scene.</param>
    public void Leave(BattleMap map)
    {
        _past = null;
        StopFollowing();
        ReleaseOrders();
        parts.World.SetCovered(false);
        parts.Chrome.Bar.SetBattle(null);
        parts.Chrome.Markers.Visible = true;
        parts.Chrome.ScaleBar.Attach(() => parts.World.MetersPerPixel(parts.Chrome.Size.Y), parts.Chrome.ConsoleLeft);
        map.QueueFree();
    }

    /// <summary>Gives the shown view to the battle's order input.</summary>
    /// <remarks>
    /// <para>Purpose: The first view that makes the client a party gives the scene its input, and a later one that does not takes it away.</para>
    /// <para>When to use: Each time a battle view is shown.</para>
    /// <para>Expected outcome: A party's scene takes orders and an observer's does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The battle's scene.</param>
    /// <param name="view">The view shown.</param>
    /// <param name="board">The board of the view.</param>
    /// <param name="world">What the match knows around the battle.</param>
    public void ShowView(BattleMap map, BattleView view, BattleUnitBoard board, BattleWorld world)
    {
        if (world.View is not { } strategic)
        {
            return;
        }

        if (_orders is null)
        {
            _tips = new BattleTips(map, parts.Theater, parts.Map, owner => SideNames.Of(parts.Map, world.View ?? strategic, owner), () => parts.Chrome.StrikeTarget, () => parts.Chrome.PopupOpen);
            _orders = new BattleOrderInput(map, parts.Theater, new BattleOrderHooks(parts.Chrome.Toast, () => parts.Chrome.StrikeTarget, _tips), parts.Session.EditBattleCargo);
            parts.Theater.CargoChosen += _orders.ChooseSlot;
            parts.Theater.OrderCancelled += _orders.Cancel;
        }

        UnitBonusTips bonuses = new(parts.Map, strategic, world.Births);
        _tips!.IdentityOf = bonuses.FactsForSubUnit;
        map.ShowWeather(ShownWeather.ForBattle(parts.Map, strategic, view));
        // A match loaded in the middle of a battle has not drawn its world map, which would set the season.
        map.SetSeason(SeasonLight.ShareFor(parts.Map, strategic));
        map.TintLights(strategic.Controllers.FirstOrDefault(control => control.Cell == view.Hex));
        _orders.SetView(new BattleViewContext(parts.Map, strategic, world.Births, world.Viewer, world.Observing), view, board);
        _match = (world, strategic);
        ShowWatchTips(map, view, (world, strategic));
    }

    /// <summary>Gives a battle that the client only watches its hover tips.</summary>
    /// <remarks>
    /// <para>Purpose: A party's tips come with its order input, which an observer lacks, so the watched battle gets a tip source of its own.</para>
    /// <para>When to use: Each time a battle view is shown, after the order input took the view.</para>
    /// <para>Expected outcome: Nothing for a party. For an observer the tooltip layer describes the hovered hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The battle's scene.</param>
    /// <param name="view">The view shown.</param>
    /// <param name="match">What the match knows around the battle, and the world view.</param>
    private void ShowWatchTips(BattleMap map, BattleView view, (BattleWorld World, MatchView Strategic) match)
    {
        if (BattleParty.Of(view, match.World.Viewer, match.World.Observing))
        {
            return;
        }

        _watch ??= new BattleWatchTips(map, parts.Map, () => parts.Chrome.PopupOpen);
        UnitBonusTips bonuses = new(parts.Map, match.Strategic, match.World.Births);
        _watch.IdentityOf = bonuses.FactsForSubUnit;
        _watch.Show(PlanningOf(view, match));
        parts.Theater.WatchBattle(_watch);

        // A player who watches opens the unit popup as on the world map, read-only. An observer opens none there either.
        if (!match.World.Observing)
        {
            MapInput input = map.EnableInput();
            parts.Theater.WatchInput(input, () => map.Board is { } board ? new BattleFace(PlanningOf(map.View ?? view, match), BattleDrafts.Empty, board, true) : null);
        }
    }

    /// <summary>Reads a battle view as the tips and the popup of a battle need it.</summary>
    /// <remarks>
    /// <para>Purpose: A watcher has no order input, and a past beat is not the order input's view, so both build their own.</para>
    /// <para>When to use: For a watched battle and for a beat of the replay.</para>
    /// <para>Expected outcome: The view's sub-units as the viewer sees them, or from a party's side for an observer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view.</param>
    /// <param name="match">What the match knows around the battle.</param>
    private BattlePlanning PlanningOf(BattleView view, (BattleWorld World, MatchView Strategic) match) =>
        BattlePlanning.From(parts.Map, match.Strategic, view, match.World.Births, match.World.Viewer ?? view.Lead.Seat ?? view.Opposing.Seat ?? new SeatId(1));

    /// <summary>Shows a past beat in the header and hides the drafts of the live beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's replay puts the recorded beat in the battle's place, so the header's beat, phase and force bar follow it. The drafts belong to the live beat, so they are kept and not drawn.</para>
    /// <para>When to use: Each time the replay of the beats draws a beat, after the scene shows it.</para>
    /// <para>Expected outcome: The header reads the past beat from the next frame on, with "Tactical resolution" while it plays back. The order input keeps its view and drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The past beat.</param>
    /// <param name="playing">Whether the beat that led to it plays back.</param>
    public void ShowPast(BattleView view, bool playing)
    {
        _past = (view, playing);
        if (_match is { } match)
        {
            BattlePlanning past = PlanningOf(view, match);
            if (_tips is not null)
            {
                _tips.Past = past;
            }

            // A watched battle's tips read what they were shown last, and leaving the replay shows the live view again.
            _watch?.Show(past);
        }

        if (_orders is not null)
        {
            _orders.Hidden = true;
        }
    }

    /// <summary>Gives the header and the drafts back to the live beat.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving the replay of the beats shows the present again.</para>
    /// <para>When to use: When the replay is left, before the live view is drawn again.</para>
    /// <para>Expected outcome: The header follows the live view, and the drafts are drawn again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ShowLive()
    {
        _past = null;
        if (_tips is not null)
        {
            _tips.Past = null;
        }

        if (_orders is not null)
        {
            _orders.Hidden = false;
        }
    }

    /// <summary>Releases the order input of the battle that closes.</summary>
    /// <remarks>
    /// <para>Purpose: The theater goes back to the world and every event of the battle is released, and the tip sources that point at the closing scene are dropped so that no later frame asks a freed scene.</para>
    /// <para>When to use: When the battle's scene is left.</para>
    /// <para>Expected outcome: No event of the battle is subscribed any more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ReleaseOrders()
    {
        parts.Theater.LeaveBattle();
        if (_orders is not null)
        {
            parts.Theater.CargoChosen -= _orders.ChooseSlot;
            parts.Theater.OrderCancelled -= _orders.Cancel;
            _orders = null;
        }

        // The tip sources hold the battle's scene, which is freed when the battle closes. The next battle makes its own.
        _tips = null;
        _watch = null;
        _match = null;
    }

    /// <summary>Shows the facts of the battle in the header, and locks the orders when the battle takes none.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the title, the status, the force bar, Exit Battle and the order input in step with the battle. It redraws only when the words or numbers change, and reads the parties from the view each time, because a seat can change hands. While the replay of the beats shows a past beat, the header reads that beat, as the reference's does.</para>
    /// <para>When to use: Each frame while a battle is on screen.</para>
    /// <para>Expected outcome: The header follows the view, and Exit Battle shows and enables as the stage allows. The reference disables Exit after a party's Ready until the next beat or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">What the match knows around the battle.</param>
    /// <param name="view">The battle view on screen.</param>
    /// <param name="stage">The battle's stage.</param>
    /// <param name="pressed">Whether Ready was pressed for the beat on screen.</param>
    public void ShowFrame(BattleWorld world, BattleView view, BattleStage stage, bool pressed)
    {
        if (world.View is not { } strategic)
        {
            return;
        }

        bool party = BattleParty.Of(view, world.Viewer, world.Observing);
        bool watching = BattleViewer.Watches(world.Observing, world.Viewer, view);
        BattleView shown = _past?.View ?? view;
        bool playing = _past?.Playing ?? stage == BattleStage.Playing;
        var moment = new BattleMoment(playing, shown.Beat, watching);
        if (_tips is not null)
        {
            _tips.Playing = playing;
        }

        if (_watch is not null)
        {
            _watch.Playing = playing;
        }

        // The world map takes no click while a turn plays back or waits on others, so a battle opens no popup then.
        parts.Theater.PopupsHeld = BattlePopups.Held(playing, _past is not null, party && pressed);
        BattleHeaderInput input = BattleHeaderFacts.Of(parts.Map, strategic, shown, moment, party ? world.Viewer : null);
        BattleHeaderModel model = BattleHeaderModel.Create(input);
        if (model != _shown)
        {
            _shown = model;
            _header.Show(model);
        }

        _header.SetExit(BattleExit.IsVisible(stage), BattleExit.IsEnabled(stage, watching) && !(party && pressed));
        if (_orders is not null)
        {
            _orders.Locked = stage != BattleStage.Planning || pressed;
        }
    }

    /// <summary>Lets go of what outlives the match.</summary>
    /// <remarks>
    /// <para>Purpose: The player's settings outlive the match, so a handler that a battle left on them would reach a freed scene at the next change. A header that is not in the bar has no parent to free it.</para>
    /// <para>When to use: When the match screen leaves the tree, with or without a battle on screen.</para>
    /// <para>Expected outcome: No handler of this match stays on the settings, and the header is freed unless the bar still holds it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Detach()
    {
        StopFollowing();
        ReleaseOrders();
        if (GodotObject.IsInstanceValid(_header) && _header.GetParent() is null)
        {
            _header.Free();
        }
    }

    /// <summary>Takes the battle scene's handlers off the settings and the relief choice.</summary>
    private void StopFollowing()
    {
        if (_applyPreferences is not null)
        {
            parts.Settings.Changed -= _applyPreferences;
            _applyPreferences = null;
        }

        if (_applyRelief is not null)
        {
            parts.Chrome.Options.Dialog.ReliefChosen -= _applyRelief;
            _applyRelief = null;
        }
    }

    /// <summary>Makes the header and joins its button to the exit.</summary>
    /// <param name="exit">What a press of Exit Battle does.</param>
    private static BattleHeader MakeHeader(Action exit)
    {
        var header = new BattleHeader();
        header.ExitPressed += exit;
        return header;
    }
}
