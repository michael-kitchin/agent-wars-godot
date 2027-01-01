using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Godot.Play;

/// <summary>What the selection panel and the Orders tab need to draw.</summary>
/// <remarks>
/// <para>Purpose: Keeps the match facts of one redraw together, so <see cref="PanelHost"/> holds no copy of the chrome's fields.</para>
/// <para>When to use: <see cref="MatchChrome"/> makes one on demand.</para>
/// <para>Expected outcome: Immutable values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record PanelContext
{
    /// <summary>The match's map.</summary>
    public required GameMap Map { get; init; }

    /// <summary>The view on screen.</summary>
    public required MatchView View { get; init; }

    /// <summary>The board on screen.</summary>
    public required MapBoard Board { get; init; }

    /// <summary>The index of the flag picture.</summary>
    public required UnitFlags Atlas { get; init; }

    /// <summary>The map input that holds the selection.</summary>
    public required PlayTheater Input { get; init; }

    /// <summary>Whether a playback is on the map.</summary>
    public required bool Playing { get; init; }
}

/// <summary>Draws the selection panel and the Orders tab's rows, and steps a mercenary's Dismiss.</summary>
/// <remarks>
/// <para>Purpose: Holds the state that those two panels keep between redraws: the drafts, the rows last shown and the Dismiss that waits for a confirmation.</para>
/// <para>When to use: <see cref="MatchChrome"/> makes one with the two panels and asks for a context when it needs one.</para>
/// <para>Expected outcome: The panels match the context that the chrome gives.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PanelHost
{
    /// <summary>The selection panel.</summary>
    private readonly SelectionPanel _panel;

    /// <summary>The console, whose Orders tab shows the rows.</summary>
    private readonly ConsoleFrame _console;

    /// <summary>Gives the facts to draw, or null before the first view.</summary>
    private readonly Func<PanelContext?> _context;

    /// <summary>The theater that says which map the panel belongs to, set once by <see cref="Attach"/>.</summary>
    private PlayTheater? _theater;

    /// <summary>The view that <see cref="_tipContext"/> was made from.</summary>
    private MatchView? _tipView;

    /// <summary>The facts that hex tooltips read, for <see cref="_tipView"/>.</summary>
    private HexTooltipContext? _tipContext;

    /// <summary>The mercenary whose Dismiss waits for a confirmation, or null.</summary>
    private UnitId? _dismissPending;

    /// <summary>Whether a confirmed dismiss waits for the host's answer.</summary>
    private bool _dismissSent;

    /// <summary>The drafts last given.</summary>
    private OrderDrafts _drafts = OrderDrafts.Empty;

    /// <summary>Whether the order rows last marked belong to a battle.</summary>
    private bool _rowsOfBattle;

    /// <summary>The order rows last shown.</summary>
    private ImmutableArray<ImmutableArray<OrderRow>> _groups = [];

    /// <summary>Joins the host to the panels it draws.</summary>
    /// <remarks>
    /// <para>Purpose: Wires the selection panel's Dismiss and order cancel controls.</para>
    /// <para>When to use: Once, from the chrome's constructor path.</para>
    /// <para>Expected outcome: A host that raises <see cref="EditChosen"/> and <see cref="OrderCancelled"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="panel">The selection panel.</param>
    /// <param name="console">The console.</param>
    /// <param name="context">Gives the facts to draw.</param>
    public PanelHost(SelectionPanel panel, ConsoleFrame console, Func<PanelContext?> context)
    {
        _panel = panel;
        _console = console;
        _context = context;
        _panel.DismissPressed += OnDismissPressed;
        _panel.OrderCancelRequested += unit => OrderCancelled?.Invoke(unit, _theater?.InBattle == true || _drafts.Has(unit));
    }

    /// <summary>Raised when a cancel control of the selection panel is pressed.</summary>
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

    /// <summary>The orders that are drafted for the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The selection panel words each unit's order from the drafts and the standing orders.</para>
    /// <para>When to use: Set by the order input whenever the drafts change.</para>
    /// <para>Expected outcome: Empty until an order is drafted. A change marks the rows dirty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrderDrafts Drafts
    {
        get => _drafts;
        set
        {
            _drafts = value;
            RowsDirty = true;
        }
    }

    /// <summary>Whether the Orders tab's rows must be worked out again.</summary>
    /// <remarks>
    /// <para>Purpose: The rows change with a view, a playback or a draft, and several drafts can change in one frame.</para>
    /// <para>When to use: Set when one of those changes, cleared when the rows are made.</para>
    /// <para>Expected outcome: True until the next <see cref="ShowRows"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RowsDirty { get; set; } = true;

    /// <summary>The order rows last shown.</summary>
    /// <remarks>
    /// <para>Purpose: The console counts them.</para>
    /// <para>When to use: After <see cref="ShowRows"/>.</para>
    /// <para>Expected outcome: Default before the first rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ImmutableArray<OrderRow>> Groups => _groups;

    /// <summary>The target that the strike list shows.</summary>
    /// <remarks>
    /// <para>Purpose: The order input reads it when a strike is placed.</para>
    /// <para>When to use: Read when planning.</para>
    /// <para>Expected outcome: Units until another is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StrikeTarget StrikeTarget => _panel.StrikeTarget;

    /// <summary>Connects the panels to the map's input.</summary>
    /// <remarks>
    /// <para>Purpose: The panels change the selection and the aim through the input.</para>
    /// <para>When to use: Once, after the map is built.</para>
    /// <para>Expected outcome: The panels follow the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The map input.</param>
    public void Attach(PlayTheater input)
    {
        _theater = input;
        input.Changed += RefreshPanel;
        input.Changed += RefreshOrderSelection;
        input.Changed += MarkBattleRows;
        _panel.CloseRequested += input.Clear;
        _panel.AimPressed += input.ToggleAim;
    }

    /// <summary>Marks the order rows for a new layout on each change of a battle, and on the change that leaves it.</summary>
    private void MarkBattleRows()
    {
        bool inBattle = _theater?.InBattle == true;
        RowsDirty |= inBattle || _rowsOfBattle;
        _rowsOfBattle = inBattle;
    }

    /// <summary>Forgets a Dismiss that waits, for a new view or a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: A pending confirmation belongs to the view it was asked on.</para>
    /// <para>When to use: When a view arrives, and when a toast shows.</para>
    /// <para>Expected outcome: No Dismiss waits and none is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ResetDismiss()
    {
        _dismissPending = null;
        _dismissSent = false;
    }

    /// <summary>Works out the order rows again when they are dirty, and shows them.</summary>
    /// <remarks>
    /// <para>Purpose: The Orders tab shows the rows of the drafts and the standing orders.</para>
    /// <para>When to use: From the chrome's redraw.</para>
    /// <para>Expected outcome: The rows are current, and <see cref="RowsDirty"/> is false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="view">The view on screen.</param>
    /// <param name="atlas">The index of the flag picture.</param>
    /// <param name="input">The map input, or null.</param>
    public void ShowRows(GameMap map, MatchView view, FlagAtlas atlas, PlayTheater? input)
    {
        if (RowsDirty || _groups.IsDefault)
        {
            RowsDirty = false;
            _groups = input?.Battle is { } face ? BattleOrderRows.Of(face.Planning, face.Drafts) : OrderRows.Of(map, view, _drafts);
            _console.Orders.Show(_groups, atlas, input?.Selection ?? UnitSelection.Empty);
        }
    }

    /// <summary>Marks the rows of the selected units.</summary>
    /// <remarks>
    /// <para>Purpose: A row whose unit is selected has a gold dot and a gold ground.</para>
    /// <para>When to use: When the selection changes.</para>
    /// <para>Expected outcome: The Orders tab shows the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void RefreshOrderSelection()
    {
        if (_context() is { } context && !_groups.IsDefault)
        {
            _console.Orders.Show(_groups, context.Atlas.Atlas, context.Input.Selection);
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
        if (_context() is not { } context)
        {
            return;
        }

        SelectionPanelModel? model = context.Input.Battle is { } face ? BattleModel(face, context) : SelectionPanelModel.Create(new SelectionPanelInput
        {
            Map = context.Map,
            View = context.View,
            Board = context.Board,
            Selection = context.Input.Selection,
            Drafts = _drafts,
            Aim = context.Input.Aim,
            DismissPending = _dismissPending,
            PlaybackRunning = context.Playing,
            ObservedHex = context.Input.SelectedHex,
            Context = TipContext(context),
        });
        if (model is null)
        {
            _panel.HideSelection();
            return;
        }

        _panel.Show(model, context.Input.Battle is { } shown ? context.Atlas.ForBattle(shown.Planning) : context.Atlas, context.Input.Aim, _dismissSent);
    }

    /// <summary>Makes the panel's model for a battle that the player fights.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's selection panel reads the battle as the rules see it, never the world's view.</para>
    /// <para>When to use: When the theater is in a battle.</para>
    /// <para>Expected outcome: The model, or null when nothing is selected or picked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="face">The battle.</param>
    /// <param name="context">The facts of the world, for the selection and aim.</param>
    private static SelectionPanelModel? BattleModel(BattleFace face, PanelContext context) =>
        SelectionPanelModel.ForBattle(new BattleSelectionInput
        {
            Planning = face.Planning,
            Board = face.Board,
            Selection = context.Input.Selection,
            Drafts = face.Drafts,
            Aim = context.Input.Aim,
            PlaybackRunning = face.Playing,
        });

    /// <summary>Gives the facts that hex tooltips read, for the view on screen.</summary>
    /// <remarks>
    /// <para>Purpose: The panel names the place and writes the weather, tech and production chips from the same sources as the hex tooltip. Building the planning state is not free, so it is kept for as long as the view stays the same.</para>
    /// <para>When to use: By <see cref="RefreshPanel"/>.</para>
    /// <para>Expected outcome: A context for the context's view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The panel's facts.</param>
    private HexTooltipContext TipContext(PanelContext context)
    {
        if (_tipView is null || !ReferenceEquals(_tipView, context.View))
        {
            _tipContext = new HexTooltipContext(context.Map, PlanningState.From(context.Map, context.View), context.Board.Viewer, HexCodes.For(context.Map));
            _tipView = context.View;
        }

        return _tipContext!;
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
                if (_context() is { } context)
                {
                    context.Input.Dismissed(unit);
                    EditChosen?.Invoke(new DismissMercenaryEdit(unit), context.View.TurnNumber);
                }

                break;
        }

        RefreshPanel();
    }
}
