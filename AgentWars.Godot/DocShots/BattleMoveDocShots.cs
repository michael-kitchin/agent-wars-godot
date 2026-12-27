using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Selection;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Battles;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of a unit's move preview inside a tactical battle.</summary>
/// <remarks>
/// <para>Purpose: Presses Ready in a saved match whose seat has a contested hex, picks that battle in the Tactical Battles list and fights it, as a player does, then picks a unit and a cell of the battle and rests the pointer on the cell so the route preview shows.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, with the sample battle file.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the preview shows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleMoveDocShots : IDocShotScene
{
    private readonly DocShot _shot;
    private int _step;
    private int _wait;
    private HexCell? _cell;
    private HexCell? _from;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public BattleMoveDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => 7200;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => DocShotParts.Shown<Control>(tree, "Console") is not null;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        DocShotParts.FoldConsole(tree);
        foreach (MapToast toast in tree.Root.FindChildren("*", string.Empty, true, false).OfType<MapToast>())
        {
            toast.Visible = false;
        }

        if (_wait > 0)
        {
            _wait--;
            return false;
        }

        switch (_step)
        {
            case 0:
                if (WideReady(tree) is { } ready)
                {
                    DocShotParts.Press(ready);
                    _step = 1;
                }

                return false;
            case 1:
                if (DocShotParts.Shown<Control>(tree, "BattleList") is { } list && list.FindChildren("*", "CheckBox", true, false).OfType<CheckBox>().FirstOrDefault() is { } radio)
                {
                    radio.ButtonPressed = true;
                    _step = 2;
                    _wait = 10;
                }

                return false;
            case 2:
                if (DocShotParts.ButtonWithText(tree, "BattleList", "Fight") is { Disabled: false } fight)
                {
                    DocShotParts.Press(fight);
                    _step = 3;
                    _wait = 120;
                }

                return false;
            case 3:
                if (BattleMapOf(tree) is { Board: not null, Input: not null })
                {
                    GameLog.Info("Doc shot: the battle is open");
                    _step = 4;
                    _wait = 120;
                }

                return false;
            case 4:
                return Pick(tree);
            case 5:
                if (_cell is { } cell && BattleMapOf(tree) is { } battle && battle.ScreenOf(cell) is { } at)
                {
                    DocShotParts.MoveMouse(tree.Root, at);
                    _step = 6;
                    _wait = 90;
                }

                return false;
            default:
                return true;
        }
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree)
    {
        if (BattleMapOf(tree) is not { } battle || _cell is not { } cell || _from is not { } from || battle.ScreenOf(cell) is not { } to || battle.ScreenOf(from) is not { } start)
        {
            return null;
        }

        Vector2 low = new(Math.Min(to.X, start.X) - 110f, Math.Min(to.Y, start.Y) - 110f);
        Vector2 high = new(Math.Max(to.X, start.X) + 110f, Math.Max(to.Y, start.Y) + 110f);
        return new Rect2I((int)low.X, (int)low.Y, (int)(high.X - low.X), (int)(high.Y - low.Y));
    }

    private bool Pick(SceneTree tree)
    {
        if (BattleMapOf(tree) is not { Board: { } board, View: { } view, Input: { } input } battle)
        {
            return false;
        }

        Func<BattleCellView, bool> wanted = _shot switch
        {
            DocShot.TacticalRoadMovement => cell => cell.Road.Any(side => side),
            DocShot.TacticalRailMovement => cell => cell.Rail.Any(side => side),
            _ => cell => cell.Terrain is TerrainKind.Forest or TerrainKind.Mountain or TerrainKind.Wetlands,
        };
        foreach (UnitPile pile in board.Piles)
        {
            BoardUnit? unit = pile.Units.FirstOrDefault(candidate => candidate.Owner.Seat == board.Viewer);
            if (unit is null || battle.ScreenOf(pile.Cell) is not { } here)
            {
                continue;
            }

            BattleCellView? target = view.Cells
                .Where(wanted)
                .Select(cell => (Cell: cell, At: battle.ScreenOf(cell.Cell)))
                .Where(pair => pair.At is { } at && at.DistanceTo(here) is > 70f and < 260f)
                .OrderBy(pair => Math.Abs(pair.At!.Value.DistanceTo(here) - 150f))
                .Select(pair => pair.Cell)
                .FirstOrDefault();
            if (target is null)
            {
                continue;
            }

            _from = pile.Cell;
            _cell = target.Cell;
            input.Select(UnitSelection.Of([unit.Id]));
            GameLog.Info("Doc shot: picked a unit and a cell {0}", target.Code);
            _step = 5;
            _wait = 120;
            return false;
        }

        return false;
    }

    private static BattleMap? BattleMapOf(SceneTree tree) => tree.Root.FindChildren("*", string.Empty, true, false).OfType<BattleMap>().FirstOrDefault(map => map.IsVisibleInTree());

    private static ReadyButton? WideReady(SceneTree tree) =>
        tree.Root.FindChildren("Ready", string.Empty, true, false).OfType<ReadyButton>().Where(button => button.IsVisibleInTree() && !button.Disabled).OrderByDescending(button => button.Size.X).FirstOrDefault();
}
