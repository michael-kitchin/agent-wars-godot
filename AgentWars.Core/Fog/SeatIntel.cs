using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Fog;

/// <summary>Everything one seat remembers of the map and of other units.</summary>
/// <remarks>
/// <para>Purpose: Keeps the hexes it has explored and the sightings of other units. Only this seat and the host may read it.</para>
/// <para>When to use: In a match seat, when fog of war is on.</para>
/// <para>Expected outcome: An immutable value. With fog off it stays empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hexes">The explored hexes.</param>
/// <param name="Units">The sightings of units of other owners.</param>
public sealed record SeatIntel(ImmutableSortedDictionary<HexCell, HexIntel> Hexes, ImmutableSortedDictionary<UnitId, UnitIntel> Units)
{
    /// <summary>The intel of a seat that has seen nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a new seat a value to start from.</para>
    /// <para>When to use: When a match starts and when fog is turned off.</para>
    /// <para>Expected outcome: No hexes and no sightings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SeatIntel Empty { get; } = new(ImmutableSortedDictionary<HexCell, HexIntel>.Empty, ImmutableSortedDictionary<UnitId, UnitIntel>.Empty);
}
