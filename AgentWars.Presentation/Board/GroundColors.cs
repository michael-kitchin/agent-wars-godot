using System.Collections.Frozen;
using System.Runtime.CompilerServices;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Board;

/// <summary>The ground color of every hex of a map, worked out once for each palette.</summary>
/// <remarks>
/// <para>Purpose: A hex's color depends on its terrain kind and, for a Water hex, on its latitude, and every view needs it for every hex. Working it out again for each view put the latitude of every Water hex on the frame time's tail.</para>
/// <para>When to use: Call <see cref="Of"/> with the map instead of <see cref="TerrainPalette.GroundOf"/> for each hex.</para>
/// <para>Expected outcome: The same colors as <see cref="TerrainPalette.GroundOf"/>, from a table made on first use and dropped with its map, so a finished match keeps no map in memory.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GroundColors
{
    /// <summary>The tables made so far, one for each map that is still in use. The keys are weak, because each match loads a map of its own.</summary>
    private static readonly ConditionalWeakTable<GameMap, Entry> Tables = new();

    /// <summary>A table with the palette that it was made for, so a new palette makes a new table.</summary>
    /// <param name="Palette">The palette.</param>
    /// <param name="Colors">The colors.</param>
    private sealed record Entry(MapPalette Palette, FrozenDictionary<HexCell, RgbColor> Colors);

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
        MapPalette palette = MapPaletteChoice.Process.Palette;
        if (Tables.TryGetValue(map, out Entry? known) && ReferenceEquals(known.Palette, palette))
        {
            return known.Colors;
        }

        var made = new Entry(palette, map.Hexes.ToFrozenDictionary(pair => pair.Key, pair => TerrainPalette.GroundOf(palette, pair.Key, pair.Value.Terrain)));
        Tables.AddOrUpdate(map, made);
        return made.Colors;
    }
}
