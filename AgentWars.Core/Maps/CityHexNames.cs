using System.Collections.Frozen;
using System.Runtime.CompilerServices;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Names the city of a strategic hex.</summary>
/// <remarks>
/// <para>Purpose: The one rule for which city a hex's honor carries. The map names tactical cells, and a hex with several named cells takes the one with the lowest cell value.</para>
/// <para>When to use: Wherever a strategic hex is named by its city.</para>
/// <para>Expected outcome: The same name for a hex on every computer.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map.</para>
/// </remarks>
public static class CityHexNames
{
    /// <summary>The names by strategic hex of each map that was asked, held only as long as the map.</summary>
    private static readonly ConditionalWeakTable<GameMap, FrozenDictionary<HexCell, string>> Built = [];

    /// <summary>Gives the city name of a strategic hex.</summary>
    /// <param name="map">The map.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <returns>The name, or null when the hex holds no named cell.</returns>
    public static string? NameOf(GameMap map, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(map);
        return Built.GetValue(map, Build).GetValueOrDefault(hex);
    }

    /// <summary>Groups the named cells of a map by their strategic hex.</summary>
    /// <param name="map">The map.</param>
    private static FrozenDictionary<HexCell, string> Build(GameMap map) =>
        map.CityNames
            .GroupBy(pair => HexGrid.Parent(pair.Key, map.Profile.Resolutions.Strategic))
            .ToFrozenDictionary(group => group.Key, group => group.MinBy(pair => pair.Key).Value);
}
