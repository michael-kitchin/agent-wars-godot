using System.Collections.Frozen;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Surface;

/// <summary>The levels of a map's terrain and cities, from its start data.</summary>
/// <remarks>
/// <para>Purpose: Says which cells count as neighbors: strategic hexes of one terrain for the world map's hints, fine cells of one terrain for a battle's, and fine urban cells for blocks.</para>
/// <para>When to use: Once when a map or a battle loads. Exploration, a seat's view and lost cities are never fed in, so a level never changes during a match.</para>
/// <para>Expected outcome: One level for each cell that takes one (<see cref="HintLevels"/>).</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class TerrainLevels
{
    /// <summary>How far past a battle's cells its neighbors are counted, which is enough for two passes.</summary>
    private const int BattleMargin = 2;

    /// <summary>The level of every strategic hex whose terrain has hints.</summary>
    /// <param name="map">The map.</param>
    public static IReadOnlyDictionary<HexCell, HintLevel> OfHexes(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return ByTerrain(map.Hexes.Values.Select(hex => (hex.Cell, hex.Terrain)));
    }

    /// <summary>The levels of the fine cells of a battle and two rings round it, counted from the whole map's terrain.</summary>
    /// <param name="map">The map.</param>
    /// <param name="cells">The battle's cells.</param>
    public static IReadOnlyDictionary<HexCell, HintLevel> OfBattle(GameMap map, IEnumerable<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(cells);
        return ByTerrain(cells.SelectMany(cell => HexGrid.Disk(cell, BattleMargin)).Distinct()
            .Where(map.TacticalCells.ContainsKey)
            .Select(cell => (cell, map.TacticalCells[cell].Terrain)));
    }

    /// <summary>The level of every urban fine cell of the map, across the borders of its strategic hexes.</summary>
    /// <param name="map">The map.</param>
    public static IReadOnlyDictionary<HexCell, HintLevel> OfUrban(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return HintLevels.Of<HexCell>(map.TacticalCells.Where(entry => entry.Value.IsUrban).Select(entry => entry.Key).ToHashSet(), Around);
    }

    /// <summary>Gives the levels of cells grouped by their terrain.</summary>
    /// <remarks>
    /// <para>Purpose: A neighbor counts only when it has the same terrain, and a terrain with no hints takes no level.</para>
    /// <para>When to use: By <see cref="OfHexes"/> and <see cref="OfBattle"/>.</para>
    /// <para>Expected outcome: One level for each cell whose terrain has hints.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells with their terrain.</param>
    /// <returns>The levels.</returns>
    private static FrozenDictionary<HexCell, HintLevel> ByTerrain(IEnumerable<(HexCell Cell, TerrainKind Terrain)> cells) =>
        cells.Where(entry => !HintKinds.For(entry.Terrain).IsEmpty)
            .GroupBy(entry => entry.Terrain)
            .SelectMany(group => HintLevels.Of<HexCell>(group.Select(entry => entry.Cell).ToHashSet(), Around))
            .ToFrozenDictionary();

    /// <summary>Gives the cells next to a cell, whether or not they are on the map.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Six cells, or five next to a pentagon.</returns>
    private static IEnumerable<HexCell> Around(HexCell cell) => HexGrid.Disk(cell, 1).Where(other => other != cell);
}
