using System.Collections.Frozen;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Surface;

/// <summary>Which forests draw deciduous trees in place of conical evergreens.</summary>
/// <remarks>
/// <para>Purpose: A forest between the tropics reads as tropical and one outside them as temperate or boreal. The owner's rule: each forest cell's center latitude against the tropics decides, and a strategic hex whose forest cells fall on both sides draws every tree deciduous, so a hex is deciduous when any of its forest tactical cells lies between the tropics. A forest hex with no forest tactical cell is judged by its own center. The world map and a battle ask the same question of the hex, so a place keeps its trees in both.</para>
/// <para>When to use: Once, when a map or a battle loads.</para>
/// <para>Expected outcome: The hexes or cells whose trees are <see cref="HintKind.DeciduousTree"/>. Every other forest keeps <see cref="HintKind.Tree"/>.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class ForestTrees
{
    /// <summary>The latitude of the tropics of Cancer and Capricorn, in degrees.</summary>
    public const double TropicDegrees = 23.44;

    /// <summary>Tells whether a latitude lies between the tropics or on one.</summary>
    /// <param name="latitude">The latitude in degrees.</param>
    /// <returns>Whether it is tropical.</returns>
    public static bool IsTropical(double latitude) => Math.Abs(latitude) <= TropicDegrees;

    /// <summary>The strategic hexes of a map whose forests draw deciduous trees.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The hexes.</returns>
    public static IReadOnlySet<HexCell> DeciduousHexes(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return DeciduousHexes(
            map.Hexes.Values.Select(hex => (hex.Cell, hex.Terrain)),
            map.TacticalCells.Select(entry => (entry.Key, entry.Value.Terrain)),
            map.Profile.Resolutions.Strategic);
    }

    /// <summary>The strategic hexes whose forests draw deciduous trees, from the terrain of the hexes and of their tactical cells.</summary>
    /// <remarks>
    /// <para>Purpose: The rule in the class comment, without a map, so that it can be tested with chosen cells.</para>
    /// <para>When to use: By <see cref="DeciduousHexes(GameMap)"/>.</para>
    /// <para>Expected outcome: A hex with a tropical forest tactical cell, or a forest hex with no forest tactical cell and a tropical center.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="hexes">The strategic hexes with their terrain.</param>
    /// <param name="tacticalCells">The tactical cells with their terrain.</param>
    /// <param name="strategicResolution">The resolution of the strategic hexes.</param>
    /// <returns>The hexes.</returns>
    public static IReadOnlySet<HexCell> DeciduousHexes(IEnumerable<(HexCell Cell, TerrainKind Terrain)> hexes, IEnumerable<(HexCell Cell, TerrainKind Terrain)> tacticalCells, int strategicResolution)
    {
        ArgumentNullException.ThrowIfNull(hexes);
        ArgumentNullException.ThrowIfNull(tacticalCells);
        HashSet<HexCell> wooded = [];
        HashSet<HexCell> deciduous = [];
        foreach ((HexCell cell, TerrainKind terrain) in tacticalCells)
        {
            if (terrain != TerrainKind.Forest)
            {
                continue;
            }

            HexCell hex = HexGrid.Parent(cell, strategicResolution);
            wooded.Add(hex);
            if (!deciduous.Contains(hex) && IsTropical(HexGrid.Center(cell).Latitude))
            {
                deciduous.Add(hex);
            }
        }

        deciduous.UnionWith(hexes
            .Where(entry => entry.Terrain == TerrainKind.Forest && !wooded.Contains(entry.Cell) && IsTropical(HexGrid.Center(entry.Cell).Latitude))
            .Select(entry => entry.Cell));
        return deciduous.ToFrozenSet();
    }

    /// <summary>The fine cells of a battle whose strategic hex draws deciduous trees.</summary>
    /// <param name="map">The map.</param>
    /// <param name="cells">The battle's cells.</param>
    /// <returns>Those of the cells that are deciduous.</returns>
    public static IReadOnlySet<HexCell> DeciduousCells(GameMap map, IEnumerable<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(cells);
        IReadOnlySet<HexCell> hexes = DeciduousHexes(map);
        int resolution = map.Profile.Resolutions.Strategic;
        return cells.Where(cell => hexes.Contains(HexGrid.Parent(cell, resolution))).ToFrozenSet();
    }
}
