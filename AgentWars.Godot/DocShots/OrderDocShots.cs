using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Units;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of giving orders on the world map: the stack callout, a planned move, aiming a ranged attack, an air strike and the update that a sent turn brings.</summary>
/// <remarks>
/// <para>Purpose: Picks the units by type from the seat's own board, never by a fixed cell, aims the camera at them, and drives the selection, the pointer and the aim through the same calls that a player's click makes: a click on a coin, <see cref="MapInput.Select"/>, <see cref="MapInput.ToggleAim"/> and a hover over a hex.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, in a match that was just started.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the state stands. A shot whose units the seat does not own stays unstaged, and the director then names it, so no picture is drawn from nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class OrderDocShots : IDocShotScene
{
    private const int SettleFrames = 90;
    private const int CropMargin = 150;

    private readonly DocShot _shot;
    private int _step;
    private int _wait;
    private UnitPile? _pile;
    private HexCell? _target;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public OrderDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => 1800;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => MapOf(tree) is { Board: not null };

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        MatchMap map = MapOf(tree)!;
        MapBoard board = map.Board!;

        if (_pile is null)
        {
            _pile = Choose(board);
            if (_pile is null)
            {
                return false;
            }

            GameLog.Info("Doc shot: the pile of {0} units is on {1}", _pile.Units.Length, _pile.Cell);
            map.FocusOn(_pile.Cell);
            return false;
        }

        if (_wait++ < SettleFrames)
        {
            return false;
        }

        MapInput input = map.Input;
        return _shot switch
        {
            DocShot.StackSelectOne or DocShot.StackSelectSeveral => StageCallout(tree, map, input),
            DocShot.MovementPlanningRoute or DocShot.MovementPlanningOrdered or DocShot.StatusPopup => StageRoute(tree, map, input),
            DocShot.RangedAttackPanel or DocShot.AirStrike => StageAim(tree, input),
            _ => true,
        };
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot switch
    {
        DocShot.StackSelectOne or DocShot.StackSelectSeveral => DocShotParts.RectOf(Callout(tree)),
        DocShot.MovementPlanningRoute => RouteBox(tree),
        DocShot.StatusPopup => DocShotParts.RectOf(Toast(tree)),
        DocShot.MovementPlanningOrdered => DocShotParts.RectOf(DocShotParts.Shown<Control>(tree, "Console")),
        _ => DocShotParts.RectOf(DocShotParts.Shown<Control>(tree, "SelectionPanel")),
    };

    // A refreshed callout is named by the engine after the one that it replaces, so it is found by its type.
    private static AgentWars.Godot.Chrome.StackCallout? Callout(SceneTree tree) =>
        tree.Root.FindChildren("*", string.Empty, true, false).OfType<AgentWars.Godot.Chrome.StackCallout>().FirstOrDefault(callout => callout.IsVisibleInTree() && !callout.IsQueuedForDeletion());

    private static ReadyButton? TurnReady(SceneTree tree) =>
        tree.Root.FindChildren("Ready", string.Empty, true, false).OfType<ReadyButton>().Where(button => button.IsVisibleInTree() && !button.Disabled).OrderByDescending(button => button.Size.X).FirstOrDefault();

    private static MapToast? Toast(SceneTree tree) =>
        tree.Root.FindChildren("*", string.Empty, true, false).OfType<MapToast>().FirstOrDefault(toast => toast.IsVisibleInTree());

    private static MatchMap? MapOf(SceneTree tree) => tree.Root.FindChildren("Match", string.Empty, true, false).OfType<MatchMap>().FirstOrDefault();

    // Picks the seat's own pile for the shot, by what the shot needs.
    private UnitPile? Choose(MapBoard board)
    {
        IEnumerable<UnitPile> own = board.Piles.Where(pile => pile.Units.Any(unit => unit.Owner.Seat == board.Viewer && unit.Carrier is null));
        return _shot switch
        {
            DocShot.StackSelectOne or DocShot.StackSelectSeveral => own.OrderByDescending(pile => pile.Units.Length).FirstOrDefault(pile => pile.Units.Count(unit => unit.Carrier is null) >= 2),
            DocShot.AirStrike => own.FirstOrDefault(pile => pile.Units.Any(unit => unit.Type == UnitType.Air)),
            DocShot.RangedAttackPanel => own.FirstOrDefault(pile => pile.Units.Any(unit => unit.Type is UnitType.Armor or UnitType.Naval)),
            _ => own.OrderByDescending(pile => pile.Units.Length).FirstOrDefault(),
        };
    }

    private bool StageCallout(SceneTree tree, MatchMap map, MapInput input)
    {
        if (_step == 0)
        {
            _step = 1;
            Vector2? at = map.CoinBottomOf(_pile!.Cell);
            if (at is not { } point)
            {
                _step = 0;
                return false;
            }

            DocShotParts.Click(tree.Root, point - new Vector2(0f, 24f));
            return false;
        }

        if (_step == 1)
        {
            if (Callout(tree) is null)
            {
                return false;
            }

            _step = 2;
            BoardUnit[] units = [.. _pile!.Units.Where(unit => unit.Carrier is null)];
            input.Select(UnitSelection.Of(_shot == DocShot.StackSelectOne ? units.Take(1).Select(unit => unit.Id) : units.Select(unit => unit.Id)));
            return false;
        }

        return ++_wait > SettleFrames + 20;
    }

    private bool StageRoute(SceneTree tree, MatchMap map, MapInput input)
    {
        if (_step == 0)
        {
            _step = 1;
            input.Select(UnitSelection.Of(_pile!.Units.Where(unit => unit.Carrier is null && unit.Owner.Seat == map.Board!.Viewer).Select(unit => unit.Id)));
            _target = HexGrid.Disk(_pile.Cell, 2).Except(HexGrid.Disk(_pile.Cell, 1)).FirstOrDefault();
            return false;
        }

        if (_step == 1 && map.ScreenOf(_target!.Value) is { } at)
        {
            _step = 2;
            _wait = SettleFrames;
            DocShotParts.MoveMouse(tree.Root, at);
        }

        if (_step == 2 && ++_wait > SettleFrames + 20)
        {
            if (_shot == DocShot.MovementPlanningRoute)
            {
                return true;
            }

            // The move is ordered with a double-click on the hex, as a player does, and the Orders tab then lists it.
            _step = 3;
            DocShotParts.Click(tree.Root, map.ScreenOf(_target!.Value)!.Value);
            return false;
        }

        if (_step == 3)
        {
            _step = 4;
            DocShotParts.Click(tree.Root, map.ScreenOf(_target!.Value)!.Value, true);
            return false;
        }

        if (_step == 4 && _shot == DocShot.StatusPopup && TurnReady(tree) is { } ready)
        {
            // The turn is sent as a player sends it, with Ready, and its summary then shows as a toast.
            _step = 5;
            DocShotParts.Press(ready);
            return false;
        }

        if (_step == 5 && _shot == DocShot.StatusPopup)
        {
            return Toast(tree) is not null;
        }

        if (_step == 4 && _shot == DocShot.MovementPlanningOrdered && DocShotParts.Shown<Button>(tree, "Orders") is { } rail)
        {
            _step = 5;
            DocShotParts.Press(rail);
            return false;
        }

        return _step == 5 && DocShotParts.Shown<Control>(tree, "Console") is not null && ++_wait > SettleFrames + 80;
    }

    private bool StageAim(SceneTree tree, MapInput input)
    {
        if (_step == 0)
        {
            _step = 1;
            AimMode mode = _shot switch { DocShot.AirStrike => AimMode.Strike, _ => AimMode.Ranged };
            UnitType type = _shot switch { DocShot.AirStrike => UnitType.Air, _ => UnitType.Armor };
            BoardUnit chosen = _pile!.Units.First(unit => unit.Carrier is null && (unit.Type == type || (_shot == DocShot.RangedAttackPanel && unit.Type == UnitType.Naval)));
            input.Select(UnitSelection.Of([chosen.Id]));
            input.ToggleAim(mode);
            return false;
        }

        // The panel opens folded, and the pictures show it unfolded with its details.
        if (_step == 1 && DocShotParts.Shown<Control>(tree, "SelectionPanel")?.FindChild("Expand", true, false) is Button expand)
        {
            _step = 2;
            DocShotParts.Press(expand);
            return false;
        }

        return _step == 2 && ++_wait > SettleFrames + 40;
    }

    private Rect2I? RouteBox(SceneTree tree)
    {
        MatchMap? map = MapOf(tree);
        if (map is null || _pile is null || _target is null || map.ScreenOf(_pile.Cell) is not { } from || map.ScreenOf(_target.Value) is not { } to)
        {
            return null;
        }

        var box = new Rect2(from, Vector2.Zero).Expand(to).GrowIndividual(CropMargin, CropMargin, CropMargin, CropMargin);
        return new Rect2I((int)box.Position.X, (int)box.Position.Y, (int)box.Size.X, (int)box.Size.Y);
    }
}
