using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>A loaded map.</summary>
/// <remarks>
/// <para>Purpose: An immutable value that holds the profile, homes, strategic hexes and tactical cells. Nothing holds a current map, so several matches and clients can share one process.</para>
/// <para>When to use: Make one with <see cref="GameMapLoader.Load"/> and pass it to whatever needs it.</para>
/// <para>Expected outcome: A map that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Profile">The name, resolutions, economy and side maximum.</param>
/// <param name="Homes">The home regions, in manifest order on a region and in ordinal order on the global map.</param>
/// <param name="Hexes">The strategic hexes in cell order.</param>
/// <param name="TacticalCells">Every tactical cell of every strategic hex.</param>
/// <param name="BirthCountries">The birth country of each tactical cell that has one. Equal countries share one object.</param>
/// <param name="OriginAreas">The origin area of each tactical cell that has one, which is empty on the global map.</param>
public sealed record GameMap(
    MapProfile Profile,
    ImmutableArray<HomeRegion> Homes,
    ImmutableSortedDictionary<HexCell, StrategicHex> Hexes,
    FrozenDictionary<HexCell, TacticalCell> TacticalCells,
    FrozenDictionary<HexCell, BirthCountry> BirthCountries,
    FrozenDictionary<HexCell, OriginArea> OriginAreas);
