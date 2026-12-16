using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles;

/// <summary>Finds the tactical cells whose terrain differs from their strategic hex.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>terrainTacticalOverrideRows.ts</c>. The reference keeps a row only for a cell whose kind differs from its hex's stored kind or that is urban, so an open-water cell under a coastal hex stays water. The port keeps every cell in the map, and this type finds the cells that the reference would have a row for.</para>
/// <para>When to use: When a battle's cell terrain is read, and by tests of the map packs.</para>
/// <para>Expected outcome: The rows, in the order of the cells given.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> from <see cref="Build"/> for a cell whose hex is not in the stored kinds.</para>
/// </remarks>
public static class TerrainOverrides
{
    /// <summary>Finds the rows for a list of classified cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildTacticalOverrideRows</c>.</para>
    /// <para>When to use: With the cells of one map or one battle and the stored kind of each hex.</para>
    /// <para>Expected outcome: A row for each cell that is urban or whose kind differs from its hex's stored kind.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> with the reference's sentence when a cell's hex is missing.</para>
    /// </remarks>
    /// <param name="cells">The classified cells.</param>
    /// <param name="storedParentKinds">The stored terrain kind of each strategic hex.</param>
    public static ImmutableArray<TacticalOverrideRow> Build(IEnumerable<ClassifiedCell> cells, IReadOnlyDictionary<HexCell, TerrainKind> storedParentKinds)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(storedParentKinds);
        GameLog.Debug("Finding the tactical terrain overrides of {0} hexes' cells", storedParentKinds.Count);
        ImmutableArray<TacticalOverrideRow>.Builder rows = ImmutableArray.CreateBuilder<TacticalOverrideRow>();
        foreach (ClassifiedCell cell in cells)
        {
            if (!storedParentKinds.TryGetValue(cell.Parent, out TerrainKind parentKind))
            {
                throw new InvalidDataException($"terrain metadata: res4 child {cell.Cell} parent {cell.Parent} missing from res1 map");
            }

            if (cell.Kind != parentKind || cell.IsUrban)
            {
                rows.Add(new TacticalOverrideRow(cell.Cell, cell.Kind, cell.IsUrban));
            }
        }

        return rows.ToImmutable();
    }

    /// <summary>Finds the rows of some cells of a loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the classified cells and the stored kinds from the map, so that a battle gets the rows the reference's database would hold for its cells.</para>
    /// <para>When to use: When a battle starts.</para>
    /// <para>Expected outcome: Rows for the cells that have a record in the map and whose hex is on the map. Other cells have no row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="cells">The tactical cells to look at.</param>
    public static ImmutableArray<TacticalOverrideRow> ForCells(GameMap map, IEnumerable<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(cells);
        GameLog.Trace("Reading the tactical terrain overrides on {0}", map.Profile.Id);
        MapResolutions resolutions = map.Profile.Resolutions;
        Dictionary<HexCell, TerrainKind> stored = [];
        List<ClassifiedCell> classified = [];
        foreach (HexCell cell in cells)
        {
            HexCell parent = resolutions.StrategicParentCell(cell);
            if (!map.TacticalCells.TryGetValue(cell, out TacticalCell found) || !map.Hexes.TryGetValue(parent, out StrategicHex? hex))
            {
                continue;
            }

            stored[parent] = hex.Terrain;
            classified.Add(new ClassifiedCell(cell, parent, found.Terrain, found.IsUrban));
        }

        return Build(classified, stored);
    }
}
