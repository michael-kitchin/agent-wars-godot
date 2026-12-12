using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Scenarios;

/// <summary>A hex that a unit may start on.</summary>
/// <remarks>
/// <para>Purpose: Holds the hex, its center and its stored terrain.</para>
/// <para>When to use: In the opening placement.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The strategic hex.</param>
/// <param name="Center">The hex's center.</param>
/// <param name="Terrain">The hex's stored terrain.</param>
internal sealed record SpawnCandidate(HexCell Cell, LatLng Center, TerrainKind Terrain)
{
    /// <summary>Tells whether land units may start here.</summary>
    /// <remarks>
    /// <para>Purpose: Any terrain but water and arctic.</para>
    /// <para>When to use: By the placement.</para>
    /// <para>Expected outcome: True for land.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsLand => Terrain is not (TerrainKind.Water or TerrainKind.Arctic);

    /// <summary>Tells whether naval units may start here.</summary>
    /// <remarks>
    /// <para>Purpose: Water or coastal.</para>
    /// <para>When to use: By the placement.</para>
    /// <para>Expected outcome: True for sea and coast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsNaval => Terrain is TerrainKind.Water or TerrainKind.Coastal;

    /// <summary>Lists the hexes of a home that are on the map, in cell order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference skips hexes that the map does not hold.</para>
    /// <para>When to use: By the placement.</para>
    /// <para>Expected outcome: One candidate for each hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="home">The home region.</param>
    public static List<SpawnCandidate> ForHome(GameMap map, HomeRegion home) =>
    [
        .. home.Hexes.Order().Where(map.Hexes.ContainsKey).Select(cell => new SpawnCandidate(cell, HexGrid.Center(cell), map.Hexes[cell].Terrain)),
    ];
}
