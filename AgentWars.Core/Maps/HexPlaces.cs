using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Builds the place of each strategic hex from the strategic naming pack.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>terrainNamingCaption.ts</c> for strategic hexes: the first five states by scale rank when they cover every country and continent of the hex, else the countries grouped by continent, else the water bodies. Groups keep their first-seen order, rows with a scale rank come first, and equal ranks keep the pack's order.</para>
/// <para>When to use: By the loader for every map.</para>
/// <para>Expected outcome: A lookup from hex to place for every hex that has a caption.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HexPlaces
{
    /// <summary>The most states or countries that a caption lists before it escalates.</summary>
    private const int MaxListed = 5;
    /// <summary>The country name for a place that no record names.</summary>
    private const string UnknownCountry = "Unknown Country";
    /// <summary>The continent name for a place that no record names.</summary>
    private const string UnknownContinent = "Unknown Continent";

    /// <summary>Builds the lookup.</summary>
    /// <remarks>
    /// <para>Purpose: One place for each record that has a caption.</para>
    /// <para>When to use: By the loader.</para>
    /// <para>Expected outcome: The lookup.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a cell that is not valid.</para>
    /// </remarks>
    /// <param name="strategic">The strategic naming pack.</param>
    public static FrozenDictionary<HexCell, HexPlace> Build(NamingPackJson strategic)
    {
        var places = new Dictionary<HexCell, HexPlace>();
        foreach (NamingRecordJson record in strategic.Records)
        {
            HexPlace? place = Of(record);
            if (place is not null)
            {
                places[HexCell.ParseQuietly(record.H3Index) ?? throw new InvalidDataException($"strategic naming: '{record.H3Index}' is not a valid cell.")] = place;
            }
        }

        return places.ToFrozenDictionary();
    }

    /// <summary>Works out the place of one record.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>namingCaptionForStrategicRecord</c> and its continent list.</para>
    /// <para>When to use: By <see cref="Build"/>, and by tests.</para>
    /// <para>Expected outcome: The place, or null when the record has neither a caption nor a continent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The record.</param>
    internal static HexPlace? Of(NamingRecordJson record)
    {
        ImmutableArray<CaptionPart> caption = Preferred(record);
        if (caption.IsDefaultOrEmpty)
        {
            caption = Water(record.Water ?? []);
        }

        ImmutableArray<string> continents = [.. record.Countries
            .Select(country => string.IsNullOrWhiteSpace(country.Continent) ? country.Name.Trim() : country.Continent.Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.Ordinal)];
        return caption.IsDefaultOrEmpty && continents.IsEmpty ? null : new HexPlace(caption.IsDefault ? [] : caption, continents);
    }

    /// <summary>Gives the state or country caption.</summary>
    /// <remarks>
    /// <para>Purpose: States win when the first five cover every country and every continent.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The caption, or an empty array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The record.</param>
    private static ImmutableArray<CaptionPart> Preferred(NamingRecordJson record)
    {
        NamingStateJson[] states = [.. ByScaleRank(record.States, state => state.Scalerank).Take(MaxListed)];
        if (states.Length > 0 && StatesCoverCountries(states, record.Countries) && StatesCoverContinents(states, record.Countries))
        {
            return Grouped(states, state => string.IsNullOrEmpty(state.Country) ? UnknownCountry : state.Country,
                rows => !string.IsNullOrEmpty(rows[0].Country), rows => rows.Select(row => row.CountryCode).FirstOrDefault(code => code is not null),
                (parts, rows) => parts.Add(new CaptionPart(string.Join(", ", rows.Select(row => row.Name)), null)));
        }

        if (record.Countries.Length == 0)
        {
            return [];
        }

        return Grouped(ByScaleRank(record.Countries, country => country.Scalerank).ToArray(), country => country.Continent ?? UnknownContinent,
            _ => false, _ => null,
            (parts, rows) =>
            {
                for (int index = 0; index < rows.Count; index++)
                {
                    if (index > 0)
                    {
                        parts.Add(new CaptionPart(", ", null));
                    }

                    parts.Add(new CaptionPart(rows[index].Name, rows[index].CountryCode));
                }
            });
    }

    /// <summary>Groups rows and writes their heading and body.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>buildGroupedCaption</c>: groups in first-seen order, joined by a semicolon.</para>
    /// <para>When to use: By <see cref="Preferred"/>.</para>
    /// <para>Expected outcome: The caption parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="rows">The sorted rows.</param>
    /// <param name="key">The group of a row.</param>
    /// <param name="isCountry">Whether the group's heading is a country, from its rows.</param>
    /// <param name="flag">The flag code of the heading, from its rows.</param>
    /// <param name="body">Writes the group's rows.</param>
    private static ImmutableArray<CaptionPart> Grouped<T>(T[] rows, Func<T, string> key, Func<List<T>, bool> isCountry, Func<List<T>, string?> flag, Action<ImmutableArray<CaptionPart>.Builder, List<T>> body)
    {
        var groups = new List<(string Key, List<T> Rows)>();
        foreach (T row in rows)
        {
            string name = key(row);
            int at = groups.FindIndex(group => string.Equals(group.Key, name, StringComparison.Ordinal));
            if (at < 0)
            {
                groups.Add((name, [row]));
            }
            else
            {
                groups[at].Rows.Add(row);
            }
        }

        ImmutableArray<CaptionPart>.Builder parts = ImmutableArray.CreateBuilder<CaptionPart>();
        for (int index = 0; index < groups.Count; index++)
        {
            if (index > 0)
            {
                parts.Add(new CaptionPart("; ", null));
            }

            (string name, List<T> list) = groups[index];
            parts.Add(new CaptionPart($"{name}: ", isCountry(list) ? flag(list) : null, true));
            body(parts, list);
        }

        return parts.ToImmutable();
    }

    /// <summary>Gives the water caption.</summary>
    /// <remarks>
    /// <para>Purpose: Names by scale rank from the highest down, a missing rank first, and alphabetically within a rank.</para>
    /// <para>When to use: When a hex has no state or country caption.</para>
    /// <para>Expected outcome: One plain run, or an empty array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="water">The water rows.</param>
    private static ImmutableArray<CaptionPart> Water(ImmutableArray<NamingWaterJson> water)
    {
        if (water.IsDefaultOrEmpty)
        {
            return [];
        }

        string text = string.Join(", ", water
            .GroupBy(row => row.Scalerank)
            .OrderByDescending(group => group.Key ?? double.PositiveInfinity)
            .Select(group => string.Join(", ", group.Select(row => row.Name).OrderBy(name => name, StringComparer.InvariantCultureIgnoreCase).ThenBy(name => name, StringComparer.Ordinal))));
        return [new CaptionPart(text, null)];
    }

    /// <summary>Sorts rows by scale rank, a missing rank last, keeping the pack's order for ties.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>sortRowsByScalerankAscending</c>.</para>
    /// <para>When to use: By <see cref="Preferred"/>.</para>
    /// <para>Expected outcome: A stable ordering.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="rows">The rows.</param>
    /// <param name="rank">The scale rank of a row.</param>
    private static IEnumerable<T> ByScaleRank<T>(IEnumerable<T> rows, Func<T, double?> rank) => rows.OrderBy(row => rank(row) ?? double.MaxValue);

    /// <summary>Tells whether the listed states cover every country.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>statesCoverAllCountries</c>.</para>
    /// <para>When to use: By <see cref="Preferred"/>.</para>
    /// <para>Expected outcome: True when there are no countries or each has a state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="states">The listed states.</param>
    /// <param name="countries">The hex's countries.</param>
    private static bool StatesCoverCountries(NamingStateJson[] states, ImmutableArray<NamingCountryJson> countries)
    {
        HashSet<string> covered = [.. states.Select(state => string.IsNullOrEmpty(state.Country) ? UnknownCountry : state.Country)];
        return countries.All(country => covered.Contains(country.Name));
    }

    /// <summary>Tells whether the listed states cover every continent.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>statesCoverAllContinents</c>.</para>
    /// <para>When to use: By <see cref="Preferred"/>.</para>
    /// <para>Expected outcome: True when there are no countries or each continent has a covered country.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="states">The listed states.</param>
    /// <param name="countries">The hex's countries.</param>
    private static bool StatesCoverContinents(NamingStateJson[] states, ImmutableArray<NamingCountryJson> countries)
    {
        HashSet<string> covered = [.. states.Select(state => string.IsNullOrEmpty(state.Country) ? UnknownCountry : state.Country)];
        HashSet<string> all = [.. countries.Select(country => country.Continent ?? UnknownContinent)];
        HashSet<string> reached = [.. countries.Where(country => covered.Contains(country.Name)).Select(country => country.Continent ?? UnknownContinent)];
        return all.All(reached.Contains);
    }
}
