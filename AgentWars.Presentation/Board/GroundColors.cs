using System.Collections.Frozen;
using System.Runtime.CompilerServices;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Board;

/// <summary>The ground color of every hex of a map, worked out once.</summary>
/// <remarks>
/// <para>Purpose: A hex's color depends on its terrain kind and, for a Water hex, on its latitude, and every view needs it for every hex. Working it out again for each view put the latitude of every Water hex on the frame time's tail.</para>
/// <para>When to use: Call <see cref="Of"/> with the map instead of <see cref="TerrainPalette.GroundOf"/> for each hex.</para>
/// <para>Expected outcome: The same colors as <see cref="TerrainPalette.GroundOf"/>, from a table made on first use and dropped with its map, so a finished match keeps no map in memory.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GroundColors
{
    /// <summary>The tables made so far, one for each map that is still in use. The keys are weak, because each match loads a map of its own.</summary>
    private static readonly ConditionalWeakTable<GameMap, FrozenDictionary<HexCell, RgbColor>> Tables = new();

    /// <summary>Gives the ground colors of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the table on the first call and reuses it after.</para>
    /// <para>When to use: When building the looks of a map's hexes.</para>
    /// <para>Expected outcome: A color for every hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    public static FrozenDictionary<HexCell, RgbColor> Of(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return Tables.GetValue(map, static known => known.Hexes.ToFrozenDictionary(pair => pair.Key, pair => TerrainPalette.GroundOf(pair.Key, pair.Value.Terrain)));
    }
}
