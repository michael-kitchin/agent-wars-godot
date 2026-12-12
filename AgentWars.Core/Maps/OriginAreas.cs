using System.Collections.Frozen;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Joins the origin units pack with the manifest's origin areas.</summary>
/// <remarks>
/// <para>Purpose: A cell's origin ID becomes its area. An ID that the manifest does not list becomes an area with that ID as its name and no codes. Not every cell has one.</para>
/// <para>When to use: By the loader for a region.</para>
/// <para>Expected outcome: A lookup from tactical cell to area.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OriginAreas
{
    /// <summary>Builds the lookup.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each record's origin ID and finds its area in the catalog.</para>
    /// <para>When to use: By the loader.</para>
    /// <para>Expected outcome: The lookup, which is empty for the global map.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A cell in the pack is not valid.</exception>
    /// <param name="pack">The origin units pack, or null on the global map.</param>
    /// <param name="catalog">The manifest's origin areas.</param>
    public static FrozenDictionary<HexCell, OriginArea> Build(OriginUnitsPackJson? pack, IReadOnlyList<OriginArea> catalog)
    {
        if (pack is null)
        {
            return FrozenDictionary<HexCell, OriginArea>.Empty;
        }

        Dictionary<string, OriginArea> areas = [];
        foreach (OriginArea area in catalog)
        {
            areas[area.Id] = area;
        }

        var byCell = new Dictionary<HexCell, OriginArea>();
        foreach (OriginUnitRecordJson record in pack.Records)
        {
            if (!areas.TryGetValue(record.OriginId, out OriginArea? area))
            {
                areas[record.OriginId] = area = new OriginArea(record.OriginId, record.OriginId, null, null);
            }

            byCell[HexCell.ParseQuietly(record.H3Index) ?? throw new InvalidDataException($"origin units: '{record.H3Index}' is not a valid cell.")] = area;
        }

        return byCell.ToFrozenDictionary();
    }
}
