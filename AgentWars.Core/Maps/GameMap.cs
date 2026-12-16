using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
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
    FrozenDictionary<HexCell, OriginArea> OriginAreas)
{
    /// <summary>The twelve months of weather of each strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the weather rules read a hex's month. A hex without a record is mild all year.</para>
    /// <para>When to use: Through <see cref="WeatherRules"/>.</para>
    /// <para>Expected outcome: Empty on a map built without a weather pack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FrozenDictionary<HexCell, ImmutableArray<WeatherMonth>> Weather { get; init; } = FrozenDictionary<HexCell, ImmutableArray<WeatherMonth>>.Empty;

    /// <summary>The names of each strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: The hex tooltip, the selection panel and the sentence about unseen battles name a hex.</para>
    /// <para>When to use: By the presentation.</para>
    /// <para>Expected outcome: Filled by the loader from the strategic naming pack. Empty for a map built without one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FrozenDictionary<HexCell, HexPlace> Places { get; init; } = FrozenDictionary<HexCell, HexPlace>.Empty;

    /// <summary>The area with the most tactical cells in each strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: The origin bonus compares it with a unit's own area. It holds country names on the global map and origin area IDs on a regional one.</para>
    /// <para>When to use: By the origin bonus.</para>
    /// <para>Expected outcome: A tie goes to the lowest text. Empty on a map without tactical areas.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FrozenDictionary<HexCell, string> MajorityAreas { get; init; } = FrozenDictionary<HexCell, string>.Empty;

    /// <summary>The country with the most tactical cells in each strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: The strategic origin bonus of the reference compares a unit's area with the country name of the hex, on every map.</para>
    /// <para>When to use: By the origin bonus.</para>
    /// <para>Expected outcome: A tie goes to the lowest name. Empty on a map without tactical countries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FrozenDictionary<HexCell, string> MajorityCountries { get; init; } = FrozenDictionary<HexCell, string>.Empty;

    /// <summary>The tactical cells that have a feature, for each strategic hex, in cell order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets damage and recounts avoid scanning every tactical cell.</para>
    /// <para>When to use: Through <c>CellFeatures</c>.</para>
    /// <para>Expected outcome: Filled by the loader. A hex without feature cells has no entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FrozenDictionary<HexCell, ImmutableArray<HexCell>> FeatureCells { get; init; } = FrozenDictionary<HexCell, ImmutableArray<HexCell>>.Empty;

    /// <summary>The name that each tactical cell with a labeled city shows.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the close view draw a yellow disk and the city's name on a cell. Tied cities are joined with " / ".</para>
    /// <para>When to use: By the close view's marks and names.</para>
    /// <para>Expected outcome: One entry for each tactical cell with a city of the map's label limit or better, and none for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FrozenDictionary<HexCell, string> CityNames { get; init; } = FrozenDictionary<HexCell, string>.Empty;

    /// <summary>The sides of each tactical cell that carry a road.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a battle march use roads and see which neighbor a road leads to.</para>
    /// <para>When to use: By battle movement and the battle's snapshot.</para>
    /// <para>Expected outcome: One entry for each cell that the optional pack covers, and none when the pack is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FrozenDictionary<HexCell, RoadRailSides> RoadSides { get; init; } = FrozenDictionary<HexCell, RoadRailSides>.Empty;

    /// <summary>The sides of each tactical cell that carry a railway.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a battle march use railways and see which neighbor a railway leads to.</para>
    /// <para>When to use: By battle movement and the battle's snapshot.</para>
    /// <para>Expected outcome: The same cells as <see cref="RoadSides"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FrozenDictionary<HexCell, RoadRailSides> RailSides { get; init; } = FrozenDictionary<HexCell, RoadRailSides>.Empty;
}
