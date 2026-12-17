using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Everything that a map is built from.</summary>
/// <remarks>
/// <para>Purpose: Holds the profile, the strategic hexes with their roles, the parsed metadata and land mass packs, and the cells of the naval passages. Making this value is the file reading. Building the map from it is a pure step that tests can run on small packs written in code.</para>
/// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record MapSources
{
    /// <summary>The profile of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the resolutions and the scalerank limits.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: The profile that the built map keeps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MapProfile Profile { get; init; }

    /// <summary>The strategic hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Says which hexes the packs must cover.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: Every hex with its role. A global hex has the role <see cref="HexRole.None"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<RegionHex> Hexes { get; init; }

    /// <summary>The strategic metadata pack.</summary>
    /// <remarks>
    /// <para>Purpose: Classifies a hex that has no tactical cells.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: One record for each hex, once checked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MetadataPackJson Strategic { get; init; }

    /// <summary>The tactical metadata pack.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the terrain and features of every tactical cell.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: One record for each cell, once checked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MetadataPackJson Tactical { get; init; }

    /// <summary>The strategic land mass pack.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the water share and the land mass IDs of each hex.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: One record for each hex, once checked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LandMassPackJson LandMass { get; init; }

    /// <summary>The hexes of the naval passages.</summary>
    /// <remarks>
    /// <para>Purpose: These hexes are stored as at least coastal.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: The hexes, or none on the global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<HexCell> PassageCells { get; init; } = [];

    /// <summary>The strategic naming pack.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the usual name of each country code.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: The pack, or null in a test that has no names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NamingPackJson? StrategicNaming { get; init; }

    /// <summary>The tactical naming pack.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the birth country of each tactical cell.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: The pack, or null in a test that has no names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NamingPackJson? TacticalNaming { get; init; }

    /// <summary>The origin units pack.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the origin area of each tactical cell.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: The pack of a region, or null on the global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OriginUnitsPackJson? OriginUnits { get; init; }

    /// <summary>The origin areas of the manifest.</summary>
    /// <remarks>
    /// <para>Purpose: Gives names and codes to the IDs of the origin units pack.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
    /// <para>Expected outcome: The areas, or none on the global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<OriginArea> OriginCatalog { get; init; } = [];

    /// <summary>The weather pack, or null for a map built without one.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the weather of each hex into the map.</para>
    /// <para>When to use: Set by the loader.</para>
    /// <para>Expected outcome: Null means every hex is mild.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public WeatherPackJson? Weather { get; init; }

    /// <summary>The road and railway sides of the tactical cells, empty when the optional pack is missing.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the optional pack into the map builder.</para>
    /// <para>When to use: Set by the loader.</para>
    /// <para>Expected outcome: Empty for a source set that was built by hand.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RoadRailSidesReader.Sides RoadRail { get; init; } = RoadRailSidesReader.Sides.Empty;
}
