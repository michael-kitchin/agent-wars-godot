using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests the place captions of strategic hexes.</summary>
/// <remarks>
/// <para>Purpose: Ports the strategic cases of the reference's <c>terrainNamingCaption.test.ts</c>, and checks the real packs.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HexPlacesTests
{
    /// <summary>Makes a naming record of a state.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test to the one line that matters.</para>
    /// <para>When to use: By the tests here.</para>
    /// <para>Expected outcome: A state of the given country, rank and optional code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The state's name.</param>
    /// <param name="country">The name of the country it lies in.</param>
    /// <param name="rank">The state's rank.</param>
    /// <param name="code">The state's code, or none.</param>
    private static NamingStateJson State(string name, string country, double rank, string? code = null) => new(name, country, rank, code);

    /// <summary>Makes a naming record of a country.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test to the one line that matters.</para>
    /// <para>When to use: By the tests here.</para>
    /// <para>Expected outcome: A country on the given continent with the given rank and optional code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The country's name.</param>
    /// <param name="continent">The continent it lies on.</param>
    /// <param name="rank">The country's rank.</param>
    /// <param name="code">The country's code, or none.</param>
    private static NamingCountryJson Country(string name, string continent, double rank, string? code = null) => new(name, "R", 1, rank, code, continent);

    /// <summary>Makes the naming record of one strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gathers the states, countries and waters of a hex in one fixed cell.</para>
    /// <para>When to use: By the tests here.</para>
    /// <para>Expected outcome: A record that holds only the given lists, the missing ones empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="states">The states the hex touches.</param>
    /// <param name="countries">The countries the hex touches.</param>
    /// <param name="water">The waters the hex touches.</param>
    private static NamingRecordJson Strategic(NamingStateJson[]? states = null, NamingCountryJson[]? countries = null, NamingWaterJson[]? water = null) =>
        new("81003ffffffffff", [.. countries ?? []], [.. states ?? []], null, [.. water ?? []]);

    /// <summary>Reads the caption text that the place of a record gets.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what a player would read in the tip.</para>
    /// <para>When to use: By the tests here.</para>
    /// <para>Expected outcome: The caption text, or null when the record yields no place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The naming record.</param>
    private static string? Caption(NamingRecordJson record) => HexPlaces.Of(record)?.CaptionText;

    /// <summary>States that do not cover every country escalate to the countries.</summary>
    /// <remarks>
    /// <para>Purpose: The coverage rule, and too many states.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StateCoverageAndEscalation()
    {
        NamingCountryJson[] two = [Country("Country A", "X", 1), Country("Country B", "X", 1)];
        Assert.Equal("X: Xland", Caption(Strategic([State("Alpha", "X", 2), State("Beta", "X", 2), State("Gamma", "X", 3)], [Country("Xland", "X", 7)])));
        Assert.Equal("X: Country A, Country B", Caption(Strategic(countries: [Country("Country A", "X", 2), Country("Country B", "X", 5)])));
        NamingStateJson[] many = [.. Enumerable.Range(1, 6).Select(index => State($"State {index}", "C", 2))];
        Assert.Equal("X: Country A, Country B", Caption(Strategic(many, two)));
        Assert.Equal("X: Country A, Country B", Caption(Strategic([State("State A", "Country A", 2)], two)));
    }

    /// <summary>The five best states win when they cover, grouped by country.</summary>
    /// <remarks>
    /// <para>Purpose: Sorting by scale rank and grouping in first-seen order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's text, with the country's flag on its heading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TopFiveStatesWhenTheyCover()
    {
        NamingRecordJson record = Strategic(
            [State("State 4", "Country B", 4, "BB"), State("State 2", "Country A", 2, "AA"), State("State 3", "Country B", 3, "BB"), State("State 1", "Country A", 1, "AA"), State("State 5", "Country A", 5, "AA"), State("State 6", "Country A", 6, "AA")],
            [Country("Country A", "North America", 1), Country("Country B", "Europe", 1)]);
        HexPlace place = HexPlaces.Of(record)!;
        Assert.Equal("Country A: State 1, State 2, State 5; Country B: State 3, State 4", place.CaptionText);
        Assert.Equal(new CaptionPart("Country A: ", "AA", true), place.Caption[0]);
        Assert.Equal(["North America", "Europe"], place.Continents);
    }

    /// <summary>Countries list with their flags, and the continent is the heading.</summary>
    /// <remarks>
    /// <para>Purpose: A country without a continent falls under Unknown Continent.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Flags on the items, none on the heading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CountriesCarryFlags()
    {
        HexPlace place = HexPlaces.Of(Strategic(countries: [Country("Narnia", "Fiction", 2, "NA"), new NamingCountryJson("Nowhere", null, 1, 3)]))!;
        Assert.Equal("Fiction: Narnia; Unknown Continent: Nowhere", place.CaptionText);
        Assert.Equal(new CaptionPart("Narnia", "NA"), place.Caption[1]);
        Assert.Null(place.Caption[0].FlagCode);
        Assert.Equal(["Fiction", "Nowhere"], place.Continents);
    }

    /// <summary>Water gives the caption when nothing else does.</summary>
    /// <remarks>
    /// <para>Purpose: The highest rank is last, a missing rank first, and names sort alphabetically within a rank.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's texts, and no place for an empty record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WaterCaptions()
    {
        Assert.Null(HexPlaces.Of(Strategic()));
        Assert.Equal("Small Pond, Tiny Lake, North Pacific Ocean", Caption(Strategic(water: [new("North Pacific Ocean", "ocean", 0), new("Tiny Lake", "lake", 8), new("Small Pond", "lake", 8)])));
        Assert.Equal("Unranked, Named Ocean", Caption(Strategic(water: [new("Named Ocean", "ocean", 0), new("Unranked", "lake", null)])));
    }

    /// <summary>The loaded packs name every hex that has a country.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the loader's wiring on the real data.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every hex with a majority country has a caption, and nearly every one a continent, on both maps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LoadedMapsNameTheirLand()
    {
        foreach (string mapId in new[] { "global", "western_europe" })
        {
            GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);
            Assert.NotEmpty(map.Places);
            Assert.All(map.Places.Keys, cell => Assert.True(map.Hexes.ContainsKey(cell)));
            HexCell[] land = [.. ElectronOriginMaps.CountryHexes(map)];
            Assert.NotEmpty(land);
            Assert.All(land, cell =>
            {
                Assert.True(map.Places.TryGetValue(cell, out HexPlace? place), $"{mapId} {cell}");
                Assert.False(place!.Caption.IsDefaultOrEmpty, $"{mapId} {cell} caption");
            });
            // A few coastal hexes have a country only in the tactical pack, so only the caption (a water name) is certain there.
            int withContinent = land.Count(cell => !map.Places[cell].Continents.IsEmpty);
            Assert.True(withContinent >= land.Length * 98 / 100, $"{mapId}: {withContinent} of {land.Length} hexes have a continent");
        }
    }
}
