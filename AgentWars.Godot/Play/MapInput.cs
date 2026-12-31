using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>What a click on the map does to the selection, and the delays that it waits for.</summary>
/// <remarks>
/// <para>Purpose: Joins the camera rig's presses, the piece and ground picking, <see cref="MapGesture"/> and <see cref="UnitSelection"/>. It decides nothing itself: the rules are in the presentation project, and this class holds the selection, the picked hex, the gesture's snapshot and the 250 ms timer of a single click.</para>
/// <para>When to use: The match map adds one and gives it each board. The chrome listens to <see cref="Changed"/> and <see cref="CalloutRequested"/>.</para>
/// <para>Expected outcome: The selection holds only this seat's units, and changes only through clicks, the panels and new views.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MapInput : Node
{
    /// <summary>A click that waits for its delay.</summary>
    /// <remarks>
    /// <para>Purpose: A single click on a unit or a pile acts only after the double-click delay, so a double-click can still use the selection from its start.</para>
    /// <para>When to use: Held in <see cref="_pending"/>.</para>
    /// <para>Expected outcome: An immutable record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Action">What happens when the delay passes.</param>
    /// <param name="DueMs">The engine tick at which it happens.</param>
    /// <param name="Anchor">The window position of the click.</param>
    /// <param name="Pile">The pile that was clicked, or null for a hex without one.</param>
    /// <param name="Shift">Whether Shift was held.</param>
    private sealed record PendingClick(ClickAction Action, long DueMs, Vector2 Anchor, UnitPile Pile, bool Shift);

    /// <summary>A double-click, with what the order input needs to plan from it.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the hex that was double-clicked, whether a piece was hit, and the selection from the start of the gesture.</para>
    /// <para>When to use: Passed to <see cref="DoubleClickHandler"/>.</para>
    /// <para>Expected outcome: An immutable record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Cell">The hex of the double-click.</param>
    /// <param name="OnPiece">Whether the click hit a piece.</param>
    /// <param name="Selection">The units selected when the gesture began.</param>
    public sealed record DoubleClick(HexCell Cell, bool OnPiece, ImmutableArray<UnitId> Selection);

    /// <summary>The camera rig that reports the presses.</summary>
    private readonly CameraRig _rig;

    /// <summary>The terrain scene, for picking the ground.</summary>
    private readonly MapScene _scene;

    /// <summary>The unit layer, for picking pieces and drawing the rings.</summary>
    private readonly UnitLayer _units;

    /// <summary>The board on screen, or null before the first view.</summary>
    private IUnitBoard? _board;

    /// <summary>Follows the pointer over the ground.</summary>
    private readonly MapHover _hover;

    /// <summary>Follows the pointer over the ground for the hex tooltip, with or without a selection.</summary>
    private readonly MapHover _pointer;

    /// <summary>The piece that the unit layer outlines, or null.</summary>
    private HexCell? _outlinedPiece;

    /// <summary>The click that waits for its delay, or null.</summary>
    private PendingClick? _pending;

    /// <summary>When the gesture's selection snapshot was taken, or 0 when there is none.</summary>
    private long _snapshotAtMs;

    /// <summary>Where the snapshot's press was.</summary>
    private Vector2 _snapshotAt;

    /// <summary>The units selected when the gesture began.</summary>
    private ImmutableArray<UnitId> _snapshotUnits = [];

    /// <summary>Builds the input for one match map.</summary>
    /// <remarks>
    /// <para>Purpose: Listens to the rig's presses, clicks and right-clicks.</para>
    /// <para>When to use: Once, when the map is built.</para>
    /// <para>Expected outcome: Clicks on the map change the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The camera rig.</param>
    /// <param name="scene">The terrain scene.</param>
    /// <param name="units">The unit layer.</param>
    public MapInput(CameraRig rig, MapScene scene, UnitLayer units)
    {
        _rig = rig;
        _scene = scene;
        _units = units;
        _hover = new MapHover(rig, scene);
        _pointer = new MapHover(rig, scene, ray => units.PickPiece(ray)?.Cell);
        _hover.Changed += (hex, _) => HoverChanged?.Invoke(hex);
        _rig.Pressed += OnPressed;
        _rig.ClickedWith += OnClicked;
        _rig.RightClicked += OnRightClicked;
    }

    /// <summary>Raised when the selection, the picked hex or the aim changed.</summary>
    /// <remarks>
    /// <para>Purpose: The map redraws its rings and the chrome rebuilds the panel.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised after the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Changed;

    /// <summary>Raised when a single click on a pile asks for the stack callout.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome opens the callout once the delay has passed.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the pile, the click's window position and whether Shift was held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitPile, Vector2, bool>? CalloutRequested;

    /// <summary>Raised when a scheduled callout must not open, or an open one must close.</summary>
    /// <remarks>
    /// <para>Purpose: A double-click that plans an order, a right-click and a press away close the callout.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised after the pending click is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CalloutCancelled;

    /// <summary>Decides what a double-click does.</summary>
    /// <remarks>
    /// <para>Purpose: Planning an order is not this class's job. The handler returns true when it used the double-click, so no lone unit is selected by it.</para>
    /// <para>When to use: Set once by the order input.</para>
    /// <para>Expected outcome: Null means no double-click plans anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<DoubleClick, bool>? DoubleClickHandler { get; set; }

    /// <summary>Raised when the hex under the pointer changes while units are selected.</summary>
    /// <remarks>
    /// <para>Purpose: The order input shows the route or, with an aim on, the line that a double-click would order. It works it out only when the pointer enters another hex.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the new hex, or null when the preview should stop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<HexCell?>? HoverChanged;

    /// <summary>The hex under the pointer for the hover preview, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The order input rebuilds the preview from it after the selection changes.</para>
    /// <para>When to use: Read at any time.</para>
    /// <para>Expected outcome: Null while nothing is selected. With an aim on it follows the pointer too, for the aim line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? Hover => _hover.Hex;

    /// <summary>The hex under the pointer, whatever is selected.</summary>
    /// <remarks>
    /// <para>Purpose: The hex tooltip follows the pointer even when no unit is selected and no preview applies.</para>
    /// <para>When to use: Read each frame by the hex tips.</para>
    /// <para>Expected outcome: Null over a panel or off the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? PointerHex => _pointer.Hex;

    /// <summary>The hex and the unit of the piece under the pointer, when that hex holds only that unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows a unit's Bonuses tip instead of the hex tip on the token of a lone unit.</para>
    /// <para>When to use: Read by the hex tips.</para>
    /// <para>Expected outcome: Null when the pointer is off pieces or the hex holds more than one unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (HexCell Cell, UnitId Unit)? LonePiece =>
        _pointer.Piece is { } cell && _board?.PileAt(cell) is { Units.Length: 1 } pile ? (cell, pile.Units[0].Id) : null;

    /// <summary>This seat's selected units.</summary>
    /// <remarks>
    /// <para>Purpose: Drives the rings, the selection panel and later the orders.</para>
    /// <para>When to use: Read after <see cref="Changed"/>.</para>
    /// <para>Expected outcome: Only units of the viewer, none aboard a carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitSelection Selection { get; private set; } = UnitSelection.Empty;

    /// <summary>The hex that was picked last.</summary>
    /// <remarks>
    /// <para>Purpose: The map shows it with the selected look. It is separate from the unit selection.</para>
    /// <para>When to use: Read after <see cref="Changed"/>.</para>
    /// <para>Expected outcome: Null after a right-click.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? SelectedHex { get; private set; }

    /// <summary>The aim that is on.</summary>
    /// <remarks>
    /// <para>Purpose: While an aim is on, a click changes nothing.</para>
    /// <para>When to use: Set through <see cref="ToggleAim"/>, read after <see cref="Changed"/>.</para>
    /// <para>Expected outcome: <see cref="AimMode.None"/> when no aim button is pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AimMode Aim { get; private set; } = AimMode.None;

    /// <summary>Whether selection works now.</summary>
    /// <remarks>
    /// <para>Purpose: Selection is off while this seat is Ready, during resolving and playback, and when no seat is watched.</para>
    /// <para>When to use: Set by the chrome with each view and each second.</para>
    /// <para>Expected outcome: False until the chrome says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Enabled { get; set; }

    /// <summary>Runs the delay of a single click.</summary>
    /// <remarks>
    /// <para>Purpose: A scheduled select or callout happens when its 250 ms have passed.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The pending click acts at most once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_pending is { } pending && (long)Time.GetTicksMsec() >= pending.DueMs)
        {
            _pending = null;
            Act(pending);
        }

        _hover.Update(GetViewport(), Enabled && !Selection.IsEmpty);
        _pointer.Update(GetViewport(), true);
        HexCell? piece = Enabled ? _pointer.Piece : null;
        if (piece != _outlinedPiece)
        {
            _outlinedPiece = piece;
            _units.ShowHover(piece);
        }
    }

    /// <summary>Stops listening to the camera rig.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing may call into an input that has left the tree.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: No press reaches this input afterward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _rig.Pressed -= OnPressed;
        _rig.ClickedWith -= OnClicked;
        _rig.RightClicked -= OnRightClicked;
    }

    /// <summary>Takes a new board.</summary>
    /// <remarks>
    /// <para>Purpose: Units that the new view no longer lists leave the selection, and another viewer starts clean.</para>
    /// <para>When to use: With every view.</para>
    /// <para>Expected outcome: The selection holds only units that exist and are selectable in the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board of the new view.</param>
    public void SetBoard(IUnitBoard board)
    {
        bool sameViewer = _board is not null && _board.Viewer == board.Viewer;
        _board = board;
        HashSet<UnitId> present = [.. board.Piles.SelectMany(pile => pile.Units).Where(unit => IsSelectable(unit)).Select(unit => unit.Id)];
        Selection = sameViewer ? Selection.Keeping(present) : UnitSelection.Empty;
        if (!sameViewer)
        {
            SelectedHex = null;
            Aim = AimMode.None;
        }

        if (Selection.IsEmpty)
        {
            Aim = AimMode.None;
        }

        Changed?.Invoke();
    }

    /// <summary>Puts back a selection from before a replay.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving a replay of the running match brings back the ids that still name a selectable unit, as the reference does.</para>
    /// <para>When to use: After the live view is drawn again.</para>
    /// <para>Expected outcome: The selection holds the saved units that the board still lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="saved">The selection saved when the replay began.</param>
    public void Restore(UnitSelection saved)
    {
        HashSet<UnitId> present = _board is null ? [] : [.. _board.Piles.SelectMany(pile => pile.Units).Where(unit => IsSelectable(unit)).Select(unit => unit.Id)];
        Select(saved.Keeping(present));
    }

    /// <summary>Replaces the selection.</summary>
    /// <remarks>
    /// <para>Purpose: The callout and the selection panel change the selection through here.</para>
    /// <para>When to use: After a press in a panel.</para>
    /// <para>Expected outcome: The selection is the given one, and an empty one turns the aim off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="selection">The new selection.</param>
    public void Select(UnitSelection selection)
    {
        Selection = selection;
        if (selection.IsEmpty)
        {
            Aim = AimMode.None;
        }

        Changed?.Invoke();
    }

    /// <summary>Turns an aim on, or off when it is already on.</summary>
    /// <remarks>
    /// <para>Purpose: The aim buttons of the selection panel work as toggles. Turning an aim on never changes the selection.</para>
    /// <para>When to use: When an aim button is pressed.</para>
    /// <para>Expected outcome: The aim is the given one, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The aim of the pressed button.</param>
    public void ToggleAim(AimMode mode)
    {
        Aim = Aim == mode ? AimMode.None : mode;
        Changed?.Invoke();
    }

    /// <summary>Takes a mercenary out of the selection after its dismissal was confirmed.</summary>
    /// <remarks>
    /// <para>Purpose: Confirming Dismiss turns every aim off, and when other units stay selected, the picked hex becomes the first remaining unit's hex.</para>
    /// <para>When to use: When Confirm is pressed on a Dismiss row.</para>
    /// <para>Expected outcome: The selection without the unit, and no aim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The mercenary.</param>
    public void Dismissed(UnitId unit)
    {
        Selection = Selection.Without([unit]);
        Aim = AimMode.None;
        BoardUnit? first = _board?.Piles.SelectMany(pile => pile.Units).FirstOrDefault(other => Selection.Units.Length > 0 && other.Id == Selection.Units[0]);
        if (first is not null)
        {
            SelectedHex = first.Cell;
        }

        Changed?.Invoke();
    }

    /// <summary>Clears the selection, the picked hex, the aim and the pending click.</summary>
    /// <remarks>
    /// <para>Purpose: A right-click on the map and the panel's close control clear all of it. Queued orders stay.</para>
    /// <para>When to use: On a right-click, and from the panel's close control.</para>
    /// <para>Expected outcome: Everything is empty, and the callout is told to close.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        Selection = UnitSelection.Empty;
        SelectedHex = null;
        Aim = AimMode.None;
        _pending = null;
        _snapshotAtMs = 0;
        _snapshotUnits = [];
        CalloutCancelled?.Invoke();
        Changed?.Invoke();
    }

    /// <summary>Drops a scheduled callout, for Escape.</summary>
    /// <remarks>
    /// <para>Purpose: Escape closes a callout that is scheduled but not open yet.</para>
    /// <para>When to use: When Escape is pressed.</para>
    /// <para>Expected outcome: A pending callout is dropped. A pending select stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>True when a scheduled callout was dropped.</returns>
    public bool CancelScheduledCallout()
    {
        if (_pending is not { Action: ClickAction.OpenCallout })
        {
            return false;
        }

        _pending = null;
        return true;
    }

    /// <summary>The cells of the stacks that hold a selected unit.</summary>
    /// <remarks>
    /// <para>Purpose: The unit layer draws a ring under each of them.</para>
    /// <para>When to use: After <see cref="Changed"/>.</para>
    /// <para>Expected outcome: The hexes of the selected units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HashSet<HexCell> SelectedCells() =>
        _board is null ? [] : [.. _board.Piles.SelectMany(pile => pile.Units).Where(unit => Selection.Contains(unit.Id)).Select(unit => unit.Cell)];

    /// <summary>Tells whether this seat can select a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Only the viewer's own units that are not aboard a carrier can be selected.</para>
    /// <para>When to use: When counting a hex's selectable units and when keeping the selection.</para>
    /// <para>Expected outcome: True for such a unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    private bool IsSelectable(BoardUnit unit) => _board is { IsObserving: false, Viewer: { } viewer } && unit.Owner.Seat == viewer && unit.Carrier is null;

    /// <summary>Keeps the gesture's snapshot, as the rules of a press say.</summary>
    /// <remarks>
    /// <para>Purpose: A double-click uses the selection from the start of its gesture. A press away from a scheduled callout drops it.</para>
    /// <para>When to use: On each left press.</para>
    /// <para>Expected outcome: The snapshot is refreshed or kept, and the selection restored when the second press changed it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="press">The press.</param>
    private void OnPressed(MapPress press)
    {
        if (_pending is { Action: ClickAction.OpenCallout } pending && MapGesture.PressCancelsScheduledCallout(pending.Anchor.X, pending.Anchor.Y, press.Position.X, press.Position.Y))
        {
            _pending = null;
        }

        bool differs = UnitSelection.Differ(_snapshotUnits, Selection.Units.IsDefault ? [] : Selection.Units);
        GestureDecision decision = MapGesture.Press(new GesturePress { SnapshotAtMs = _snapshotAtMs, SnapshotX = _snapshotAt.X, SnapshotY = _snapshotAt.Y, SnapshotUnitCount = _snapshotUnits.Length, LiveSelectionDiffers = differs, Shift = press.Shift, X = press.Position.X, Y = press.Position.Y, NowMs = press.TimeMs });
        if (decision.RefreshSnapshot)
        {
            _snapshotAtMs = press.TimeMs;
            _snapshotAt = press.Position;
            _snapshotUnits = Selection.Units.IsDefault ? [] : Selection.Units;
        }
        else if (decision.RestoreSnapshotSelection)
        {
            Selection = UnitSelection.Of(_snapshotUnits);
            Changed?.Invoke();
        }
    }

    /// <summary>Applies a click that was not a drag.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the piece under the pointer before the ground, asks <see cref="MapGesture.Click"/> what the click means, and acts at once or after the delay.</para>
    /// <para>When to use: When the camera rig reports a click.</para>
    /// <para>Expected outcome: A hex is picked, a unit is selected or toggled, or a callout is scheduled. A second click of a double-click acts on a pending single select at once and drops a scheduled callout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="press">The click.</param>
    private void OnClicked(MapPress press)
    {
        GroundRayStart ray = _rig.RayAt(press.Position);
        HexCell? piece = _units.PickPiece(ray)?.Cell;
        if ((piece ?? _scene.PickAt(ray)) is not HexCell cell || _board is null)
        {
            return;
        }

        if (_board.IsObserving)
        {
            // A watcher picks a hex to look at and selects no unit, as the reference's observed hex panel does.
            if (Enabled)
            {
                SelectedHex = cell;
                Changed?.Invoke();
            }

            return;
        }

        UnitPile? pile = piece is null ? null : _board.PileAt(cell);
        if (press.DoubleClick && Enabled)
        {
            FinishDoubleClick(cell, pile is not null);
            return;
        }

        int selectable = pile?.Units.Count(IsSelectable) ?? 0;
        ClickAction action = MapGesture.Click(new ClickInput(Enabled, Aim != AimMode.None, pile is not null, press.Shift, selectable, pile?.Units.Length ?? 0));
        if (action == ClickAction.Nothing)
        {
            return;
        }

        SelectedHex = cell;
        if (pile is null)
        {
            Changed?.Invoke();
            return;
        }

        var click = new PendingClick(action, press.TimeMs + MapGesture.SingleSelectDelayMs, press.Position, pile, press.Shift);
        if (action == ClickAction.ToggleSoleUnit)
        {
            Act(click);
            return;
        }

        _pending = click;
        Changed?.Invoke();
    }

    /// <summary>Handles the second click of a double-click.</summary>
    /// <remarks>
    /// <para>Purpose: A second click before the delay ends selects a lone unit at once and never opens the callout.</para>
    /// <para>When to use: From <see cref="OnClicked"/> for a double-click that is not refused.</para>
    /// <para>Expected outcome: The pending single select acts, and a pending callout is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex of the second click.</param>
    /// <param name="onPiece">Whether the click hit a piece.</param>
    private void FinishDoubleClick(HexCell cell, bool onPiece)
    {
        PendingClick? pending = _pending;
        _pending = null;
        if (DoubleClickHandler?.Invoke(new DoubleClick(cell, onPiece, Selection.Units.IsDefault ? [] : Selection.Units)) == true)
        {
            if (pending is { Action: ClickAction.OpenCallout })
            {
                CalloutCancelled?.Invoke();
            }

            return;
        }

        SelectedHex = cell;
        if (pending is { Action: ClickAction.SelectSoleUnit })
        {
            Act(pending);
            return;
        }

        if (pending is { Action: ClickAction.OpenCallout })
        {
            CalloutCancelled?.Invoke();
        }

        Changed?.Invoke();
    }

    /// <summary>Carries out a click's action.</summary>
    /// <remarks>
    /// <para>Purpose: Selects or toggles the hex's lone unit, or raises the callout request.</para>
    /// <para>When to use: At once for a toggle, and when the delay has passed for the others.</para>
    /// <para>Expected outcome: The selection changes, or <see cref="CalloutRequested"/> is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="click">The click.</param>
    private void Act(PendingClick click)
    {
        // A new view may have arrived since the click, so the pile is read again from the board on screen.
        if (_board?.PileAt(click.Pile.Cell) is not { } pile)
        {
            return;
        }

        BoardUnit? sole = pile.Units.FirstOrDefault(IsSelectable);
        switch (click.Action)
        {
            case ClickAction.SelectSoleUnit when sole is not null:
                Selection = UnitSelection.Of([sole.Id]);
                Changed?.Invoke();
                break;
            case ClickAction.ToggleSoleUnit when sole is not null:
                Selection = Selection.Toggle(sole.Id);
                if (Selection.IsEmpty)
                {
                    Aim = AimMode.None;
                }

                Changed?.Invoke();
                break;
            case ClickAction.OpenCallout:
                CalloutRequested?.Invoke(pile, click.Anchor, click.Shift);
                break;
            default:
                break;
        }
    }

    /// <summary>Clears everything on a right-click.</summary>
    /// <remarks>
    /// <para>Purpose: Right-click on the map clears the selection, the hex and the aim, while queued orders stay.</para>
    /// <para>When to use: When the camera rig reports a right press.</para>
    /// <para>Expected outcome: As <see cref="Clear"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="position">The window position, unused.</param>
    private void OnRightClicked(Vector2 position) => Clear();
}
