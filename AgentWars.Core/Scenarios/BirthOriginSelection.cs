using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Scenarios;

/// <summary>Picks where inside its hex a unit was born.</summary>
/// <remarks>
/// <para>Purpose: Chooses one tactical cell by a stable hash of the match seed and the unit ID, from the urban cells or else the cells that are not water.</para>
/// <para>When to use: By <c>MatchSetup.Create</c> for each unit.</para>
/// <para>Expected outcome: The unit's origin.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BirthOriginSelection
{
    /// <summary>Picks the origin of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: The pool is the hex's urban cells in cell order, or else those that are not water. The index is the stable hash of the seed, a colon and the unit ID, modulo the pool size. An empty pool gives an origin with no cell and the hex's terrain.</para>
    /// <para>When to use: When a unit is formed.</para>
    /// <para>Expected outcome: The origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="cell">The strategic hex of birth.</param>
    /// <param name="seed">The match seed.</param>
    /// <param name="id">The unit ID.</param>
    /// <param name="rubble">The tactical cells in rubble, which are no longer intact urban cells, or null for none.</param>
    public static UnitOrigin Select(GameMap map, HexCell cell, uint seed, UnitId id, IReadOnlyDictionary<HexCell, TacticalFeatures>? rubble = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Picking the birth origin of {0} in {1}", id, cell);
        Terrain.TerrainKind hexTerrain = map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Terrain : Terrain.TerrainKind.Water;
        ImmutableArray<(HexCell Cell, Terrain.TerrainKind Terrain, bool IsUrban)> children =
        [
            .. HexGrid.Children(cell, map.Profile.Resolutions.Tactical).Order().Select(child =>
                map.TacticalCells.TryGetValue(child, out TacticalCell found) ? (child, found.Terrain, found.IsUrban && rubble?.ContainsKey(child) != true) : (child, hexTerrain, false)),
        ];
        ImmutableArray<(HexCell Cell, Terrain.TerrainKind Terrain, bool IsUrban)> urban = [.. children.Where(child => child.IsUrban)];
        ImmutableArray<(HexCell Cell, Terrain.TerrainKind Terrain, bool IsUrban)> pool = urban.IsEmpty ? [.. children.Where(child => child.Terrain != Terrain.TerrainKind.Water)] : urban;
        if (pool.IsEmpty)
        {
            return new UnitOrigin(cell, null, hexTerrain, false);
        }

        uint hash = StableHash.Of(string.Create(CultureInfo.InvariantCulture, $"{seed}:{id}"));
        (HexCell born, Terrain.TerrainKind terrain, bool isUrban) = pool[(int)(hash % (uint)pool.Length)];
        return new UnitOrigin(cell, born, terrain, isUrban)
        {
            Country = map.BirthCountries.GetValueOrDefault(born),
            Area = map.OriginAreas.GetValueOrDefault(born),
        };
    }
}
