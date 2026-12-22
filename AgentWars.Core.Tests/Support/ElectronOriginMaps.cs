using System.Collections.Concurrent;
using System.Collections.Frozen;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Tests.Support;

/// <summary>Gives a map the table that the Electron game compared the origin bonus with.</summary>
/// <remarks>
/// <para>Purpose: The Electron game compares a unit's area with the majority country of a hex, so on a regional map its origin bonus never applies. The port compares with the majority area. A parity test passes this map to the call that resolves a turn, so the whole rest of the turn stays compared.</para>
/// <para>When to use: Only at the call that resolves an exported or recorded strategic turn. Prompts, tools and battles keep the real map.</para>
/// <para>Expected outcome: The same map with <see cref="GameMap.MajorityAreas"/> holding country names. On the global map this is the same table. The result is kept for each map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ElectronOriginMaps
{
    private static readonly ConcurrentDictionary<GameMap, GameMap> Cache = new(ReferenceEqualityComparer.Instance);

    /// <summary>Gives the map with the country majorities of the Electron game.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the table by the same counting that the map loader uses, with the country names of the tactical cells.</para>
    /// <para>When to use: At the call that resolves a turn, in the tests named above.</para>
    /// <para>Expected outcome: A map equal to the given one except for its majority table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    public static GameMap For(GameMap map) => Cache.GetOrAdd(map, Build);

    /// <summary>Gives the hexes that have a majority country.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test name every land hex that has a country, which the removed table used to give.</para>
    /// <para>When to use: By the tests of the place names.</para>
    /// <para>Expected outcome: The strategic hexes with at least one tactical cell that has a birth country.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    public static IEnumerable<HexCell> CountryHexes(GameMap map) => For(map).MajorityAreas.Keys;

    private static GameMap Build(GameMap map)
    {
        FrozenDictionary<HexCell, string> countries = MajorityAreas.Majority(map.Profile, map.BirthCountries.Select(pair => (pair.Key, pair.Value.Name)));
        return map with { MajorityAreas = countries };
    }
}
