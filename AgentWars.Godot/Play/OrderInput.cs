using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;

namespace AgentWars.Godot.Play;

/// <summary>Turns double-clicks, aim buttons and the Orders tab into orders.</summary>
/// <remarks>
/// <para>Purpose: Joins <see cref="MapInput"/>, <see cref="OrderPlanner"/>, <see cref="OrderDrafts"/> and the match session. The planner decides what a double-click means. This class sends marches as standing-order edits, keeps the drafts of the turn, shows a refusal on the toast and keeps the lines on the map up to date. It builds the planner once for each view, not for each pointer move.</para>
/// <para>When to use: The game client makes one for each match and calls <see cref="SetView"/> with each view.</para>
/// <para>Expected outcome: A queued targeted order clears the selection and the aim. A refusal keeps both. A resolved turn clears the drafts, and Un-ready or a refusal leaves them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class OrderInput
{
    /// <summary>The map of the match.</summary>
    private readonly GameMap _map;

    /// <summary>The map input that holds the selection and the aim.</summary>
    private readonly MapInput _input;

    /// <summary>The layer that draws the lines.</summary>
    private readonly OrderLayer _layer;

    /// <summary>Sends a seat edit for a turn.</summary>
    private readonly Action<SeatEdit, int> _send;

    /// <summary>Shows a refusal.</summary>
    private readonly Action<string> _toast;

    /// <summary>Gives the target that the strike list shows.</summary>
    private readonly Func<StrikeTarget> _strikeTarget;

    /// <summary>The view that the planner was built for.</summary>
    private MatchView? _view;

    /// <summary>The board of that view.</summary>
    private MapBoard? _board;

    /// <summary>The planner for the view, or null when this seat cannot plan.</summary>
    private OrderPlanner? _planner;

    /// <summary>The state that the planner works on.</summary>
    private MatchState? _state;

    /// <summary>The seat that gives orders, or null.</summary>
    private SeatId? _seat;

    /// <summary>The line of the hover preview, empty when there is none.</summary>
    private HoverRoute _preview = HoverRoute.None;

    /// <summary>Whether playback has taken the lines off the map.</summary>
    private bool _hidden;

    /// <summary>Builds the order input.</summary>
    /// <remarks>
    /// <para>Purpose: Connects to the map input's double-click, hover and change events.</para>
    /// <para>When to use: Once, after the match map and the chrome are built.</para>
    /// <para>Expected outcome: Double-clicks on the map plan orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="input">The map input.</param>
    /// <param name="layer">The layer that draws lines.</param>
    /// <param name="send">Sends an edit with the turn number.</param>
    /// <param name="toast">Shows a sentence on the toast.</param>
    /// <param name="strikeTarget">Reads the chosen strike target.</param>
    public OrderInput(GameMap map, MapInput input, OrderLayer layer, Action<SeatEdit, int> send, Action<string> toast, Func<StrikeTarget> strikeTarget)
    {
        _map = map;
        _input = input;
        _layer = layer;
        _send = send;
        _toast = toast;
        _strikeTarget = strikeTarget;
        input.DoubleClickHandler = OnDoubleClick;
        input.HoverChanged += _ => Redraw();
        input.Changed += Redraw;
    }

    /// <summary>The orders that are drafted for the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ready sends them, and the panels word them.</para>
    /// <para>When to use: Read when Ready is pressed and after <see cref="DraftsChanged"/>.</para>
    /// <para>Expected outcome: Empty after a resolved turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrderDrafts Drafts { get; private set; } = OrderDrafts.Empty;

    /// <summary>Raised when the drafts changed.</summary>
    /// <remarks>
    /// <para>Purpose: The panels and the Orders tab redraw.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised after each change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? DraftsChanged;

    /// <summary>Raised when the player gives or cancels an order on the map, not when a view changes the drafts.</summary>
    /// <remarks>
    /// <para>Purpose: The Ready that the game presses after a battle leaves a player alone who took over.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: One event for each gesture or cancel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Gestured;

    /// <summary>Takes a new view.</summary>
    /// <remarks>
    /// <para>Purpose: A resolved turn clears the drafts, any other view keeps those whose units still exist, and the planner is built again for the new state.</para>
    /// <para>When to use: After each view, once the map input has the new board.</para>
    /// <para>Expected outcome: The planner and the lines match the view. A seat that is not planning has no planner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="board">The board read from it.</param>
    /// <param name="viewer">The viewer, or null for every side.</param>
    public void SetView(MatchView view, MapBoard board, SeatId? viewer)
    {
        bool keep = DraftKeeping.Keeps(_view?.TurnNumber, _seat, view.TurnNumber, viewer);
        _view = view;
        _board = board;
        _seat = viewer;
        _state = null;
        _planner = null;
        if (viewer is { } seat && view.Phase == MatchPhase.Planning)
        {
            _state = PlanningState.From(_map, view);
            _planner = new OrderPlanner(_map, _state, seat);
        }

        Drafts = keep ? Drafts.KeepingUnits(view.Own.Units.Select(unit => unit.Id).ToHashSet()) : OrderDrafts.Empty;
        DraftsChanged?.Invoke();
        Redraw();
    }

    /// <summary>Drops a unit's drafted orders, or cancels its march.</summary>
    /// <remarks>
    /// <para>Purpose: The cancel control of the Orders tab and the selection panel. A march is a standing order that the host holds, so it is cancelled with an edit. Everything else is a draft.</para>
    /// <para>When to use: When a row's cancel control is pressed.</para>
    /// <para>Expected outcome: The order is gone, or its cancel edit is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="isDraft">Whether the row is a draft.</param>
    public void Cancel(UnitId unit, bool isDraft)
    {
        Gestured?.Invoke();
        if (isDraft)
        {
            Drafts = Drafts.Without(unit);
            DraftsChanged?.Invoke();
            Redraw();
        }
        else if (_view is not null)
        {
            _send(new CancelOrderEdit(unit), _view.TurnNumber);
        }
    }

    /// <summary>Plans an order from a double-click.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the planner what the double-click means for the selection that the gesture began with, and applies the answer.</para>
    /// <para>When to use: Called by the map input on a double-click.</para>
    /// <para>Expected outcome: True when the double-click was used. Ignore means it was not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="click">The double-click.</param>
    private bool OnDoubleClick(MapInput.DoubleClick click)
    {
        if (_planner is null || _view is null)
        {
            return false;
        }

        Gestured?.Invoke();
        OrderPlan plan = _planner.Plan(Drafts, new PlanRequest { Selection = click.Selection, Target = click.Cell, Mode = _input.Aim, StrikeTarget = _strikeTarget(), OnPiece = click.OnPiece });
        switch (plan.Kind)
        {
            case PlanKind.Refused:
                _toast(plan.Refusal ?? "The order was refused.");
                return true;
            case PlanKind.Deselect:
                _input.Select(UnitSelection.Empty);
                return true;
            case PlanKind.March:
                foreach (StandingOrderRequest march in plan.Marches)
                {
                    _send(new AssignOrderEdit(march.Unit, march.Type, march.Target, march.TargetUnit, march.MaxDistance, [], march.AvoidsEnemies) { EngagesEnRoute = march.EngagesEnRoute }, _view.TurnNumber);
                }

                _input.Select(UnitSelection.Empty);
                return true;
            case PlanKind.Drafts:
                Drafts = plan.Drafts ?? Drafts;
                _input.Select(UnitSelection.Empty);
                DraftsChanged?.Invoke();
                Redraw();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Takes the lines of the live turn off the map, or lets them back.</summary>
    /// <remarks>
    /// <para>Purpose: Playback draws past turns on the same map, and the pointer still moves over it. The live turn's orders belong to none of them.</para>
    /// <para>When to use: True when playback starts, false before the live view is drawn again.</para>
    /// <para>Expected outcome: While true, no line, reach outline or preview shows, whatever changes. The drafts stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hidden">Whether the lines are hidden.</param>
    public void Hide(bool hidden)
    {
        _hidden = hidden;
        if (hidden)
        {
            _layer.Show(null, [], [], null);
        }
        else
        {
            Redraw();
        }
    }

    /// <summary>Builds the lines and the reach outline again and shows them.</summary>
    /// <remarks>
    /// <para>Purpose: The lines are those of the standing marches and the drafts, the hover preview, and the reach of the aim that is on.</para>
    /// <para>When to use: After a view, after the drafts or the selection change, and when the hover hex changes.</para>
    /// <para>Expected outcome: The order layer shows the current lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Redraw()
    {
        if (_view is null || _hidden)
        {
            return;
        }

        _preview = HoverPreview();
        ImmutableArray<OrderLineSpec> lines = _seat is null ? [] : [.. OrderLines.Of(_view, Drafts), .. _preview.Lines];
        _layer.Show(_seat, lines, ReachLoops(), _preview.InvalidAt);
    }

    /// <summary>Works out the route that a double-click would order.</summary>
    /// <remarks>
    /// <para>Purpose: With units selected and the pointer over a hex, a preview shows the route of every selected stack, or with an aim on the crimson arrow of every shooting stack, or an X when any selected unit could not take the order. It asks the same rules as the order itself.</para>
    /// <para>When to use: By <see cref="Redraw"/>.</para>
    /// <para>Expected outcome: The preview, or nothing when the order would be ignored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HoverRoute HoverPreview()
    {
        if (_input.Hover is not { } hex || _state is not { } state || _seat is not { } seat || _input.Selection.IsEmpty)
        {
            return HoverRoute.None;
        }

        return _input.Aim == AimMode.None
            ? HoverRoutes.For(_map, state, seat, _input.Selection.Units, hex)
            : AimRoutes.For(_map, state, seat, new PlanRequest { Selection = _input.Selection.Units, Target = hex, Mode = _input.Aim, StrikeTarget = _strikeTarget() });
    }

    /// <summary>Gives the loops of the reach outline of the aim that is on.</summary>
    /// <remarks>
    /// <para>Purpose: A ranged, strike or air-drop aim outlines the hexes in reach of the selection. A launch draws none.</para>
    /// <para>When to use: By <see cref="Redraw"/>.</para>
    /// <para>Expected outcome: The loops, or none when no aim applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableArray<ImmutableArray<LatLng>> ReachLoops()
    {
        if (_board is null || _input.Aim is AimMode.None or AimMode.Launch || _input.Selection.IsEmpty)
        {
            return [];
        }

        (UnitType Type, HexCell Cell)[] units =
        [
            .. _board.Piles.SelectMany(pile => pile.Units).Where(unit => _input.Selection.Contains(unit.Id)).Select(unit => (unit.Type, unit.Cell)),
        ];
        IReadOnlySet<HexCell> reach = _input.Aim == AimMode.Ranged ? RangePerimeter.RangedReach(_map, units) : RangePerimeter.StrikeReach(_map, units);
        return RangePerimeter.Loops(reach);
    }
}
