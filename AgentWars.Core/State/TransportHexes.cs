using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.State;

/// <summary>The hexes where a ship may load and unload.</summary>
/// <remarks>
/// <para>Purpose: Ports the boarding and landing hexes of the reference: coastal hexes, water hexes with a seaport that the owner controls, and land hexes with a seaport.</para>
/// <para>When to use: By cargo slot edits, boarding orders and the transports of Neutral.</para>
/// <para>Expected outcome: Pure functions of the map and state. Seaports come from <see cref="MatchState.Infrastructure"/>, so a bombed seaport no longer counts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TransportHexes
{
    /// <summary>Tells whether an owner's units may board a ship on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A coastal hex always allows it. A water hex needs a seaport that the owner controls. A land hex needs a seaport and sea access.</para>
    /// <para>When to use: When a unit boards a ship.</para>
    /// <para>Expected outcome: True when boarding is allowed. A hex that is not on the map is false.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner of the unit that boards.</param>
    /// <param name="cell">The hex of the ship.</param>
    public static bool CanBoard(GameMap map, MatchState state, Owner owner, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Checking whether {0} may board on a hex", owner);
        if (!map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return false;
        }

        return hex.Terrain switch
        {
            TerrainKind.Coastal => true,
            TerrainKind.Water => HasSeaport(state, cell) && Controls(state, owner, cell),
            _ => HasSeaport(state, cell) && hex.HasSeaAccess,
        };
    }

    /// <summary>Tells whether an owner's cargo may be unloaded on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A coastal or wetland hex always allows it. A water hex needs a seaport that the owner controls. A land hex needs a seaport.</para>
    /// <para>When to use: When a slot is emptied, and when a ship of Neutral looks for a landing.</para>
    /// <para>Expected outcome: True when unloading is allowed. A hex that is not on the map is false.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner of the ship.</param>
    /// <param name="cell">The hex of the ship.</param>
    public static bool CanUnload(GameMap map, MatchState state, Owner owner, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Checking whether {0} may unload on a hex", owner);
        if (!map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return false;
        }

        return hex.Terrain switch
        {
            TerrainKind.Coastal or TerrainKind.Wetlands => true,
            TerrainKind.Water => HasSeaport(state, cell) && Controls(state, owner, cell),
            _ => HasSeaport(state, cell),
        };
    }

    /// <summary>Tells whether a hex still has a seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the seaport count after damage.</para>
    /// <para>When to use: By the two rules above.</para>
    /// <para>Expected outcome: True when the count is above zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="cell">The hex.</param>
    private static bool HasSeaport(MatchState state, HexCell cell) => state.Infrastructure.GetValueOrDefault(cell).Seaports > 0;

    /// <summary>Tells whether an owner controls a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that nobody controls has no entry, so it counts for no one.</para>
    /// <para>When to use: By the two rules above, for water hexes.</para>
    /// <para>Expected outcome: True when the hex's controller is the owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="cell">The hex.</param>
    private static bool Controls(MatchState state, Owner owner, HexCell cell) => state.Control.TryGetValue(cell, out Owner controller) && controller == owner;
}
