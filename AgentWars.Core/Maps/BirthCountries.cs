using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Picks the birth country of each tactical cell from the naming packs.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's rules: the first city that has a country, else the first country, else the country of the first state. A country that has a code takes the name that its code has most often in the strategic naming pack.</para>
/// <para>When to use: By the loader for every map.</para>
/// <para>Expected outcome: A lookup from cell to birth country, with one shared object for each name and code.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BirthCountries
{
    /// <summary>Builds the lookup for every tactical cell that has a country.</summary>
    /// <remarks>
    /// <para>Purpose: Picks a country for each record, replaces its name with the canonical one, and shares equal countries because the global map has 288,122 cells.</para>
    /// <para>When to use: By the loader.</para>
    /// <para>Expected outcome: The lookup.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A cell in the pack is not valid.</exception>
    /// <param name="strategic">The strategic naming pack.</param>
    /// <param name="tactical">The tactical naming pack.</param>
    public static FrozenDictionary<HexCell, BirthCountry> Build(NamingPackJson strategic, NamingPackJson tactical)
    {
        Dictionary<string, string> canonical = CanonicalNamesByCode(strategic);
        var shared = new Dictionary<(string Name, string? Code), BirthCountry>();
        var byCell = new Dictionary<HexCell, BirthCountry>();
        foreach (NamingRecordJson record in tactical.Records)
        {
            BirthCountry? picked = Pick(record, canonical);
            if (picked is null)
            {
                continue;
            }

            if (!shared.TryGetValue((picked.Name, picked.Code), out BirthCountry? interned))
            {
                shared[(picked.Name, picked.Code)] = interned = picked;
            }

            byCell[HexCell.ParseQuietly(record.H3Index) ?? throw new InvalidDataException($"tactical naming: '{record.H3Index}' is not a valid cell.")] = interned;
        }

        return byCell.ToFrozenDictionary();
    }

    /// <summary>Picks the birth country of one record.</summary>
    /// <remarks>
    /// <para>Purpose: Tries cities, then countries, then states, and applies the canonical name.</para>
    /// <para>When to use: By <see cref="Build"/> and by tests.</para>
    /// <para>Expected outcome: The country, or null when the record has no rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The tactical naming record.</param>
    /// <param name="canonical">The canonical name of each country code.</param>
    internal static BirthCountry? Pick(NamingRecordJson record, IReadOnlyDictionary<string, string> canonical)
    {
        BirthCountry? picked = PickFromRows(record);
        return picked is null ? null : new BirthCountry(picked.Code is not null && canonical.TryGetValue(picked.Code, out string? name) ? name : picked.Name, picked.Code);
    }

    /// <summary>Gives the name that each country code has most often.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the names of the countries rows of the strategic pack. A tie goes to the ordinal-first name.</para>
    /// <para>When to use: By <see cref="Build"/> and by tests.</para>
    /// <para>Expected outcome: A lookup from code to name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strategic">The strategic naming pack.</param>
    internal static Dictionary<string, string> CanonicalNamesByCode(NamingPackJson strategic) =>
        strategic.Records
            .SelectMany(record => record.Countries)
            .SelectMany(country => country.CountryCode is { } code ? new[] { (Code: code, country.Name) } : [])
            .GroupBy(country => country.Code, country => country.Name, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.GroupBy(name => name, StringComparer.Ordinal)
                    .OrderByDescending(names => names.Count())
                    .ThenBy(names => names.Key, StringComparer.Ordinal)
                    .First().Key,
                StringComparer.Ordinal);

    /// <summary>Picks a country from the rows of a record before the canonical name is applied.</summary>
    /// <remarks>
    /// <para>Purpose: The first city with a country by population, scalerank and name, then the first country, then the first state.</para>
    /// <para>When to use: By <see cref="Pick"/>.</para>
    /// <para>Expected outcome: The country, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The tactical naming record.</param>
    private static BirthCountry? PickFromRows(NamingRecordJson record)
    {
        NamingCityJson? city = (record.Cities ?? [])
            .Where(candidate => !string.IsNullOrEmpty(candidate.Country))
            .OrderByDescending(candidate => candidate.Population ?? 0)
            .ThenBy(candidate => candidate.Scalerank ?? double.MaxValue)
            .ThenBy(candidate => candidate.Name, StringComparer.Ordinal)
            .FirstOrDefault();
        if (city?.Country is not null)
        {
            return new BirthCountry(city.Country, city.CountryCode);
        }

        NamingCountryJson? country = PickCountry(record);
        if (country is not null)
        {
            return new BirthCountry(country.Name, country.CountryCode);
        }

        NamingStateJson? state = record.States
            .OrderBy(candidate => candidate.Scalerank ?? double.MaxValue)
            .ThenBy(candidate => candidate.Name, StringComparer.Ordinal)
            .FirstOrDefault();
        return state?.Country is null ? null : new BirthCountry(state.Country, state.CountryCode);
    }

    /// <summary>Picks the country row that most of the cell's states belong to.</summary>
    /// <remarks>
    /// <para>Purpose: With one country or none that country is taken. Otherwise rows are ordered by the number of the cell's states that have the row's code (most first, and no code counts 0), then scalerank (null last), then name.</para>
    /// <para>When to use: By <see cref="PickFromRows"/>.</para>
    /// <para>Expected outcome: The country row, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The tactical naming record.</param>
    private static NamingCountryJson? PickCountry(NamingRecordJson record)
    {
        if (record.Countries.Length <= 1)
        {
            return record.Countries.IsDefaultOrEmpty ? null : record.Countries[0];
        }

        ImmutableDictionary<string, int> statesByCode = record.States
            .Select(state => state.CountryCode)
            .OfType<string>()
            .GroupBy(code => code, StringComparer.Ordinal)
            .ToImmutableDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        return record.Countries
            .OrderByDescending(row => string.IsNullOrEmpty(row.CountryCode) ? 0 : statesByCode.GetValueOrDefault(row.CountryCode))
            .ThenBy(row => row.Scalerank ?? double.MaxValue)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .First();
    }
}
