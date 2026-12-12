using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Maps;

/// <summary>The checked contents of a regional map's manifest.</summary>
/// <remarks>
/// <para>Purpose: Holds the hexes, home regions, naval passages, origin areas and economy of one region after the reader has checked them.</para>
/// <para>When to use: Read one with <see cref="RegionManifestReader"/>. Turn it into a <see cref="MapProfile"/> with <see cref="ToProfile"/>.</para>
/// <para>Expected outcome: Hexes in the manifest's sorted order and at least two side groups.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record RegionManifest
{
    /// <summary>The region ID.</summary>
    /// <remarks>
    /// <para>Purpose: Ties the manifest to a map of the catalog.</para>
    /// <para>When to use: By <see cref="GameMapLoader"/>.</para>
    /// <para>Expected outcome: The name of the region folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Id { get; init; }

    /// <summary>The name to show.</summary>
    /// <remarks>
    /// <para>Purpose: Names the map for players.</para>
    /// <para>When to use: Through <see cref="ToProfile"/>.</para>
    /// <para>Expected outcome: A name that is not blank.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string DisplayName { get; init; }

    /// <summary>The strategic and tactical resolutions.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the two grids of the map.</para>
    /// <para>When to use: By <see cref="GameMapLoader"/>.</para>
    /// <para>Expected outcome: The same pair as the catalog, once the loader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MapResolutions Resolutions { get; init; }

    /// <summary>The economy numbers.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the costs and build limits.</para>
    /// <para>When to use: Through <see cref="ToProfile"/>.</para>
    /// <para>Expected outcome: Eleven positive numbers whose costs have the right ratios.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MapRules Rules { get; init; }

    /// <summary>The scalerank limits.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which cities, airports and seaports count.</para>
    /// <para>When to use: Through <see cref="ToProfile"/>.</para>
    /// <para>Expected outcome: The four limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MapScaleranks Scaleranks { get; init; }

    /// <summary>The strategic hexes of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the whole map with the role of each hex.</para>
    /// <para>When to use: By <see cref="GameMapLoader"/>.</para>
    /// <para>Expected outcome: One entry for each hex, in manifest order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<RegionHex> Hexes { get; init; }

    /// <summary>The home regions.</summary>
    /// <remarks>
    /// <para>Purpose: Names the homes, and their number limits the sides.</para>
    /// <para>When to use: By <see cref="GameMapLoader"/>.</para>
    /// <para>Expected outcome: Two or more groups with different IDs, in manifest order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SideGroup> SideGroups { get; init; }

    /// <summary>The named passages.</summary>
    /// <remarks>
    /// <para>Purpose: Their hexes are stored as coastal, so that ships can use them.</para>
    /// <para>When to use: By <see cref="GameMapLoader"/>.</para>
    /// <para>Expected outcome: The passages, possibly none. Every hex is on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<NavalPassage> NavalPassages { get; init; }

    /// <summary>The places that units are born in.</summary>
    /// <remarks>
    /// <para>Purpose: Gives names and codes to the IDs of the origin units pack.</para>
    /// <para>When to use: By <see cref="GameMapLoader"/>.</para>
    /// <para>Expected outcome: The places, possibly none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<OriginArea> OriginAreas { get; init; }

    /// <summary>Builds the profile of this region.</summary>
    /// <remarks>
    /// <para>Purpose: A region may hold one side for each home region, up to <see cref="SeatList.MaxSeats"/>.</para>
    /// <para>When to use: When a map is loaded or listed.</para>
    /// <para>Expected outcome: A profile whose maximum is the smaller of the side group count and six.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapProfile ToProfile()
    {
        GameLog.Trace("Making the profile of region {0}", Id);
        return new MapProfile(Id, DisplayName, Resolutions, Rules, Scaleranks, Math.Min(SideGroups.Length, SeatList.MaxSeats));
    }
}
