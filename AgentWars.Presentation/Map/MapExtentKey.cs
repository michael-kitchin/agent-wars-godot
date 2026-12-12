using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Map;

/// <summary>Names a loaded map footprint cheaply, so the camera refits only when the footprint changes.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>loadedMapExtentKey</c> string, as a value: the map ID, the cell count, and the first and last cell. The two cells are null for an empty list.</para>
/// <para>When to use: Build one with <see cref="For"/> each time a footprint loads, and ask <see cref="ShouldApply"/> whether to fit again.</para>
/// <para>Expected outcome: Two keys are equal when the map, the count and the end cells are equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapId">The ID of the map.</param>
/// <param name="CellCount">The number of cells in the footprint.</param>
/// <param name="FirstCell">The first cell, or null for an empty footprint.</param>
/// <param name="LastCell">The last cell, or null for an empty footprint.</param>
public readonly record struct MapExtentKey(string MapId, int CellCount, HexCell? FirstCell, HexCell? LastCell)
{
    /// <summary>Builds the key of a footprint.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>loadedMapExtentKey</c>.</para>
    /// <para>When to use: When a map footprint loads.</para>
    /// <para>Expected outcome: A key with null end cells for an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The ID of the map.</param>
    /// <param name="cells">The footprint cells, in order.</param>
    public static MapExtentKey For(string mapId, ImmutableArray<HexCell> cells) =>
        cells.IsDefaultOrEmpty
            ? new MapExtentKey(mapId, 0, null, null)
            : new MapExtentKey(mapId, cells.Length, cells[0], cells[^1]);

    /// <summary>Tells whether the camera should fit to the new footprint.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>shouldApplyLoadedMapExtent</c>. A matching footprint is skipped unless a new match asks to fit again.</para>
    /// <para>When to use: After a footprint loads.</para>
    /// <para>Expected outcome: True on a refit, when nothing was applied yet, or when the key differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="applied">The key that was applied last, or null for none.</param>
    /// <param name="next">The key of the footprint that just loaded.</param>
    /// <param name="isRefit">Whether a new match forces a fit.</param>
    public static bool ShouldApply(MapExtentKey? applied, MapExtentKey next, bool isRefit) =>
        isRefit || applied != next;
}
