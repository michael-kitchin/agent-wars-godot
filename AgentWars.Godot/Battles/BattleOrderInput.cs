using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;

namespace AgentWars.Godot.Battles;

/// <summary>Turns the clicks of a battle that the player fights into drafts, lines and cargo edits.</summary>
/// <remarks>
/// <para>Purpose: Mirrors <see cref="OrderInput"/> for a battle: gestures go to the battle order planner, its result to the drafts, and the lines, the reach ring and the hover route to the battle's order layer. It keeps no rule.</para>
/// <para>When to use: One for a battle's scene, made by <see cref="BattleWiring"/> and fed by each shown view.</para>
/// <para>Expected outcome: A party gets orders, and an observer or a client that stopped being a party gets none. Nothing is decided once at the opening.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The battle's scene.</param>
/// <param name="theater">Says which map the panels belong to.</param>
/// <param name="hooks">What the order input asks of the screen.</param>
/// <param name="editCargo">Sends a cargo edit of the battle.</param>
internal sealed class BattleOrderInput(BattleMap map, PlayTheater theater, BattleOrderHooks hooks, Action<HexCell, SubUnitId, int, SubUnitId?> editCargo)
{
    private MapInput? _input;

    private BattlePlanning? _planning;

    /// <summary>The battle after the beat that plays back, or null when none plays. Only the lines of the marches that go on are drawn from it.</summary>
    private BattlePlanning? _after;

    /// <summary>What the last shown view came with.</summary>
    private BattleViewContext? _request;

    private IUnitBoard? _board;

    private SeatId? _seat;

    private HoverRoute _preview = HoverRoute.None;

    private ImmutableArray<BeatMove> _continuations = [];

    private int _beat;

    private bool _locked;

    private bool _hidden;

    /// <summary>The orders of the beat that are drafted.</summary>
    /// <remarks>
    /// <para>Purpose: Sent with Ready.</para>
    /// <para>When to use: Read when Ready is pressed and when the panels draw.</para>
    /// <para>Expected outcome: Empty after a beat, but for the marches that go on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleDrafts Drafts { get; private set; } = BattleDrafts.Empty;

    /// <summary>The battle as the rules see it, or null for a client that is not a party.</summary>
    /// <remarks>
    /// <para>Purpose: Sending Ready builds the beat's orders from it.</para>
    /// <para>When to use: Read when Ready is pressed.</para>
    /// <para>Expected outcome: The planning of the newest view shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattlePlanning? Planning => _planning;

    /// <summary>Raised when the drafts changed.</summary>
    /// <remarks>
    /// <para>Purpose: Redraws the Orders tab and the panel.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: One event for each change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? DraftsChanged;

    /// <summary>Whether the battle takes new orders now.</summary>
    /// <remarks>
    /// <para>Purpose: During a playback, a result or a sent Ready the battle takes no new order. Panning, zooming and hovering still work.</para>
    /// <para>When to use: Set when the stage changes.</para>
    /// <para>Expected outcome: A locked battle swallows a double click and gives no order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Locked
    {
        get => _locked;
        set
        {
            if (_locked != value)
            {
                _locked = value;
                theater.FaceChanged();
            }
        }
    }

    /// <summary>Whether the drafts' lines are hidden, while the replay of the beats shows a past beat.</summary>
    /// <remarks>
    /// <para>Purpose: The drafts belong to the beat on screen live, so they are not drawn over a past beat. They are kept, and drawn again when the replay is left.</para>
    /// <para>When to use: Set by the wiring when a past beat is drawn and when the live beat comes back.</para>
    /// <para>Expected outcome: No line, reach ring or hover route is drawn while true. The drafts do not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Hidden
    {
        get => _hidden;
        set
        {
            if (_hidden != value)
            {
                _hidden = value;
                Redraw();
            }
        }
    }

    /// <summary>Keeps marches that go on beyond the beat that is sent.</summary>
    /// <remarks>
    /// <para>Purpose: A march longer than one beat continues in the next beat's drafts.</para>
    /// <para>When to use: When Ready is sent.</para>
    /// <para>Expected outcome: The next beat's drafts start with them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="continuations">The continuing marches.</param>
    public void Carry(ImmutableArray<BeatMove> continuations) => _continuations = continuations;

    /// <summary>Clears the orders of the beat that was just resolved.</summary>
    /// <remarks>
    /// <para>Purpose: The reference clears them before the beat plays back, so the Orders tab and its count do not show orders that are done, on the last beat either.</para>
    /// <para>When to use: When the playback of a beat starts.</para>
    /// <para>Expected outcome: Only the marches that go on are left, drawn from where their units stop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="after">The battle after the beat.</param>
    public void Resolved(BattleView after)
    {
        if (_planning is null || _request is not { Viewer: { } seat } request)
        {
            return;
        }

        Drafts = HumanBattleSteps.AfterBeat(_continuations, after);
        _continuations = [];
        _beat = after.Beat;
        _after = BattlePlanning.From(request.Map, request.World, after, request.Births, seat);
        Changed();
    }

    /// <summary>Takes the view that is shown now.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the scene's input the first time the client is a party, and switches it off with its drafts, selection, lines and hover when a later view no longer makes the client a party.</para>
    /// <para>When to use: Each time a battle view is shown, also a repeat of the same beat.</para>
    /// <para>Expected outcome: A new beat starts from the carried marches. The same beat keeps the drafts of units that are still there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The map, world view and births of the match.</param>
    /// <param name="view">The battle view.</param>
    /// <param name="board">The board of the battle.</param>
    public void SetView(BattleViewContext request, BattleView view, BattleUnitBoard board)
    {
        _board = board;
        _seat = request.Viewer;
        _request = request;
        _after = null;
        if (!BattleParty.Of(view, request.Viewer, request.Observing) || request.Viewer is not { } seat)
        {
            Stop();
            return;
        }

        _planning = BattlePlanning.From(request.Map, request.World, view, request.Births, seat);
        if (_input is null)
        {
            _input = map.EnableInput();
            _input.DoubleClickHandler = OnDoubleClick;
            _input.HoverChanged += _ => Redraw();
            _input.Changed += Redraw;
            theater.EnterBattle(_input, Face, hooks.Tips);
        }
        else
        {
            _input.Enabled = true;
        }

        Drafts = HumanBattleSteps.NextDrafts(Drafts, _continuations, _beat, view);
        if (view.Beat != _beat)
        {
            // The same beat again, as after a cargo edit that crossed Ready, must not lose the marches that Ready kept.
            _continuations = [];
            _beat = view.Beat;
        }

        Changed();
    }

    /// <summary>Takes a drafted order away, or cancels a row of the Orders tab.</summary>
    /// <remarks>
    /// <para>Purpose: The row's cancel button, and the panel's order cancel.</para>
    /// <para>When to use: When the player cancels a unit's order.</para>
    /// <para>Expected outcome: The unit has no draft. A battle has no standing orders to cancel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit's stand-in ID.</param>
    public void Cancel(UnitId unit)
    {
        if (TacticalLossIds.Decode(unit) is not { } sub || _locked)
        {
            return;
        }

        Drafts = Drafts.Without(sub);
        Changed();
    }

    /// <summary>Puts a unit into a cargo slot or takes it out.</summary>
    /// <remarks>
    /// <para>Purpose: The callout's cargo tab. The core checks the edit, a refusal is a toast, and an accepted edit goes to the host, which sends the same beat again with no playback.</para>
    /// <para>When to use: When the player chooses a slot.</para>
    /// <para>Expected outcome: The drafts of the units that the edit moves are dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The transport row.</param>
    /// <param name="slot">The 1-based slot.</param>
    /// <param name="unit">The unit in the slot, or null to empty it.</param>
    public void ChooseSlot(TransportRow row, int slot, UnitId? unit)
    {
        if (_planning is not { } planning || _locked || TacticalLossIds.Decode(row.Carrier) is not { } carrier || planning.Find(carrier) is not { } ship)
        {
            return;
        }

        SubUnitId? cargo = unit is { } stand ? TacticalLossIds.Decode(stand) : null;
        BattleCargoPlan plan = BattleCargo.Check(planning, ship.Cell, carrier, slot, cargo);
        if (plan.Refusal is { } refusal)
        {
            hooks.Toast(refusal);
            return;
        }

        Drafts = Drafts.WithoutMarches(plan.Moved);
        editCargo(ship.Cell, carrier, slot, cargo);
        Changed();
    }

    /// <summary>Tells the panels and the map that the drafts changed.</summary>
    private void Changed()
    {
        DraftsChanged?.Invoke();
        theater.FaceChanged();
        Redraw();
    }

    private BattleFace? Face() => _planning is { } planning && _board is { } board ? new BattleFace(planning, Drafts, board, _locked) : null;

    private void Stop()
    {
        _planning = null;
        _after = null;
        _continuations = [];
        Drafts = BattleDrafts.Empty;
        _preview = HoverRoute.None;
        if (_input is not null)
        {
            theater.LeaveBattle();
            map.DisableInput();
            _input = null;
        }

        map.Orders.Show(_seat, [], [], null);
        DraftsChanged?.Invoke();
    }

    private bool OnDoubleClick(MapInput.DoubleClick click)
    {
        if (_planning is not { } planning || _input is null)
        {
            return false;
        }

        if (_locked)
        {
            return true;
        }

        BattlePlanResult plan = BattleOrderPlanner.Plan(planning, Drafts, new PlanRequest { Selection = click.Selection, Target = click.Cell, Mode = _input.Aim, StrikeTarget = hooks.StrikeTarget(), OnPiece = click.OnPiece });
        switch (plan.Kind)
        {
            case PlanKind.Refused:
                hooks.Toast(plan.Refusal ?? "The order was refused.");
                return true;
            case PlanKind.Deselect:
                _input.Select(UnitSelection.Empty);
                return true;
            case PlanKind.March or PlanKind.Drafts:
                Drafts = plan.Drafts ?? Drafts;
                _input.Select(UnitSelection.Empty);
                Changed();
                return true;
            default:
                return false;
        }
    }

    private void Redraw()
    {
        if (_planning is not { } planning || _input is null)
        {
            return;
        }

        if (_hidden)
        {
            _preview = HoverRoute.None;
            map.Orders.Show(_seat, [], [], null);
            return;
        }

        _preview = HoverPreview(planning);
        ImmutableArray<OrderLineSpec> lines = [.. BattleOrderLines.Of(_after ?? planning, Drafts), .. _preview.Lines];
        map.Orders.Show(_seat, lines, ReachLoops(planning), _preview.InvalidAt);
    }

    private HoverRoute HoverPreview(BattlePlanning planning)
    {
        if (_input is not { Hover: { } hex } input || input.Selection.IsEmpty || _locked)
        {
            return HoverRoute.None;
        }

        return input.Aim == AimMode.None
            ? BattleHoverRoutes.Of(planning, Drafts, input.Selection.Units, hex)
            : BattleAimRoutes.For(planning, new PlanRequest { Selection = input.Selection.Units, Target = hex, Mode = input.Aim, StrikeTarget = hooks.StrikeTarget() });
    }

    private ImmutableArray<ImmutableArray<LatLng>> ReachLoops(BattlePlanning planning)
    {
        if (_input is not { Aim: not (AimMode.None or AimMode.Launch) } input || input.Selection.IsEmpty)
        {
            return [];
        }

        SubUnit[] units = [.. input.Selection.Units.Select(planning.Find).OfType<SubUnit>()];
        return BattleReach.Perimeter(planning, units, input.Aim);
    }
}

/// <summary>What the battle's order input needs to know of the match around the battle.</summary>
/// <remarks>
/// <para>Purpose: Keeps <see cref="BattleOrderInput.SetView"/> within the argument limit.</para>
/// <para>When to use: Made by the wiring for each shown view.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The map of the match.</param>
/// <param name="World">The latest strategic view.</param>
/// <param name="Births">The births of the units, for their origin.</param>
/// <param name="Viewer">This client's seat, or null.</param>
/// <param name="Observing">Whether the client observes.</param>
internal sealed record BattleViewContext(GameMap Map, MatchView World, ImmutableArray<UnitBirth> Births, SeatId? Viewer, bool Observing);

/// <summary>What the battle's order input asks of the screen around it.</summary>
/// <remarks>
/// <para>Purpose: Keeps <see cref="BattleOrderInput"/> within the argument limit.</para>
/// <para>When to use: Made by the wiring once for a battle's scene.</para>
/// <para>Expected outcome: Plain delegates.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Toast">Shows a refusal.</param>
/// <param name="StrikeTarget">Reads what an air strike aims at.</param>
/// <param name="Tips">The battle's hex tips, or null.</param>
internal sealed record BattleOrderHooks(Action<string> Toast, Func<AgentWars.Core.Orders.StrikeTarget> StrikeTarget, AgentWars.Godot.Chrome.IHexTipSource? Tips);
