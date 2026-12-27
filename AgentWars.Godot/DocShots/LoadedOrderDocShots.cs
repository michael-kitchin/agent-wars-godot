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

/// <summary>The documentation shots of orders that need units which a fresh match does not hold in reach: a sealift stack, a ranged attack on a visible enemy and a missile launch.</summary>
/// <remarks>
/// <para>Purpose: Opens a saved match that a test wrote with those units in it, picks them from the seat's own board by type, never by a fixed cell, and drives the click, the selection, the aim and the hover through the calls that a player's input makes.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, in a match that was loaded from a file.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the state stands. A file without the units leaves the shot unstaged, and the director then names it, so no picture is drawn from nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LoadedOrderDocShots : IDocShotScene
{
    private const int SettleFrames = 90;
    private const int CropMargin = 70;
    private const float CoinHeight = 110f;
    private const int MarginHexes = 3;
    private const float LowInHex = 0.35f;
    private const int HoverFrames = 40;
    private const float MinCropWidth = 480f;
    private const float MinCropHeight = 320f;
    private static readonly Vector2 TipCorner = new(230f, 190f);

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
    public LoadedOrderDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => 1800;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => MapOf(tree) is { Board: not null } && DocShotParts.Shown<Control>(tree, "Console") is not null;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        DocShotParts.FoldConsole(tree);
        // The toast that names the loaded file is no part of any picture.
        foreach (MapToast toast in tree.Root.FindChildren("*", string.Empty, true, false).OfType<MapToast>())
        {
            toast.Visible = false;
        }

        if (_wait > 0)
        {
            _wait--;
            return false;
        }

        MatchMap map = MapOf(tree)!;
        if (_pile is null)
        {
            return Choose(map);
        }

        return _shot == DocShot.Sealift ? StageTransport(tree, map) : StageAim(tree, map);
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot == DocShot.Sealift ? TransportBox(tree) : AimBox(tree);

    private static MatchMap? MapOf(SceneTree tree) => tree.Root.FindChildren("Match", string.Empty, true, false).OfType<MatchMap>().FirstOrDefault();

    // A refreshed callout is named by the engine after the one that it replaces, so it is found by its type.
    private static StackCallout? Callout(SceneTree tree) =>
        tree.Root.FindChildren("*", string.Empty, true, false).OfType<StackCallout>().FirstOrDefault(callout => callout.IsVisibleInTree() && !callout.IsQueuedForDeletion());

    private bool Next(int wait)
    {
        _step++;
        _wait = wait;
        return false;
    }

    // Picks the seat's own pile for the shot, and the hex that the aim will rest on.
    private bool Choose(MatchMap map)
    {
        MapBoard board = map.Board!;
        IEnumerable<UnitPile> own = board.Piles.Where(pile => pile.Units.Any(unit => unit.Owner.Seat == board.Viewer && unit.Carrier is null));
        UnitPile[] enemy = [.. board.Piles.Where(pile => pile.Units.All(unit => unit.Owner.Seat != board.Viewer))];
        (_pile, _target) = _shot switch
        {
            DocShot.Sealift => (own.FirstOrDefault(pile => pile.Units.Any(unit => unit.Type == UnitType.Naval) && pile.Units.Any(unit => unit.Type is UnitType.Infantry or UnitType.Armor)), null),
            DocShot.RangedAttackTarget => Facing(own.Where(pile => pile.Units.Any(unit => unit.Type == UnitType.Armor)), enemy, 1, 1),
            _ => Facing(own.Where(pile => pile.Units.All(unit => unit.Type == UnitType.Missile)), enemy, 3, 6),
        };
        if (_pile is null)
        {
            return false;
        }

        GameLog.Info("Doc shot: the pile of {0} units is on {1}, the target is {2}", _pile.Units.Length, _pile.Cell, _target);
        if (_target is { } target)
        {
            // A margin of hexes around both ends keeps them clear of the console and the minimap, and the hexes near enough to read.
            map.FrameCells([.. HexGrid.Disk(_pile.Cell, MarginHexes), .. HexGrid.Disk(target, MarginHexes)]);
        }
        else
        {
            map.FocusOn(_pile.Cell);
        }

        return Next(SettleFrames);
    }

    // The first of the piles that has an enemy pile between the two distances, and the nearest such enemy hex.
    private static (UnitPile?, HexCell?) Facing(IEnumerable<UnitPile> piles, UnitPile[] enemy, int least, int most)
    {
        foreach (UnitPile pile in piles)
        {
            UnitPile? hit = enemy.Where(other => HexGrid.Disk(pile.Cell, most).Except(HexGrid.Disk(pile.Cell, least - 1)).Contains(other.Cell)).OrderBy(other => other.Cell).FirstOrDefault();
            if (hit is not null)
            {
                return (pile, hit.Cell);
            }
        }

        return (null, null);
    }

    // Clicks the pile's coin, which opens its callout, then its Transport tab.
    private bool StageTransport(SceneTree tree, MatchMap map)
    {
        if (_step == 1)
        {
            if (map.CoinBottomOf(_pile!.Cell) is not { } point)
            {
                return false;
            }

            DocShotParts.Click(tree.Root, point - new Vector2(0f, 24f));
            return Next(SettleFrames / 3);
        }

        if (_step == 2)
        {
            if (Callout(tree)?.FindChild("Transport", true, false) is not Button tab)
            {
                return false;
            }

            DocShotParts.Press(tab);
            return Next(SettleFrames / 3);
        }

        // The first slot loads a unit, as a pick in its list does, and the callout is drawn again with the cargo in it.
        if (_step == 3)
        {
            if (Slot(tree, 1) is not { } first)
            {
                return false;
            }

            first.Select(2);
            first.EmitSignal(OptionButton.SignalName.ItemSelected, 2);
            return Next(SettleFrames / 3);
        }

        if (_step == 4)
        {
            if (Slot(tree, 1) is not { } loaded || loaded.GetItemText(loaded.Selected) == "(none)" || Slot(tree, 2) is not { } second)
            {
                return false;
            }

            // The next slot's list is opened, as the reference's picture shows it.
            second.ShowPopup();
            return Next(SettleFrames / 3);
        }

        return _step == 5 && Callout(tree) is not null;
    }

    // The choice list of a cargo slot of the open callout.
    private static OptionButton? Slot(SceneTree tree, int slot) =>
        Callout(tree)?.FindChild($"Slot{slot}", true, false)?.FindChild("Choice", true, false) as OptionButton;

    // The callout with the coin above it, and the open list below it.
    private Rect2I? TransportBox(SceneTree tree)
    {
        StackCallout? callout = Callout(tree);
        MatchMap? map = MapOf(tree);
        if (callout is null || map is null || _pile is null || map.CoinBottomOf(_pile.Cell) is not { } coin)
        {
            return null;
        }

        Rect2 box = callout.GetGlobalRect().Merge(new Rect2(coin - new Vector2(CropMargin, CoinHeight), new Vector2(CropMargin * 2, CoinHeight)));
        if (Slot(tree, 2)?.GetPopup() is { Visible: true } list)
        {
            box = box.Merge(new Rect2(list.Position, list.Size));
        }

        Rect2 inside = box.GrowIndividual(10f, 10f, 10f, 10f).Intersection(new Rect2(Vector2.Zero, tree.Root.GetVisibleRect().Size));
        return new Rect2I((int)inside.Position.X, (int)inside.Position.Y, (int)inside.Size.X, (int)inside.Size.Y);
    }

    private bool StageAim(SceneTree tree, MatchMap map)
    {
        if (_step == 1)
        {
            Aim(map);
            return Next(20);
        }

        // The panel opens folded, and the pictures show it unfolded with its details.
        if (_step == 2)
        {
            if (DocShotParts.Shown<Control>(tree, "SelectionPanel")?.FindChild("Expand", true, false) is not Button expand)
            {
                return false;
            }

            DocShotParts.Press(expand);
            return Next(20);
        }

        if (_step == 3 && HoverPoint(map) is { } at)
        {
            DocShotParts.MoveMouse(tree.Root, at);
            return _shot == DocShot.MissileLaunch ? Next(HoverFrames) : Next(SettleFrames + 60);
        }

        // A launch is ordered with a double-click, as a player does, and its dotted line then shows.
        if (_step == 4 && _shot == DocShot.MissileLaunch)
        {
            DocShotParts.Click(tree.Root, HoverPoint(map)!.Value);
            return Next(5);
        }

        if (_step == 5 && _shot == DocShot.MissileLaunch)
        {
            DocShotParts.Click(tree.Root, HoverPoint(map)!.Value, true);
            return Next(HoverFrames);
        }

        // The order clears the selection, so the missile is picked and aimed again for the picture.
        if (_step == 6 && _shot == DocShot.MissileLaunch)
        {
            Aim(map);
            DocShotParts.MoveMouse(tree.Root, new Vector2(tree.Root.GetVisibleRect().Size.X - 30f, tree.Root.GetVisibleRect().Size.Y - 200f));
            return Next(SettleFrames);
        }

        return _step >= (_shot == DocShot.MissileLaunch ? 7 : 4);
    }

    // Picks the unit and turns its aim on, unless the order left the aim on.
    private void Aim(MatchMap map)
    {
        UnitType type = _shot == DocShot.MissileLaunch ? UnitType.Missile : UnitType.Armor;
        BoardUnit chosen = _pile!.Units.First(unit => unit.Type == type && unit.Carrier is null && unit.Owner.Seat == map.Board!.Viewer);
        AimMode mode = _shot == DocShot.MissileLaunch ? AimMode.Launch : AimMode.Ranged;
        map.Input.Select(UnitSelection.Of([chosen.Id]));
        if (map.Input.Aim != mode)
        {
            map.Input.ToggleAim(mode);
        }
    }

    // A point low in the hex, clear of its coin, because a coin under the pointer shows the unit's own tip and not the order's.
    private Vector2? HoverPoint(MatchMap map)
    {
        HexCell neighbor = HexGrid.Disk(_target!.Value, 1).First(cell => cell != _target.Value);
        if (map.ScreenOf(_target.Value) is not { } center || map.ScreenOf(neighbor) is not { } next)
        {
            return null;
        }

        return center + new Vector2(0f, center.DistanceTo(next) * LowInHex);
    }

    // The two hexes with their coins, and the odds tip to the right of the target, kept inside the window.
    private Rect2I? AimBox(SceneTree tree)
    {
        MatchMap? map = MapOf(tree);
        if (map is null || _pile is null || _target is null || map.ScreenOf(_pile.Cell) is not { } from || map.ScreenOf(_target.Value) is not { } to)
        {
            return null;
        }

        Rect2 box = new Rect2(from, Vector2.Zero).Expand(to).GrowIndividual(CropMargin, CoinHeight, CropMargin, CropMargin);
        if (_shot == DocShot.RangedAttackTarget)
        {
            box = box.Expand(to + TipCorner);
        }

        return Inside(box, tree.Root.GetVisibleRect().Size);
    }

    // Grows a box to a readable size, then slides it into the window.
    private static Rect2I Inside(Rect2 box, Vector2 window)
    {
        var grow = new Vector2(MathF.Max(0f, MinCropWidth - box.Size.X), MathF.Max(0f, MinCropHeight - box.Size.Y));
        box = box.GrowIndividual(grow.X / 2f, grow.Y / 2f, grow.X / 2f, grow.Y / 2f);
        var size = new Vector2(MathF.Min(box.Size.X, window.X), MathF.Min(box.Size.Y, window.Y));
        var at = new Vector2(Math.Clamp(box.Position.X, 0f, window.X - size.X), Math.Clamp(box.Position.Y, 0f, window.Y - size.Y));
        return new Rect2I((int)at.X, (int)at.Y, (int)size.X, (int)size.Y);
    }
}