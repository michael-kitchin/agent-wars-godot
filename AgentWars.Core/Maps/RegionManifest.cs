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
/// <param name="Id">The region ID, which is also its folder name.</param>
/// <param name="DisplayName">The name to show.</param>
/// <param name="Resolutions">The strategic and tactical resolutions.</param>
/// <param name="Rules">The economy numbers.</param>
/// <param name="Scaleranks">The scalerank limits.</param>
/// <param name="Hexes">The strategic hexes of the map.</param>
/// <param name="SideGroups">The home regions, in manifest order.</param>
/// <param name="NavalPassages">The named passages, possibly none.</param>
/// <param name="OriginAreas">The places that units are born in.</param>
public sealed record RegionManifest(
    string Id, string DisplayName, MapResolutions Resolutions, MapRules Rules, MapScaleranks Scaleranks,
    ImmutableArray<RegionHex> Hexes, ImmutableArray<SideGroup> SideGroups,
    ImmutableArray<NavalPassage> NavalPassages, ImmutableArray<OriginArea> OriginAreas)
{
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
