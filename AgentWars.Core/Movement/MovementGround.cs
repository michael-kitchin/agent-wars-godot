using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Movement;

/// <summary>The board that movement rules read.</summary>
/// <remarks>
/// <para>Purpose: Pairs the immutable map with the infrastructure that stands now, because a seaport can be destroyed during a match and the map only has the counts from the start.</para>
/// <para>When to use: Build one for each movement question, from the map and the match's infrastructure.</para>
/// <para>Expected outcome: A value that answers the seaport count of a hex. A hex with no entry has the map's own count.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The loaded map.</param>
/// <param name="Infrastructure">The infrastructure that differs from the map's, by strategic hex.</param>
public sealed record MovementGround(GameMap Map, IReadOnlyDictionary<HexCell, HexInfrastructure> Infrastructure)
{
    /// <summary>Counts the seaports that a hex has now.</summary>
    /// <remarks>
    /// <para>Purpose: A ship may enter a land hex only through a seaport that still stands.</para>
    /// <para>When to use: By the naval movement rules.</para>
    /// <para>Expected outcome: The count from the match's infrastructure when it has the hex, otherwise from the map, and 0 for a hex that is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The strategic cell.</param>
    internal int SeaportsOf(HexCell cell) =>
        Infrastructure.TryGetValue(cell, out HexInfrastructure current)
            ? current.Seaports
            : Map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Infrastructure.Seaports : 0;
}
