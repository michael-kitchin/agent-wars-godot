using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Builds the home regions of a map.</summary>
/// <remarks>
/// <para>Purpose: A region has one home for each side group. The global map has one for each region name in its naming pack, and its homes may overlap.</para>
/// <para>When to use: By the loader.</para>
/// <para>Expected outcome: The homes, each with sorted hexes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HomeRegions
{
    /// <summary>Builds the homes of a region.</summary>
    /// <remarks>
    /// <para>Purpose: Makes one home for each side group in manifest order, holding the group's member land hexes sorted.</para>
    /// <para>When to use: By the loader for a regional map.</para>
    /// <para>Expected outcome: One home for each side group.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A side group has no member land hexes.</exception>
    /// <param name="manifest">The checked manifest.</param>
    public static ImmutableArray<HomeRegion> ForRegion(RegionManifest manifest) =>
    [
        .. manifest.SideGroups.Select(group =>
        {
            ImmutableArray<HexCell> hexes =
            [
                .. manifest.Hexes
                    .Where(hex => hex.Role == HexRole.MemberLand && string.Equals(hex.SideGroupId, group.Id, StringComparison.Ordinal))
                    .Select(hex => hex.Cell)
                    .Order(),
            ];
            return hexes.IsEmpty
                ? throw new InvalidDataException($"{manifest.Id}: side group {group.Id} has no member land hexes.")
                : new HomeRegion(group.Id, group.DisplayName, hexes);
        }),
    ];

    /// <summary>Builds the homes of the global map.</summary>
    /// <remarks>
    /// <para>Purpose: A hex belongs to the trimmed, non-blank region of each of its countries. The name is both ID and display name, and the homes are in ordinal order. A sea or Antarctic region counts like any other.</para>
    /// <para>When to use: By the loader for the global map.</para>
    /// <para>Expected outcome: One home for each region name.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A cell is not valid.</exception>
    /// <param name="naming">The strategic naming pack.</param>
    public static ImmutableArray<HomeRegion> ForGlobal(NamingPackJson naming)
    {
        var byName = new Dictionary<string, SortedSet<HexCell>>(StringComparer.Ordinal);
        foreach (NamingRecordJson record in naming.Records)
        {
            HexCell cell = HexCell.ParseQuietly(record.H3Index) ?? throw new InvalidDataException($"global naming: invalid cell '{record.H3Index}'.");
            foreach (string region in record.Countries.Select(country => country.Region?.Trim()).Where(region => !string.IsNullOrEmpty(region)).OfType<string>())
            {
                if (!byName.TryGetValue(region, out SortedSet<HexCell>? cells))
                {
                    byName[region] = cells = [];
                }

                cells.Add(cell);
            }
        }

        return [.. byName.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => new HomeRegion(pair.Key, pair.Key, [.. pair.Value]))];
    }
}
