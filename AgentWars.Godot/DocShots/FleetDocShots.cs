using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Selection;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shot of a fleet on the global map with a march queued across an ocean.</summary>
/// <remarks>
/// <para>Purpose: Picks one of the seat's own fleets, finds a water hex a long way off by walking the sea from the fleet's hex, frames both ends, and orders the march as a player does: the fleet is selected, the pointer rests on the far hex until the route preview shows, and a double-click orders it. The fleet is then selected again, so that the picture shows the fleet picked with its march drawn.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for this shot, in a global match that was just started.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the march stands. A seat with no fleet, or a fleet with no far water, leaves the shot unstaged, and the director then names it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class FleetDocShots : IDocShotScene
{
    private const int SettleFrames = 150;
    private const int HoverFrames = 40;
    private const int FarthestSteps = 11;
    private const int NearestSteps = 5;
    private const int MarginHexes = 2;

    private int _step;
    private int _wait;
    private UnitPile? _pile;
    private HexCell? _target;

    /// <inheritdoc />
    public int FrameLimit => 2400;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => MapOf(tree) is { Board: not null };

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        if (_wait > 0)
        {
            _wait--;
            return false;
        }

        MatchMap map = MapOf(tree)!;
        switch (_step)
        {
            case 0:
                return Frame(map);
            case 1:
                map.Input.Select(UnitSelection.Of(Fleet(map)));
                return Next(HoverFrames);
            case 2:
                if (map.ScreenOf(_target!.Value) is { } at)
                {
                    DocShotParts.MoveMouse(tree.Root, at);
                    return Next(HoverFrames);
                }

                return false;
            case 3:
                DocShotParts.Click(tree.Root, map.ScreenOf(_target!.Value)!.Value);
                return Next(5);
            case 4:
                DocShotParts.Click(tree.Root, map.ScreenOf(_target!.Value)!.Value, true);
                return Next(HoverFrames);
            case 5:
                // An ordered march clears the selection, so the fleet is picked again to show the panel and the ring.
                map.Input.Select(UnitSelection.Of(Fleet(map)));
                DocShotParts.MoveMouse(tree.Root, new Vector2(tree.Root.GetVisibleRect().Size.X - 30f, tree.Root.GetVisibleRect().Size.Y - 200f));
                return Next(HoverFrames);
            default:
                return true;
        }
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => null;

    private static MatchMap? MapOf(SceneTree tree) => tree.Root.FindChildren("Match", string.Empty, true, false).OfType<MatchMap>().FirstOrDefault();

    private bool Next(int wait)
    {
        _step++;
        _wait = wait;
        return false;
    }

    private IEnumerable<UnitId> Fleet(MatchMap map) =>
        _pile!.Units.Where(unit => unit.Type == UnitType.Naval && unit.Carrier is null && unit.Owner.Seat == map.Board!.Viewer).Select(unit => unit.Id);

    // Finds the fleet and its far water, and frames both ends.
    private bool Frame(MatchMap map)
    {
        MapBoard board = map.Board!;
        foreach (UnitPile pile in board.Piles.Where(pile => pile.Units.Any(unit => unit.Type == UnitType.Naval && unit.Carrier is null && unit.Owner.Seat == board.Viewer)))
        {
            if (FarWater(board, pile.Cell) is { } far)
            {
                _pile = pile;
                _target = far;
                GameLog.Info("Doc shot: the fleet on {0} will sail to {1}", pile.Cell, far);
                // A margin of two hexes around each end keeps the fleet and the end of the march clear of the console and the minimap.
                map.FrameCells([.. HexGrid.Disk(pile.Cell, MarginHexes), .. HexGrid.Disk(far, MarginHexes)]);
                return Next(SettleFrames);
            }
        }

        return false;
    }

    // Walks the sea outward from a hex and returns a hex that lies as many steps away as the sea allows, within the limits.
    private static HexCell? FarWater(MapBoard board, HexCell from)
    {
        var steps = new Dictionary<HexCell, int> { [from] = 0 };
        var queue = new Queue<HexCell>([from]);
        while (queue.Count > 0)
        {
            HexCell current = queue.Dequeue();
            if (steps[current] >= FarthestSteps)
            {
                continue;
            }

            foreach (HexCell next in HexGrid.Disk(current, 1).Where(cell => !steps.ContainsKey(cell) && board.Map.Hexes.TryGetValue(cell, out StrategicHex? row) && row.Terrain == TerrainKind.Water))
            {
                steps[next] = steps[current] + 1;
                queue.Enqueue(next);
            }
        }

        // Only a hex that the open sea reaches in as few steps as the grid allows, so that the march crosses water and not a coast.
        ImmutableArray<HexCell> far =
        [
            .. steps.Where(pair => pair.Value >= NearestSteps && !HexGrid.Disk(from, pair.Value - 1).Contains(pair.Key))
                .OrderByDescending(pair => pair.Value)
                .ThenBy(pair => pair.Key)
                .Select(pair => pair.Key),
        ];
        return far.IsDefaultOrEmpty ? null : far[0];
    }
}
