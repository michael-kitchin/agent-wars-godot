using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The interface that stands over a match: top bar, console and toast.</summary>
/// <remarks>
/// <para>Purpose: Turns a view and the seats' statuses into the presentation models of the panels and shows them. It raises <see cref="ReadyChosen"/> when the Ready button is clicked and sends nothing itself.</para>
/// <para>When to use: The game client adds one when a match starts and calls <see cref="Update"/> with each view.</para>
/// <para>Expected outcome: The bar, the folded console and the toast over the map. Clicks on a panel stop there.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchChrome : Control
{
    /// <summary>The top bar.</summary>
    private readonly TopBar _bar = new() { Name = "TopBar" };

    /// <summary>The console.</summary>
    private readonly ConsoleFrame _console = new() { Name = "Console" };

    /// <summary>The toast.</summary>
    private readonly MapToast _toast = new() { Name = "Toast" };
    /// <summary>Plays the chimes of the match.</summary>
    private ChimePlayer _chimes = null!;

    /// <summary>The selection panel.</summary>
    private readonly SelectionPanel _panel = new();

    /// <summary>Draws the selection panel and the order rows.</summary>
    private PanelHost _panels = null!;

    /// <summary>The layer that popups open in.</summary>
    private readonly PopupLayer _popups = new() { Name = "Popups" };

    /// <summary>The dice chips of a playback.</summary>
    private readonly DiceChipLayer _chips = new() { Name = "DiceChips" };

    /// <summary>The Settings dialog.</summary>
    private SettingsDialog _settings = null!;

    /// <summary>The minimap.</summary>
    private readonly MinimapPanel _minimap = new() { Name = "Minimap" };

    /// <summary>The scale at the bottom center of the map.</summary>
    public MapScaleBar ScaleBar { get; } = new() { Name = "ScaleBar" };

    /// <summary>Whether a playback is on the map.</summary>
    private bool _playing;

    /// <summary>The turn that plays.</summary>
    private int _playingTurn;

    /// <summary>The map of the match.</summary>
    private GameMap? _map;

    /// <summary>The index of the flag picture for the map.</summary>
    private FlagAtlas? _atlas;

    /// <summary>Makes the origin flags of the view on screen, with their tips.</summary>
    private UnitFlags? _flags;

    /// <summary>The board on screen.</summary>
    private MapBoard? _board;

    /// <summary>The map input that holds the selection.</summary>
    private MapInput? _input;

    /// <summary>Says which map the panels, the callout and the Orders tab belong to.</summary>
    private PlayTheater? _theater;

    /// <summary>The stack callout's host.</summary>
    private CalloutHost _callouts = null!;

    /// <summary>The build markers over the map.</summary>
    private readonly BuildMarkerLayer _markers = new() { Name = "BuildMarkers" };

    /// <summary>The build markers and the build popup.</summary>
    private BuildHost _builds = null!;

    /// <summary>The view on screen.</summary>
    private MatchView? _view;

    /// <summary>The statuses on screen.</summary>
    private ImmutableArray<SeatStatus> _seats = [];

    /// <summary>The viewer, or null when every side is watched.</summary>
    private SeatId? _viewer;

    /// <summary>The seat that an observer looks as, or null for every side or when playing.</summary>
    private SeatId? _viewAs;

    /// <summary>The Ready button's state, clock and automatic press.</summary>
    private readonly ReadyControl _ready = new();

    /// <summary>The knocked-out and stopped dialogs.</summary>
    /// <remarks>
    /// <para>Purpose: The client opens them after a turn's playback and listens to their choices.</para>
    /// <para>When to use: Read by the client.</para>
    /// <para>Expected outcome: Hidden until opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public EndDialogLayer Ends { get; } = new() { Name = "Ends" };

    /// <summary>Whether the chrome sits over a replay of a recording.</summary>
    /// <remarks>
    /// <para>Purpose: A replay shows every side with no fog and takes no orders. Ready reads "Ready" and stays disabled, View as is locked, and the automatic advance is hidden.</para>
    /// <para>When to use: Set before the chrome enters the tree.</para>
    /// <para>Expected outcome: False for a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsReplay { get; init; }

    /// <summary>The player's saved choices for this computer.</summary>
    /// <remarks>
    /// <para>Purpose: The Settings dialog's This computer tab changes and saves them.</para>
    /// <para>When to use: Set before the chrome enters the tree.</para>
    /// <para>Expected outcome: Required.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ClientSettings Preferences { get; init; }

    /// <summary>The hired units of every side, where a replay knows them.</summary>
    /// <remarks>
    /// <para>Purpose: The Forces readout leaves them out. A view of a live match does not name them.</para>
    /// <para>When to use: Set by the replay before <see cref="Update"/>.</para>
    /// <para>Expected outcome: Null in a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<UnitId>? Mercenaries { get; set; }

    /// <summary>Raised when the player picks a side in View as. The seat is null for All sides.</summary>
    /// <remarks>
    /// <para>Purpose: The client asks the host to change the observer's view.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised for a side other than the current one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatId?>? ViewAsChosen;

    /// <summary>Raised when the Ready button is clicked.</summary>
    /// <remarks>
    /// <para>Purpose: The game client sends the request.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the press and the turn that the view shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReadyPress, int>? ReadyChosen;

    /// <summary>The orders that are drafted for the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The selection panel words each unit's order from the drafts and the standing orders.</para>
    /// <para>When to use: Set by the order input whenever the drafts change.</para>
    /// <para>Expected outcome: Empty until an order is drafted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrderDrafts Drafts
    {
        get => _panels.Drafts;
        set => _panels.Drafts = value;
    }

    /// <summary>The target that the strike list shows.</summary>
    /// <remarks>
    /// <para>Purpose: The order input reads it when a strike is placed.</para>
    /// <para>When to use: Read when planning.</para>
    /// <para>Expected outcome: Units until another is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StrikeTarget StrikeTarget => _panels.StrikeTarget;

    /// <summary>Raised when a cancel control of the selection panel or the Orders tab is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The order input cancels the unit's order.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the unit and whether the order is a draft.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitId, bool>? OrderCancelled;

    /// <summary>Raised when a mercenary's dismissal is confirmed.</summary>
    /// <remarks>
    /// <para>Purpose: The game client sends the edit.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the edit and the turn that the view shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatEdit, int>? EditChosen;

    /// <summary>Lays the interface out and connects the button.</summary>
    /// <remarks>
    /// <para>Purpose: The root ignores the mouse, so only the panels take clicks, and the camera sees all the rest.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The three parts in place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _settings = new SettingsDialog { Name = "Settings", Preferences = Preferences };
        _chimes = new ChimePlayer(Preferences, IsReplay) { Name = "Chimes" };
        AddChild(_chimes);
        _callouts = new CalloutHost(_popups);
        _builds = new BuildHost(_popups, _markers, () => _playing, () => _chips.Showing);
        _markers.RightEdge = ConsoleLeft;
        _panels = new PanelHost(_panel, _console, Context);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _chips.RightEdge = ConsoleLeft;
        AddChild(_chips);
        AddChild(_markers);
        AddChild(_minimap);
        _minimap.Modes = Preferences.MapModes;
        _minimap.MapRight = ConsoleLeft;
        AddChild(ScaleBar);
        AddChild(_bar);
        AddChild(_console);
        AddChild(_panel);
        AddChild(_toast);
        AddChild(_popups);
        AddChild(_settings);
        AddChild(Ends);
        _bar.ViewAs.Chosen += seat => ViewAsChosen?.Invoke(seat);
        _bar.SettingsButton.Pressed += _settings.Toggle;
        Options = new MatchOptionsEditor(_settings, !IsReplay);
        _panels.EditChosen += (edit, turn) => EditChosen?.Invoke(edit, turn);
        _callouts.EditChosen += (edit, turn) => EditChosen?.Invoke(edit, turn);
        _builds.EditChosen += (edit, turn) => EditChosen?.Invoke(edit, turn);
        _panels.OrderCancelled += (unit, isDraft) => OrderCancelled?.Invoke(unit, isDraft);
        _console.Orders.CancelPressed += row => OrderCancelled?.Invoke(row.Unit, row.IsDraft);
        _console.Orders.RowPressed += (unit, shift) => _theater?.Select(_theater.Selection.PressRow(unit, shift));
        _console.ReadyControl.PressedWith += press =>
        {
            if (_view is not null)
            {
                ReadyChosen?.Invoke(press, _view.TurnNumber);
            }
        };
    }

    /// <summary>Connects the chrome to the map's input.</summary>
    /// <remarks>
    /// <para>Purpose: The callout opens when a click asks for it, and the panels change the selection through the input.</para>
    /// <para>When to use: Once, after the map is built.</para>
    /// <para>Expected outcome: The chrome follows the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The map input.</param>
    /// <param name="theater">The theater that forwards the events of the active map.</param>
    public void Attach(MapInput input, PlayTheater theater)
    {
        _input = input;
        _theater = theater;
        _callouts.Attach(theater);
        _panels.Attach(theater);
    }

    /// <summary>Counts the seconds that a time on screen runs.</summary>
    /// <remarks>
    /// <para>Purpose: The Ready button's time updates once a second.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The button shows the new time when a new whole second begins, and everything is redrawn when an order was drafted or cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        _ready.Advance(delta);
        _builds.Tick(delta);
        if (_toast.Visible)
        {
            _toast.Place(ConsoleLeft(), Size);
        }

        if (_panels.RowsDirty && _view is not null)
        {
            Redraw();
        }
        else if (_ready.SecondChanged)
        {
            TickReady();
        }

        if (_viewer is null && _view is not null && _ready.ShouldPressTurn(_console.AutoAdvance.ButtonPressed && !_console.AutoAdvanceHeld, _view.TurnNumber))
        {
            ReadyChosen?.Invoke(ReadyPress.NextTurn, _view.TurnNumber);
        }
    }

    /// <summary>Whether the observer's next turn starts by itself.</summary>
    /// <remarks>
    /// <para>Purpose: The camera frames the units once each turn only while this is on.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: The footer checkbox's state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AutoAdvanceTicked => _console.AutoAdvance.ButtonPressed;

    /// <summary>Ticks or unticks the automatic advance.</summary>
    /// <remarks>
    /// <para>Purpose: Watch the rest starts with it ticked.</para>
    /// <para>When to use: By the client.</para>
    /// <para>Expected outcome: The footer checkbox shows the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ticked">Whether the next turn starts by itself.</param>
    public void SetAutoAdvance(bool ticked) => _console.AutoAdvance.ButtonPressed = ticked;

    /// <summary>Shows a view.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the view, resets the waiting time and redraws.</para>
    /// <para>When to use: When a view arrives, with the statuses it came with.</para>
    /// <para>Expected outcome: The bar and console show the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="view">The view.</param>
    /// <param name="board">The board read from the view.</param>
    /// <param name="seats">The public status of every seat.</param>
    /// <param name="viewer">The viewer, or null for every side.</param>
    public void Update(GameMap map, MatchView view, MapBoard board, ImmutableArray<SeatStatus> seats, SeatId? viewer, ImmutableArray<UnitBirth> births = default)
    {
        _map = map;
        _atlas ??= FlagAtlas.Load(map);
        _board = board;
        _minimap.ShowBoard();
        _view = view;
        _seats = seats;
        _viewer = board.IsObserving ? null : viewer;
        _viewAs = board.IsObserving ? viewer : null;
        _flags = new UnitFlags(_atlas, new UnitBonusTips(map, view, births));
        _callouts.Use(map, view, board, _flags, _viewer);
        _builds.Use(map, view, board, _viewer);
        if (IsReplay)
        {
            _playing = true;
            _playingTurn = view.TurnNumber;
        }

        _ready.Restart();
        _panels.RowsDirty = true;
        _panels.ResetDismiss();
        Redraw();
        RefreshPanel();
    }

    /// <summary>The editor of the Match tab of Settings.</summary>
    /// <remarks>
    /// <para>Purpose: The client gives it the right to change options and the way to send them, and reaches the Settings dialog through it.</para>
    /// <para>When to use: After the chrome is in the tree.</para>
    /// <para>Expected outcome: The chrome's one editor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchOptionsEditor Options { get; private set; } = null!;

    /// <summary>The minimap.</summary>
    /// <remarks>
    /// <para>Purpose: The client joins it to the map and feeds it each shown board.</para>
    /// <para>When to use: After the chrome is in the tree.</para>
    /// <para>Expected outcome: The chrome's one minimap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MinimapPanel Minimap => _minimap;

    /// <summary>Shows the relief choice in use in the Settings dialog.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog must match what the map draws.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: The dialog shows the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The value in use.</param>
    public void ShowRelief(AgentWars.Presentation.Surface.ReliefExaggeration relief) => _settings.Show(relief);

    /// <summary>Gives the left edge of the console.</summary>
    /// <remarks>
    /// <para>Purpose: The minimap keeps clear of it.</para>
    /// <para>When to use: Each frame, by the minimap.</para>
    /// <para>Expected outcome: A position in pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float ConsoleLeft() => _console.Position.X;

    /// <summary>The top bar, so the game menu can hang under its button.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="GameMenuHost"/> reads the menu button's place.</para>
    /// <para>When to use: After the chrome is in the tree.</para>
    /// <para>Expected outcome: The chrome's one top bar.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TopBar Bar => _bar;

    /// <summary>The console, so the reports can fill its Reports tab.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MatchReports"/> draws into the console and listens to its tab.</para>
    /// <para>When to use: After the chrome is in the tree.</para>
    /// <para>Expected outcome: The chrome's one console.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsoleFrame Console => _console;

    /// <summary>The toast, so a turn's summary can be shown on it.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MatchReports"/> shows a summary or a notice as an informational toast.</para>
    /// <para>When to use: After the chrome is in the tree.</para>
    /// <para>Expected outcome: The chrome's one toast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapToast ReportToast => _toast;

    /// <summary>The layer that draws dice chips.</summary>
    /// <remarks>
    /// <para>Purpose: The playback runner shows chips through it.</para>
    /// <para>When to use: After the chrome is in the tree.</para>
    /// <para>Expected outcome: The chrome's one chip layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DiceChipLayer Chips => _chips;

    /// <summary>Tells whether a popup, such as the stack callout or the build popup, or the Settings dialog is open.</summary>
    /// <remarks>
    /// <para>Purpose: The hex tooltip hides while a popup is open.</para>
    /// <para>When to use: Read each frame by the hex tips.</para>
    /// <para>Expected outcome: True while any popup or the Settings dialog shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PopupOpen => _popups.IsOpen || _settings.Visible;

    /// <summary>Tells whether a resolved turn plays back.</summary>
    /// <remarks>
    /// <para>Purpose: The hex tooltip shows during playback even with a unit selected.</para>
    /// <para>When to use: Read each frame by the hex tips.</para>
    /// <para>Expected outcome: True while the playback runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Playing => _playing;

    /// <summary>The Ready button's state and clock.</summary>
    /// <remarks>
    /// <para>Purpose: A battle gives it the state to show.</para>
    /// <para>When to use: When a battle opens and closes.</para>
    /// <para>Expected outcome: The chrome's one control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ReadyControl ReadyDriver => _ready;

    /// <summary>The build markers and the build popup.</summary>
    /// <remarks>
    /// <para>Purpose: The game client connects them to the map's camera.</para>
    /// <para>When to use: Once after the map is built, and each frame for the covered hexes.</para>
    /// <para>Expected outcome: The host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal BuildHost Builds => _builds;

    /// <summary>The marker layer.</summary>
    /// <remarks>
    /// <para>Purpose: The game client lowers the markers while T is held.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal BuildMarkerLayer Markers => _markers;

    /// <summary>Tells the chrome that a playback began or ended.</summary>
    /// <remarks>
    /// <para>Purpose: Ready reads Playback and selection and orders are off while it runs.</para>
    /// <para>When to use: When the playback runner starts or finishes a playback.</para>
    /// <para>Expected outcome: The bar and the panel are redrawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playing">Whether a playback is running.</param>
    /// <param name="turn">The turn that plays.</param>
    public void SetPlayback(bool playing, int turn)
    {
        _playing = playing;
        _playingTurn = turn;
        _panels.RowsDirty = true;
        Redraw();
        RefreshPanel();
    }

    /// <summary>Shows a message on the toast.</summary>
    /// <remarks>
    /// <para>Purpose: A refused request shows its text.</para>
    /// <para>When to use: When the host refuses a request.</para>
    /// <para>Expected outcome: The toast shows the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    public void Toast(string message)
    {
        _panels.ResetDismiss();
        _toast.Show(message);
        RefreshPanel();
    }

    /// <summary>Builds the models and draws them.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the host's statuses to the presentation's readiness records, so the models never see a host type.</para>
    /// <para>When to use: After a view, a playback or a change of the drafts.</para>
    /// <para>Expected outcome: The panels match the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Redraw()
    {
        _ready.Touch();
        if (_map is null || _view is null)
        {
            return;
        }

        ImmutableArray<SeatReadiness> readiness = MatchReadiness.Of(_seats, _view);
        ReadyState ready = _ready.Resolve(readiness, _viewer, _playing, _playingTurn);
        _chimes.Feed(ready);
        TopBarModel bar = TopBarModel.Create(_map, _view, readiness, _viewer, _ready.Shown, _viewAs);
        _bar.Show(Mercenaries is null ? bar : bar.WithMercenaries(_map, _view, Mercenaries));
        Options.Show(_view, _playing);
        _console.ReadyControl.Show(ready);
        if (_input is not null)
        {
            _input.Enabled = !_ready.InBattle && ready.Mode is ReadyMode.Ready or ReadyMode.AiThinking or ReadyMode.NextTurn;
        }

        ImmutableArray<SeatReadiness> active = [.. readiness.Where(seat => !seat.IsKnockedOut && seat.Seat != _viewer)];
        _panels.ShowRows(_map, _view, _atlas ?? FlagAtlas.Load(_map), _theater);
        _console.Show(_viewer is null, OrderRows.CountOf(_panels.Groups), _view.TurnNumber, active.Count(seat => seat.IsReady), active.Length, _theater?.Battle?.Planning.View.Beat);
        if (IsReplay)
        {
            _console.AutoAdvance.Visible = false;
            _bar.ViewAs.Locked = true;
        }
    }

    /// <summary>Redraws only the Ready button's label for the next whole second.</summary>
    /// <remarks>
    /// <para>Purpose: The waiting time is the only thing that changes each second, so the bar and the order rows stay as they are.</para>
    /// <para>When to use: When a new whole second begins.</para>
    /// <para>Expected outcome: The button shows the new time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void TickReady()
    {
        _ready.Touch();
        if (_view is null)
        {
            return;
        }

        ReadyState ready = _ready.Resolve(MatchReadiness.Of(_seats, _view), _viewer, _playing, _playingTurn);
        _console.ReadyControl.Show(ready);
        _chimes.Feed(ready);
    }

    /// <summary>Tells the chimes that a view is shown for good.</summary>
    /// <remarks>
    /// <para>Purpose: The double chime plays once when the view holds the match's result.</para>
    /// <para>When to use: When a view is shown after its playback.</para>
    /// <para>Expected outcome: A sound or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasResult">Whether the view holds the result.</param>
    public void ViewShown(bool hasResult) => _chimes.ViewShown(hasResult);

    /// <summary>Shows the selection panel for the current selection, or hides it.</summary>
    /// <remarks>
    /// <para>Purpose: The panel's model is built from the view, the board, the selection, the drafts and the aim.</para>
    /// <para>When to use: When the selection, the view or the drafts change.</para>
    /// <para>Expected outcome: The panel shows the selected units, or is hidden when none is selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void RefreshPanel() => _panels.RefreshPanel();

    /// <summary>Gives the facts that the panels draw from.</summary>
    /// <remarks>
    /// <para>Purpose: The panel host asks for them when it redraws, so it keeps no copy.</para>
    /// <para>When to use: By the panel host.</para>
    /// <para>Expected outcome: The facts, or null before the first view or before the map input is attached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PanelContext? Context() =>
        _map is null || _view is null || _board is null || _flags is null || _theater is null
            ? null
            : new PanelContext { Map = _map, View = _view, Board = _board, Atlas = _flags, Input = _theater, Playing = _playing };
}
