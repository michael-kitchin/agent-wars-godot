using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Battles;

/// <summary>Names the country or origin area of each cell of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalCountryNamesForCells</c>. A regional map names a cell by its origin area, and the global map names it by its birth country. Units formed in a cell take its name, and a battle's briefing shows it.</para>
/// <para>When to use: When a battle starts.</para>
/// <para>Expected outcome: The names of the cells that have one, in the order of the cells given.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleCountries
{
    /// <summary>Names the cells that have a country or an area.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the map's origin areas on a regional map and its birth countries on the global map.</para>
    /// <para>When to use: With the cells of a battle's area.</para>
    /// <para>Expected outcome: An entry for each cell with a name, holding the area's id on a regional map and the country's name on the global map. Empty when no cell has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="cells">The cells, in the order of the area.</param>
    public static ImmutableArray<(HexCell Cell, string Name)> NamesFor(GameMap map, IEnumerable<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(cells);
        GameLog.Trace("Naming the cells of a battle on {0}", map.Profile.Id);
        ImmutableArray<(HexCell Cell, string Name)>.Builder names = ImmutableArray.CreateBuilder<(HexCell Cell, string Name)>();
        foreach (HexCell cell in cells)
        {
            string? name = map.Profile.IsGlobal ? map.BirthCountries.GetValueOrDefault(cell)?.Name : map.OriginAreas.GetValueOrDefault(cell)?.Id;
            if (!string.IsNullOrEmpty(name))
            {
                names.Add((cell, name));
            }
        }

        return names.ToImmutable();
    }
}
