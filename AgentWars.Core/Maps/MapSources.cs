using System.Collections.Immutable;

namespace AgentWars.Core.Maps;

/// <summary>Everything that a map is built from.</summary>
/// <remarks>
/// <para>Purpose: Holds the profile, the strategic hexes with their roles, the parsed metadata and land mass packs, and the cells of the naval passages. Making this value is the file reading. Building the map from it is a pure step that tests can run on small packs written in code.</para>
/// <para>When to use: By <see cref="GameMapLoader.Build"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Profile">The profile of the map.</param>
/// <param name="Hexes">The strategic hexes. A global hex has the role <see cref="HexRole.None"/>.</param>
/// <param name="Strategic">The strategic metadata pack.</param>
/// <param name="Tactical">The tactical metadata pack.</param>
/// <param name="LandMass">The strategic land mass pack.</param>
/// <param name="PassageCells">The hexes of the naval passages, which a region may have.</param>
/// <param name="StrategicNaming">The strategic naming pack, or null in a test that has no names.</param>
/// <param name="TacticalNaming">The tactical naming pack, or null in a test that has no names.</param>
/// <param name="OriginUnits">The origin units pack of a region, or null.</param>
/// <param name="OriginCatalog">The manifest's origin areas.</param>
internal sealed record MapSources(
    MapProfile Profile,
    ImmutableArray<RegionHex> Hexes,
    MetadataPackJson Strategic,
    MetadataPackJson Tactical,
    LandMassPackJson LandMass,
    ImmutableHashSet<AgentWars.Core.Geometry.HexCell> PassageCells,
    NamingPackJson? StrategicNaming = null,
    NamingPackJson? TacticalNaming = null,
    OriginUnitsPackJson? OriginUnits = null,
    ImmutableArray<OriginArea> OriginCatalog = default);
