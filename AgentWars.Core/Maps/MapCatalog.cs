using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Maps;

/// <summary>Lists the maps that exist.</summary>
/// <remarks>
/// <para>Purpose: Makes a wrong map ID fail early, before it becomes part of a file path, and holds the global map's profile.</para>
/// <para>When to use: Before loading or starting a match on a map.</para>
/// <para>Expected outcome: The global map and 23 regions, with the resolutions of each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapCatalog
{
    /// <summary>The ID of the global map.</summary>
    /// <remarks>
    /// <para>Purpose: Names the one map that has no manifest.</para>
    /// <para>When to use: Wherever the global map is told from a region.</para>
    /// <para>Expected outcome: <c>global</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string GlobalId = "global";

    /// <summary>The strategic and tactical resolutions of each region.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's regional rules catalog. Six regions use 2 and 5, and seventeen use 3 and 6.</para>
    /// <para>When to use: By <see cref="TryGetResolutions"/> and <see cref="Ids"/>.</para>
    /// <para>Expected outcome: 23 entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly FrozenDictionary<string, MapResolutions> Regions = new Dictionary<string, MapResolutions>(StringComparer.Ordinal)
    {
        ["australia_new_zealand"] = new(2, 5),
        ["eastern_asia"] = new(2, 5),
        ["eastern_europe"] = new(2, 5),
        ["northern_america"] = new(2, 5),
        ["south_america"] = new(2, 5),
        ["south_eastern_asia"] = new(2, 5),
        ["caribbean"] = new(3, 6),
        ["central_america"] = new(3, 6),
        ["central_asia"] = new(3, 6),
        ["horn_and_great_lakes"] = new(3, 6),
        ["libya_egypt_sudan"] = new(3, 6),
        ["maghreb"] = new(3, 6),
        ["middle_africa_north"] = new(3, 6),
        ["middle_africa_south"] = new(3, 6),
        ["northern_europe"] = new(3, 6),
        ["southern_africa"] = new(3, 6),
        ["southern_asia_east"] = new(3, 6),
        ["southern_asia_west"] = new(3, 6),
        ["southern_east_africa"] = new(3, 6),
        ["southern_europe"] = new(3, 6),
        ["west_africa_coast"] = new(3, 6),
        ["western_asia_north"] = new(3, 6),
        ["western_europe"] = new(3, 6),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The profile of the global map.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the reference's global economy and scaleranks, and a maximum of six sides.</para>
    /// <para>When to use: When a match or a load asks for the global map.</para>
    /// <para>Expected outcome: Infantry 20, armor 40, naval 100, air 60, missile 200, range 12, minimums 2, 5, 10, 21 and strike cells 9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapProfile Global { get; } = new(
        GlobalId,
        "Global",
        MapResolutions.Global,
        new MapRules
        {
            InfantryCost = 20,
            ArmorCost = 40,
            NavalCost = 100,
            AirCost = 60,
            MissileCost = 200,
            MissileRangeHexes = 12,
            ArmorMinUrbanCells = 2,
            AirMinUrbanCells = 5,
            NavalMinUrbanCells = 10,
            AdvancedMinUrbanCells = 21,
            StrategicStrikeUrbanCells = 9,
        },
        new MapScaleranks(5, 5, 5, 6),
        SeatList.MaxSeats);

    /// <summary>Every map ID, the global map first and then the regions in ordinal order.</summary>
    /// <remarks>
    /// <para>Purpose: The order in which tests and lists walk the maps.</para>
    /// <para>When to use: When all maps are needed.</para>
    /// <para>Expected outcome: 24 IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> Ids { get; } = [GlobalId, .. Regions.Keys.Order(StringComparer.Ordinal)];

    /// <summary>Tells whether an ID names a map.</summary>
    /// <remarks>
    /// <para>Purpose: Checks untrusted text before it reaches a file path.</para>
    /// <para>When to use: At every entry point that takes a map ID.</para>
    /// <para>Expected outcome: True for <c>global</c> and the 23 regional IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The ID to check.</param>
    public static bool Exists(string? mapId)
    {
        GameLog.Trace("Checking whether map {0} exists", mapId);
        return mapId is not null && (string.Equals(mapId, GlobalId, StringComparison.Ordinal) || Regions.ContainsKey(mapId));
    }

    /// <summary>Looks up the resolutions of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the loader the grid a map lives on before it reads any file.</para>
    /// <para>When to use: When loading a map or checking a manifest.</para>
    /// <para>Expected outcome: The resolutions, or null for an unknown ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    public static MapResolutions? TryGetResolutions(string? mapId)
    {
        GameLog.Trace("Looking up the resolutions of map {0}", mapId);
        return string.Equals(mapId, GlobalId, StringComparison.Ordinal) ? MapResolutions.Global
            : mapId is not null && Regions.TryGetValue(mapId, out MapResolutions? found) ? found : null;
    }
}
