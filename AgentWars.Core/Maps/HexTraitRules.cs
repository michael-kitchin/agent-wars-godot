using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Maps;

/// <summary>The arithmetic that gives a strategic hex its movement traits.</summary>
/// <remarks>
/// <para>Purpose: Keeps the half-of-the-land rule and the city limit in one place, so the loader and the tests use the same numbers.</para>
/// <para>When to use: By <see cref="GameMapLoader"/> after counting the land, mountain and arctic cells of a hex.</para>
/// <para>Expected outcome: The same flags as the reference's <c>strategicFlagsFromCounts</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HexTraitRules
{
    /// <summary>The number of urban cells from which a hex is a city.</summary>
    /// <remarks>
    /// <para>Purpose: Names the reference's limit of 86.</para>
    /// <para>When to use: By <see cref="Traits"/> and by tests.</para>
    /// <para>Expected outcome: 86.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int CityUrbanCells = 86;

    /// <summary>Decides the three flags from the counts of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hex is rugged or arctic when at least half of its land cells are, and a city when it has at least <see cref="CityUrbanCells"/> urban cells. A hex with no land cells is neither rugged nor arctic.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/> for each strategic hex.</para>
    /// <para>Expected outcome: The traits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="landCells">The tactical cells whose own kind is not water.</param>
    /// <param name="mountainCells">The land cells that pass the mountain test.</param>
    /// <param name="arcticCells">The land cells of the arctic kind.</param>
    /// <param name="urbanCells">The urban cells of the whole hex.</param>
    public static HexTraits Traits(int landCells, int mountainCells, int arcticCells, int urbanCells) =>
        new(
            landCells > 0 && mountainCells * 2 >= landCells,
            landCells > 0 && arcticCells * 2 >= landCells,
            urbanCells >= CityUrbanCells);

    /// <summary>Tells whether a hex, or a neighbor on the map, is water or coast.</summary>
    /// <remarks>
    /// <para>Purpose: A ship can only be built or hired where it can sail out. A cell that the lookup does not know counts as land.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Build"/> after the stored kinds of all hexes are known, and by tests.</para>
    /// <para>Expected outcome: True when the cell or one of its six neighbors has the kind water or coastal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The strategic cell.</param>
    /// <param name="kindOf">Gives the stored kind of a cell, or null for a cell that is not on the map.</param>
    public static bool HasSeaAccess(HexCell cell, Func<HexCell, TerrainKind?> kindOf) =>
        HexGrid.DiskCells(cell, 1).Any(other => kindOf(other) is TerrainKind.Water or TerrainKind.Coastal);
}
