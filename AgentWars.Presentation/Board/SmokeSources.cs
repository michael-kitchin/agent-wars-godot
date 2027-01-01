using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Finds where smoke rises from on a match map and on a battle's map.</summary>
/// <remarks>
/// <para>Purpose: Smoke rises from the heaps of rubble that are drawn, and from the lost cells of a hex that has none, such as a lost port or a lost city with a name.</para>
/// <para>When to use: When a view arrives.</para>
/// <para>Expected outcome: The plumes of <see cref="SmokeLook"/> for the explored hexes, which tell no more than the rubble itself.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SmokeSources
{
    /// <summary>Gives the plumes of a match map.</summary>
    /// <param name="board">The board.</param>
    /// <param name="spots">The blocks of the map, or null when they are not drawn.</param>
    /// <param name="surface">The surface, which places the cells and finds water.</param>
    public static ImmutableArray<SmokePlume> ForBoard(MapBoard board, UrbanSpots? spots, MapSurface surface) => ForBoard(board, spots, surface, 1, null);

    /// <summary>Gives the plumes of a match map at a merge step.</summary>
    /// <remarks>
    /// <para>Purpose: Above step 1 smoke rises from the merged heaps, larger and fewer in a hex. A hex with no merged heap keeps exactly its plumes of single heaps, so no plume moves or goes when the step changes.</para>
    /// <para>When to use: For each step that the map draws.</para>
    /// <para>Expected outcome: At step 1, the plumes of the single heaps.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null board or surface.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="spots">The blocks of the map, or null when they are not drawn.</param>
    /// <param name="surface">The surface, which places the cells and finds water.</param>
    /// <param name="step">The merge step.</param>
    /// <param name="merged">The merged cities of the map, or null when they are not drawn.</param>
    public static ImmutableArray<SmokePlume> ForBoard(MapBoard board, UrbanSpots? spots, MapSurface surface, int step, MergedCities? merged)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(surface);
        List<SmokeSource> sources = [];
        Dictionary<string, int> limits = new(StringComparer.Ordinal);
        foreach (HexMarks marks in board.Marks.Where(marks => marks.HasRubble && board.IsExplored(marks.Cell)))
        {
            string hex = marks.Cell.ToString();
            int lost = marks.Start.UrbanCells - marks.Now.UrbanCells;
            if (step > 1 && merged?.Smoking(step, marks.Cell, lost) is { IsEmpty: false } groups)
            {
                limits[hex] = CityMergeScale.PlumesPerHex(step);
                sources.AddRange(groups.Select(group => new SmokeSource(hex, group.Group, group.Heap.Point.X, group.Heap.Point.Z, group.Heap.Scale * group.Heap.Height) { Growth = CityMergeScale.Growth(step) }));
                continue;
            }

            ImmutableArray<HintSpot> heaps = spots?.Smoking(marks.Cell, lost) ?? [];
            IEnumerable<(double X, double Z, double Top)> places = heaps.IsEmpty
                ? InfraMarks.LostCells(board, marks).Where(cell => !InfraMarks.IsWet(surface, cell.Cell, cell.Terrain)).Select(cell => At(surface, cell.Cell))
                : heaps.Select(heap => (heap.Point.X, heap.Point.Z, heap.Scale * heap.Height));
            sources.AddRange(places.Select((place, index) => new SmokeSource(hex, index, place.X, place.Z, place.Top)));
        }

        return [.. SmokeLook.Choose(sources, hex => limits.GetValueOrDefault(hex, SmokeLook.PlumesPerHex), SmokeLook.MostPlumes)];
    }

    /// <summary>Gives the plumes of a battle's map.</summary>
    /// <param name="view">The battle.</param>
    /// <param name="surface">The battle's surface.</param>
    /// <param name="heaps">The heaps of each rubble cell (<see cref="Battles.BattleGround.RubbleSpots"/>).</param>
    public static ImmutableArray<SmokePlume> ForBattle(BattleView view, MapSurface surface, IReadOnlyDictionary<HexCell, ImmutableArray<HintSpot>> heaps)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(heaps);
        List<SmokeSource> sources = [];
        foreach (BattleCellView cell in view.Cells.Where(cell => cell.Rubble).OrderBy(cell => cell.Cell))
        {
            string key = cell.Cell.ToString();
            if (heaps.TryGetValue(cell.Cell, out ImmutableArray<HintSpot> spots) && !spots.IsDefaultOrEmpty)
            {
                sources.AddRange(spots.Select((heap, index) => new SmokeSource(key, index, heap.Point.X, heap.Point.Z, heap.Scale * heap.Height)));
            }
            else if (!InfraMarks.IsWet(surface, cell.Cell, cell.Terrain))
            {
                (double x, double z, double top) = At(surface, cell.Cell);
                sources.Add(new SmokeSource(key, 0, x, z, top));
            }
        }

        return [.. SmokeLook.Choose(sources, SmokeLook.PlumesPerCell, SmokeLook.MostBattlePlumes)];
    }

    private static (double X, double Z, double Top) At(MapSurface surface, HexCell cell)
    {
        WorldPoint point = surface.Frame.WorldAt(HexGrid.Center(cell));
        return (point.X, point.Z, 0.0);
    }
}
