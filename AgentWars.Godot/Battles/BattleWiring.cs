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
    /// <summary>Takes and gives back the screen for the battle scene.</summary>
    private readonly BattleScreen _screen = new(parts.World, parts.Chrome, parts.Settings);

    /// <summary>The top bar's contents while a battle is on screen.</summary>
    private readonly BattleHeader _header = MakeHeader(exit);

    /// <summary>The model that the header shows now.</summary>
    private BattleHeaderModel? _shown;

    /// <summary>The order input of the battle on screen, made when a shown view makes the client a party.</summary>
    private BattleOrderInput? _orders;

    private BattleTips? _tips;

    /// <summary>The hex tips of a battle that the client only watches, made with the first such view.</summary>
    private BattleWatchTips? _watch;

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
        _shown = null;
        _screen.Take(map, _header);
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
        ReleaseOrders();
        _screen.GiveBack();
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
        BattleScreen.Dress(map, parts.Map, strategic, view);
        _orders.SetView(new BattleViewContext(parts.Map, strategic, world.Births, world.Viewer, world.Observing), view, board);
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
    /// <para>Purpose: A watcher has no order input, so it builds its own.</para>
    /// <para>When to use: For a watched battle and for a beat of the replay.</para>
    /// <para>Expected outcome: The view's sub-units as the viewer sees them, or from a party's side for an observer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view.</param>
    /// <param name="match">What the match knows around the battle.</param>
    private BattlePlanning PlanningOf(BattleView view, (BattleWorld World, MatchView Strategic) match) =>
        BattlePlanning.From(parts.Map, match.Strategic, view, match.World.Births, match.World.Viewer ?? view.Lead.Seat ?? view.Opposing.Seat ?? new SeatId(1));

    /// <summary>Gives the screen to the world map while the battle scene waits.</summary>
    /// <remarks>
    /// <para>Purpose: Playback takes the screen from a live battle.</para>
    /// <para>When to use: When the scene has been hidden.</para>
    /// <para>Expected outcome: The top bar, the markers and the scale bar are the world map's. The order input keeps its drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Suspend() => _screen.Uncover();

    /// <summary>Takes the screen for the battle scene again.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving playback returns to the battle.</para>
    /// <para>When to use: After <see cref="Suspend"/>, with the scene shown again.</para>
    /// <para>Expected outcome: The camera, the header and the player's choices are the battle's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The battle scene.</param>
    public void Resume(BattleMap map)
    {
        _shown = null;
        _screen.Take(map, _header);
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
    }

    /// <summary>Shows the facts of the battle in the header, and locks the orders when the battle takes none.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the title, the status, the force bar, Exit Battle and the order input in step with the battle. It redraws only when the words or numbers change, and reads the parties from the view each time, because a seat can change hands.</para>
    /// <para>When to use: Each frame while a battle is on screen.</para>
    /// <para>Expected outcome: The header follows the view, and Exit Battle shows and enables as the stage allows. The reference disables Exit after a party's Ready until the next beat or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">What the match knows around the battle.</param>
    /// <param name="view">The battle view on screen.</param>
    /// <param name="stage">The battle's stage.</param>
    /// <param name="input">Whether Ready was pressed for the beat on screen, and whether playback is opening over the battle, which holds Exit, the orders and the popups.</param>
    public void ShowFrame(BattleWorld world, BattleView view, BattleStage stage, (bool Pressed, bool Held) input)
    {
        (bool pressed, bool held) = input;
        if (world.View is not { } strategic)
        {
            return;
        }

        bool party = BattleParty.Of(view, world.Viewer, world.Observing);
        bool watching = BattleViewer.Watches(world.Observing, world.Viewer, view);
        bool playing = stage == BattleStage.Playing;
        var moment = new BattleMoment(playing, view.Beat, watching);
        if (_tips is not null)
        {
            _tips.Playing = playing;
        }

        if (_watch is not null)
        {
            _watch.Playing = playing;
        }

        // The world map takes no click while a turn plays back or waits on others, so a battle opens no popup then.
        parts.Theater.PopupsHeld = BattlePopups.Held(playing, held || party && pressed);
        BattleHeaderInput facts = BattleHeaderFacts.Of(parts.Map, strategic, view, moment, party ? world.Viewer : null);
        BattleHeaderModel model = BattleHeaderModel.Create(facts);
        if (model != _shown)
        {
            _shown = model;
            _header.Show(model);
        }

        _header.SetExit(BattleExit.IsVisible(stage), BattleExit.IsEnabled(stage, watching) && !held && !(party && pressed));
        if (_orders is not null)
        {
            _orders.Locked = stage != BattleStage.Planning || pressed || held;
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
        _screen.StopFollowing();
        ReleaseOrders();
        if (GodotObject.IsInstanceValid(_header) && _header.GetParent() is null)
        {
            _header.Free();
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
