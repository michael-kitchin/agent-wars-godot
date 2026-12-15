using System.Collections.Frozen;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Picks the name that each tactical cell shows for its cities.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>reduceTacticalCityOverlayLabelsByH3</c>. Of the cities of a cell whose scalerank is from 0 to the map's city label limit, those with the best rank win. Tied winners are joined with " / ", the larger population first, then by name.</para>
/// <para>When to use: By <see cref="GameMapLoader"/>, once for each map, while the tactical naming pack is open.</para>
/// <para>Expected outcome: A lookup from a tactical cell to its text, with no entry for a cell that has no eligible city.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for a cell that is not valid.</para>
/// </remarks>
internal static class CityNames
{
    /// <summary>Reduces the cities of a naming pack.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the text for every cell that has an eligible city.</para>
    /// <para>When to use: At load.</para>
    /// <para>Expected outcome: One entry for each such cell. Names are compared by ordinal order, where the reference's <c>localeCompare</c> follows the locale.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a cell that is not valid.</para>
    /// </remarks>
    /// <param name="tactical">The tactical naming pack.</param>
    /// <param name="maxScalerank">The map's city label limit.</param>
    public static FrozenDictionary<HexCell, string> Build(NamingPackJson tactical, int maxScalerank)
    {
        Dictionary<HexCell, string> names = [];
        foreach (NamingRecordJson record in tactical.Records)
        {
            NamingCityJson[] eligible = [.. (record.Cities ?? []).Where(city => city.Scalerank is >= 0 && city.Scalerank <= maxScalerank)];
            if (eligible.Length == 0)
            {
                continue;
            }

            double best = eligible.Min(city => city.Scalerank!.Value);
            string label = string.Join(
                " / ",
                eligible
                    .Where(city => city.Scalerank == best)
                    .OrderByDescending(city => city.Population.HasValue)
                    .ThenByDescending(city => city.Population ?? 0.0)
                    .ThenBy(city => city.Name, StringComparer.Ordinal)
                    .Select(city => city.Name));
            if (label.Length > 0)
            {
                names[HexCell.ParseQuietly(record.H3Index) ?? throw new InvalidDataException($"tactical naming: '{record.H3Index}' is not a valid cell.")] = label;
            }
        }

        return names.ToFrozenDictionary();
    }
}
