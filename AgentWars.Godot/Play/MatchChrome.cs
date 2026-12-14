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

    /// <summary>The selection panel.</summary>
    private readonly SelectionPanel _panel = new();

    /// <summary>The mercenary whose Dismiss waits for a confirmation, or null.</summary>
    private UnitId? _dismissPending;

    /// <summary>Whether a confirmed dismiss waits for the host's answer.</summary>
    private bool _dismissSent;

    /// <summary>The layer that popups open in.</summary>
    private readonly PopupLayer _popups = new() { Name = "Popups" };

    /// <summary>The dice chips of a playback.</summary>
    private readonly DiceChipLayer _chips = new() { Name = "DiceChips" };

    /// <summary>The Settings dialog.</summary>
    private readonly SettingsDialog _settings = new() { Name = "Settings" };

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

    /// <summary>The board on screen.</summary>
    private MapBoard? _board;

    /// <summary>The map input that holds the selection.</summary>
    private MapInput? _input;

    /// <summary>The stack callout's host.</summary>
    private CalloutHost _callouts = null!;

    /// <summary>The view on screen.</summary>
    private MatchView? _view;

    /// <summary>The statuses on screen.</summary>
    private ImmutableArray<SeatStatus> _seats = [];

    /// <summary>The viewer, or null when every side is watched.</summary>
    private SeatId? _viewer;

    /// <summary>The seat that an observer looks as, or null for every side or when playing.</summary>
    private SeatId? _viewAs;

    /// <summary>The state of the Ready button, as last drawn.</summary>
    private ReadyState? _ready;

    /// <summary>The turn that the automatic advance last asked for.</summary>
    private int _askedTurn;

    /// <summary>The knocked-out and match-over dialogs.</summary>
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

    /// <summary>The hired units of every side, where a replay knows them.</summary>
    /// <remarks>
    /// <para>Purpose: The Forces readout leaves them out. A view of a live match does not name them.</para>
    /// <para>When to use: Set by the replay before <see cref="Update"/>.</para>
    /// <para>Expected outcome: Null in a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<UnitId>? Mercenaries { get; set; }

    /// <summary>Seconds since the last view.</summary>
    private double _waited;

    /// <summary>The whole second that the panels last showed.</summary>
    private int _shown = -1;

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
        get => _drafts;
        set
        {
            _drafts = value;
            _rowsDirty = true;
        }
    }

    /// <summary>The drafts last given.</summary>
    private OrderDrafts _drafts = OrderDrafts.Empty;

    /// <summary>Whether the Orders tab's rows must be worked out again.</summary>
    /// <remarks>
    /// <para>Purpose: The rows change with a view, a playback or a draft, and several drafts can change in one frame.</para>
    /// <para>When to use: Set when one of those changes, cleared when the rows are made.</para>
    /// <para>Expected outcome: True until the next redraw, which <see cref="_Process"/> makes in the next frame at the latest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _rowsDirty = true;

    /// <summary>The target that the strike list shows.</summary>
    /// <remarks>
    /// <para>Purpose: The order input reads it when a strike is placed.</para>
    /// <para>When to use: Read when planning.</para>
    /// <para>Expected outcome: Units until another is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StrikeTarget StrikeTarget => _panel.StrikeTarget;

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
        _callouts = new CalloutHost(_popups);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _chips.RightEdge = ConsoleLeft;
        AddChild(_chips);
        AddChild(_minimap);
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
        _settings.ReliefChosen += relief => ReliefChosen?.Invoke(relief);
        _panel.DismissPressed += OnDismissPressed;
        _panel.OrderCancelRequested += unit => OrderCancelled?.Invoke(unit, Drafts.Has(unit));
        _console.Orders.CancelPressed += row => OrderCancelled?.Invoke(row.Unit, row.IsDraft);
        _console.Orders.RowPressed += (unit, shift) => _input?.Select(_input.Selection.PressRow(unit, shift));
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
    public void Attach(MapInput input)
    {
        _input = input;
        _callouts.Attach(input);
        input.Changed += RefreshPanel;
        input.Changed += RefreshOrderSelection;
        _panel.CloseRequested += input.Clear;
        _panel.AimPressed += input.ToggleAim;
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
        _waited += delta;
        if (_toast.Visible)
        {
            _toast.Place(ConsoleLeft(), Size);
        }

        if (_rowsDirty && _view is not null)
        {
            Redraw();
        }
        else if ((int)_waited != _shown)
        {
            TickReady();
        }

        if (_viewer is null && _view is not null && _ready is { } ready && AutoAdvance.ShouldPress(ready, _console.AutoAdvance.ButtonPressed, _view.TurnNumber, _askedTurn))
        {
            _askedTurn = _view.TurnNumber;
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
    public void Update(GameMap map, MatchView view, MapBoard board, ImmutableArray<SeatStatus> seats, SeatId? viewer)
    {
        _map = map;
        _atlas ??= FlagAtlas.Load(map);
        _board = board;
        _minimap.ShowBoard();
        _view = view;
        _seats = seats;
        _viewer = board.IsObserving ? null : viewer;
        _viewAs = board.IsObserving ? viewer : null;
        _callouts.Use(map, view, board, _atlas, _viewer);
        if (IsReplay)
        {
            _playing = true;
            _playingTurn = view.TurnNumber;
        }

        _waited = 0.0;
        _rowsDirty = true;
        _dismissPending = null;
        _dismissSent = false;
        Redraw();
        RefreshPanel();
    }

    /// <summary>Raised when the player picks a relief value in Settings.</summary>
    /// <remarks>
    /// <para>Purpose: The game client applies it to the map and keeps it.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised for each pick.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<AgentWars.Presentation.Surface.ReliefExaggeration>? ReliefChosen;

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

    /// <summary>The layer that draws dice chips.</summary>
    /// <remarks>
    /// <para>Purpose: The playback runner shows chips through it.</para>
    /// <para>When to use: After the chrome is in the tree.</para>
    /// <para>Expected outcome: The chrome's one chip layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DiceChipLayer Chips => _chips;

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
        _rowsDirty = true;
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
        _dismissSent = false;
        _dismissPending = null;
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
        _shown = (int)_waited;
        if (_map is null || _view is null)
        {
            return;
        }

        ImmutableArray<SeatReadiness> readiness = MatchReadiness.Of(_seats, _view);
        int wait = _shown;
        ReadyState ready = MatchReadiness.StateOf(readiness, _viewer, wait, _playing, _playingTurn);
        _ready = ready;
        TopBarModel bar = TopBarModel.Create(_map, _view, readiness, _viewer, wait, _viewAs);
        _bar.Show(Mercenaries is null ? bar : bar.WithMercenaries(_map, _view, Mercenaries));
        _console.ReadyControl.Show(ready);
        if (_input is not null)
        {
            _input.Enabled = ready.Mode is ReadyMode.Ready or ReadyMode.AiThinking or ReadyMode.NextTurn;
        }

        ImmutableArray<SeatReadiness> active = [.. readiness.Where(seat => !seat.IsKnockedOut && seat.Seat != _viewer)];
        if (_rowsDirty || _groups.IsDefault)
        {
            _rowsDirty = false;
            _groups = OrderRows.Of(_map, _view, Drafts);
            _console.Orders.Show(_groups, _atlas ?? FlagAtlas.Load(_map), _input?.Selection ?? UnitSelection.Empty);
        }

        _console.Show(_viewer is null, OrderRows.CountOf(_groups), _view.TurnNumber, active.Count(seat => seat.IsReady), active.Length);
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
        _shown = (int)_waited;
        if (_view is null)
        {
            return;
        }

        _ready = MatchReadiness.StateOf(MatchReadiness.Of(_seats, _view), _viewer, _shown, _playing, _playingTurn);
        _console.ReadyControl.Show(_ready);
    }

    /// <summary>The order rows last shown.</summary>
    private ImmutableArray<ImmutableArray<OrderRow>> _groups = [];

    /// <summary>Marks the rows of the selected units.</summary>
    /// <remarks>
    /// <para>Purpose: A row whose unit is selected has a gold dot and a gold ground.</para>
    /// <para>When to use: When the selection changes.</para>
    /// <para>Expected outcome: The Orders tab shows the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void RefreshOrderSelection()
    {
        if (_map is not null && !_groups.IsDefault)
        {
            _console.Orders.Show(_groups, _atlas ?? FlagAtlas.Load(_map), _input?.Selection ?? UnitSelection.Empty);
        }
    }

    /// <summary>Shows the selection panel for the current selection, or hides it.</summary>
    /// <remarks>
    /// <para>Purpose: The panel's model is built from the view, the board, the selection, the drafts and the aim.</para>
    /// <para>When to use: When the selection, the view or the drafts change.</para>
    /// <para>Expected outcome: The panel shows the selected units, or is hidden when none is selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void RefreshPanel()
    {
        if (_map is null || _view is null || _board is null || _atlas is null || _input is null)
        {
            return;
        }

        SelectionPanelModel? model = SelectionPanelModel.Create(new SelectionPanelInput
        {
            Map = _map,
            View = _view,
            Board = _board,
            Selection = _input.Selection,
            Drafts = Drafts,
            Aim = _input.Aim,
            DismissPending = _dismissPending,
            PlaybackRunning = _playing,
            ObservedHex = _input.SelectedHex,
        });
        if (model is null)
        {
            _panel.HideSelection();
            return;
        }

        _panel.Show(model, _atlas, _input.Aim, _dismissSent);
    }

    /// <summary>Steps a mercenary's Dismiss.</summary>
    /// <remarks>
    /// <para>Purpose: Dismiss asks for a confirmation, Cancel goes back, and Confirm sends the edit and waits for the host. Cancel and Confirm stay off until the host answers.</para>
    /// <para>When to use: When the panel reports a press on a Dismiss control.</para>
    /// <para>Expected outcome: The pending unit changes, or the edit is sent and the unit leaves the selection with every aim off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The mercenary.</param>
    /// <param name="step">Confirming for Dismiss, None for Cancel, Available for Confirm.</param>
    private void OnDismissPressed(UnitId unit, DismissStep step)
    {
        switch (step)
        {
            case DismissStep.Confirming:
                _dismissPending = unit;
                break;
            case DismissStep.None:
                _dismissPending = null;
                break;
            default:
                _dismissSent = true;
                _input?.Dismissed(unit);
                if (_view is not null)
                {
                    EditChosen?.Invoke(new DismissMercenaryEdit(unit), _view.TurnNumber);
                }

                break;
        }

        RefreshPanel();
    }
}
