using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Geometry;

/// <summary>The two H3 resolutions that one map uses.</summary>
/// <remarks>
/// <para>Purpose: Replaces the reference's process-wide active map. Code that needs the resolutions takes this value as a parameter, because the host, a client and parallel tests can share one process. Do not add a static current map.</para>
/// <para>When to use: Pass the map's value to any code that goes between strategic and tactical cells. <see cref="Global"/> is the global map. Regional maps use 2 and 5 or 3 and 6.</para>
/// <para>Expected outcome: A value that compares by its two numbers. A tactical cell is always three resolutions below its strategic parent on the maps so far, so a strategic hexagon has 343 tactical children.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Strategic">The resolution of the strategic map.</param>
/// <param name="Tactical">The resolution of a tactical battle.</param>
public sealed record MapResolutions(int Strategic, int Tactical)
{
    /// <summary>The global map's resolutions, 1 and 4.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>GLOBAL_STRATEGIC_H3_RESOLUTION</c> and <c>GLOBAL_TACTICAL_H3_RESOLUTION</c>, which names the frozen file prefixes <c>terrain_res1_</c> and <c>terrain_res4_</c>.</para>
    /// <para>When to use: For the global map, fixtures and the global terrain files.</para>
    /// <para>Expected outcome: Strategic 1 and tactical 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapResolutions Global { get; } = new(1, 4);

    /// <summary>Finds the strategic cell above a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>strategicParentOf</c>.</para>
    /// <para>When to use: When rolling a tactical cell up to the strategic grid.</para>
    /// <para>Expected outcome: The parent at the strategic resolution.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <exception cref="ArgumentOutOfRangeException">The cell is coarser than the strategic resolution.</exception>
    public HexCell StrategicParentOf(HexCell cell)
    {
        GameLog.Trace("Strategic parent of {0}", cell);
        return HexGrid.ParentCell(cell, Strategic);
    }

    /// <summary>Finds the strategic cell above a cell without logging.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the map loader roll up hundreds of thousands of cells without one log line each. Same answer as <see cref="StrategicParentOf"/>.</para>
    /// <para>When to use: Only from loops in map loading.</para>
    /// <para>Expected outcome: The parent at the strategic resolution.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <exception cref="ArgumentOutOfRangeException">The cell is coarser than the strategic resolution.</exception>
    internal HexCell StrategicParentCell(HexCell cell) => HexGrid.ParentCell(cell, Strategic);

    /// <summary>Lists the tactical cells under a strategic cell.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>tacticalChildrenOf</c>.</para>
    /// <para>When to use: When expanding one strategic hex into its tactical children.</para>
    /// <para>Expected outcome: The children at the tactical resolution, 343 of them for a hexagon three levels down.</para>
    /// </remarks>
    /// <param name="cell">The strategic cell.</param>
    /// <exception cref="ArgumentOutOfRangeException">The cell is finer than the tactical resolution.</exception>
    public ImmutableArray<HexCell> TacticalChildrenOf(HexCell cell)
    {
        GameLog.Trace("Tactical children of {0}", cell);
        return HexGrid.Children(cell, Tactical);
    }

    /// <summary>Tells whether a cell is on the strategic grid.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>isStrategicCell</c>.</para>
    /// <para>When to use: In order and envelope checks.</para>
    /// <para>Expected outcome: True when the cell's resolution equals the strategic one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public bool IsStrategicCell(HexCell cell)
    {
        GameLog.Trace("Is {0} strategic", cell);
        return cell.Resolution == Strategic;
    }

    /// <summary>Tells whether a cell is on the tactical grid.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>isTacticalCell</c>.</para>
    /// <para>When to use: In battle march, hover and snapshot checks.</para>
    /// <para>Expected outcome: True when the cell's resolution equals the tactical one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public bool IsTacticalCell(HexCell cell)
    {
        GameLog.Trace("Is {0} tactical", cell);
        return cell.Resolution == Tactical;
    }

    /// <summary>Finds the strategic cell at a point.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>strategicCellAt</c>.</para>
    /// <para>When to use: For map clicks and loaders.</para>
    /// <para>Expected outcome: The cell at the strategic resolution.</para>
    /// </remarks>
    /// <param name="point">The point, in degrees.</param>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate is not finite.</exception>
    public HexCell StrategicCellAt(LatLng point)
    {
        GameLog.Trace("Strategic cell at {0}, {1}", point.Latitude, point.Longitude);
        return HexGrid.CellAt(point, Strategic);
    }

    /// <summary>Finds the tactical cell at a point.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>tacticalCellAt</c>.</para>
    /// <para>When to use: For battle clicks and overlays.</para>
    /// <para>Expected outcome: The cell at the tactical resolution.</para>
    /// </remarks>
    /// <param name="point">The point, in degrees.</param>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate is not finite.</exception>
    public HexCell TacticalCellAt(LatLng point)
    {
        GameLog.Trace("Tactical cell at {0}, {1}", point.Latitude, point.Longitude);
        return HexGrid.CellAt(point, Tactical);
    }

    /// <summary>Lists every strategic cell of the globe, in sorted order.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>getOrderedHexList</c> without a loaded footprint, which belongs to the map loader. Snapshots, prompts and seeding walk one stable list.</para>
    /// <para>When to use: When the whole globe is the map. A regional map lists its own footprint instead.</para>
    /// <para>Expected outcome: Every resolution 0 cell's children at the strategic resolution, 842 cells at resolution 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> AllStrategicCells()
    {
        GameLog.Trace("All strategic cells at resolution {0}", Strategic);
        List<HexCell> cells = [.. HexGrid.ResolutionZeroCells().SelectMany(cell => HexGrid.Children(cell, Strategic))];
        cells.Sort();
        return [.. cells];
    }
}
