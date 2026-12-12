using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests the birth country rules.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tactical birth country tests, and checks the packs of two real maps.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BirthCountriesTests
{
    /// <summary>No canonical names.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test pick a country without renaming.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: An empty lookup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, string> NoNames = [];

    /// <summary>Makes a tactical naming record.</summary>
    /// <remarks>
    /// <para>Purpose: Fills in the rows that a test gives.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static NamingRecordJson Record(string cell, NamingCityJson[]? cities = null, NamingStateJson[]? states = null, NamingCountryJson[]? countries = null) =>
        new(cell, [.. countries ?? []], [.. states ?? []], [.. cities ?? []]);

    /// <summary>Makes a city row.</summary>
    /// <remarks>
    /// <para>Purpose: Fills in the fields that matter to the rules.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A city row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static NamingCityJson City(string name, string country, string code, double population) => new(name, country, population, 1, code);

    /// <summary>Makes a country row.</summary>
    /// <remarks>
    /// <para>Purpose: Fills in the fields that matter to the rules.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A country row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static NamingCountryJson Country(string name, string code, double scalerank) => new(name, "R", 1, scalerank, code);

    /// <summary>Makes a state row.</summary>
    /// <remarks>
    /// <para>Purpose: Fills in the fields that matter to the rules.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A state row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static NamingStateJson State(string name, string country, string code) => new(name, country, 2, code);

    /// <summary>Makes a strategic record with country rows.</summary>
    /// <remarks>
    /// <para>Purpose: The canonical name tests count these.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static NamingRecordJson Strategic(string cell, params NamingCountryJson[] countries) => new(cell, [.. countries], []);

    /// <summary>The largest city decides the birth country.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first reference case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: France.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLargestCityDecides()
    {
        NamingRecordJson record = Record("8400001ffffffff", cities: [City("Strasbourg", "France", "FR", 280_000), City("Kehl", "Germany", "DE", 36_000)],
            countries: [Country("France", "FR", 0), Country("Germany", "DE", 0)]);

        Assert.Equal(new BirthCountry("France", "FR"), BirthCountries.Pick(record, NoNames));
    }

    /// <summary>A border cell without cities picks the country with more states.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second reference case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: France.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStateCountDecidesWithoutCities()
    {
        NamingRecordJson record = Record("8400001ffffffff",
            states: [State("Bas-Rhin", "France", "FR"), State("Haut-Rhin", "France", "FR"), State("Baden", "Germany", "DE")],
            countries: [Country("Germany", "DE", 0), Country("France", "FR", 0)]);

        Assert.Equal(new BirthCountry("France", "FR"), BirthCountries.Pick(record, NoNames));
    }

    /// <summary>The canonical name replaces a variant spelling for the same code.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third reference case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The canonical name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCanonicalNameReplacesAVariant()
    {
        NamingRecordJson record = Record("8400001ffffffff", cities: [City("New York", "United States", "US", 8_000_000)]);

        Assert.Equal(new BirthCountry("United States of America", "US"), BirthCountries.Pick(record, new Dictionary<string, string> { ["US"] = "United States of America" }));
    }

    /// <summary>A cell with no rows has no country, and a state's country is the last resort.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the empty cell case and the state rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null, then the state's country.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACellWithoutRowsHasNoCountryAndAStateIsTheLastResort()
    {
        Assert.Null(BirthCountries.Pick(Record("8400001ffffffff"), NoNames));
        Assert.Equal(new BirthCountry("Peru", "PE"), BirthCountries.Pick(Record("8400001ffffffff", states: [State("Cusco", "Peru", "PE")]), NoNames));
    }

    /// <summary>A city without a country is skipped, and a null scalerank sorts last.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the filter and the null order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The city with a country.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACityWithoutACountryIsSkippedAndNullScaleranksSortLast()
    {
        NamingRecordJson record = Record("8400001ffffffff",
            cities: [new NamingCityJson("Big", null, 9_000_000, 1, null), City("Small", "Chile", "CL", 10)],
            countries: [new NamingCountryJson("Alpha", null, null, null, "AA"), Country("Zulu", "ZZ", 5)]);

        Assert.Equal(new BirthCountry("Chile", "CL"), BirthCountries.Pick(record, NoNames));
        Assert.Equal(new BirthCountry("Zulu", "ZZ"), BirthCountries.Pick(record with { Cities = [] }, NoNames));
    }

    /// <summary>The most common country row name wins for a shared code.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the canonical name case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: France.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMostCommonNameWins()
    {
        var pack = new NamingPackJson("1.2.0", 1, 3, [
            Strategic("a", Country("France", "FR", 0)), Strategic("b", Country("France", "FR", 0)), Strategic("c", Country("Clipperton I.", "FR", 0))]);

        Assert.Equal("France", BirthCountries.CanonicalNamesByCode(pack)["FR"]);
    }

    /// <summary>An equal count keeps the ordinal-first name.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tie case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Alpha.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEqualCountKeepsTheOrdinalFirstName()
    {
        var pack = new NamingPackJson("1.2.0", 1, 2, [Strategic("a", Country("Bravo", "QQ", 0)), Strategic("b", Country("Alpha", "QQ", 0))]);

        Assert.Equal("Alpha", BirthCountries.CanonicalNamesByCode(pack)["QQ"]);
    }

    /// <summary>The bundled global naming gives the reference's canonical names.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the bundled pack case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The expected names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBundledPackGivesTheCanonicalNames()
    {
        NamingPackJson pack = GameMapLoader.ReadNaming(Path.Combine(PackFolder.Root(), "terrain_res1_naming.json.zip"), "global", 1);

        Dictionary<string, string> names = BirthCountries.CanonicalNamesByCode(pack);

        Assert.Equal(["France", "Australia", "Kazakhstan", "Brazil"], [names["FR"], names["AU"], names["KZ"], names["BR"]]);
    }

    /// <summary>Equal countries share one object, and a cell without rows has no entry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the shared country case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One shared object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EqualCountriesAreShared()
    {
        var strategic = new NamingPackJson("1.2.0", 1, 1, [Strategic("81003ffffffffff", Country("United States of America", "US", 0))]);
        var tactical = new NamingPackJson("1.2.0", 4, 3, [
            Record(TacticalCellText(0), cities: [City("Boston", "United States", "US", 1)]), Record(TacticalCellText(1), cities: [City("Albany", "United States", "US", 1)]), Record(TacticalCellText(2))]);

        var byCell = BirthCountries.Build(strategic, tactical);

        Assert.Equal(2, byCell.Count);
        Assert.Same(byCell[AgentWars.Core.Geometry.HexCell.Parse(TacticalCellText(0))], byCell[AgentWars.Core.Geometry.HexCell.Parse(TacticalCellText(1))]);
        Assert.Equal("United States of America", byCell[AgentWars.Core.Geometry.HexCell.Parse(TacticalCellText(0))].Name);
    }

    /// <summary>Gives a valid tactical cell of the first global hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the sharing test cells that parse.</para>
    /// <para>When to use: By the sharing test.</para>
    /// <para>Expected outcome: A valid resolution 4 cell as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">Which child of the hex.</param>
    private static string TacticalCellText(int index) => AgentWars.Core.Geometry.HexGrid.Children(AgentWars.Core.Geometry.HexCell.Parse("81003ffffffffff"), 4)[index].ToString();

    /// <summary>A loaded region has birth countries and origin areas.</summary>
    /// <remarks>
    /// <para>Purpose: Loads Western Europe and checks that its cells have both.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Cells with a country and an area, with the manifest's area names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadedRegionHasBirthCountriesAndOriginAreas()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

        Assert.NotEmpty(map.BirthCountries);
        Assert.NotEmpty(map.OriginAreas);
        Assert.Contains(map.OriginAreas.Values, area => area.Id == "AT-1" && area.Name == "Burgenland" && area.SubdivisionCode == "AT-1");
        Assert.All(map.BirthCountries.Keys.Take(50), cell => Assert.True(map.TacticalCells.ContainsKey(cell)));
    }

    /// <summary>The global map has no origin areas.</summary>
    /// <remarks>
    /// <para>Purpose: Only regions have an origin units pack.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An empty lookup and many birth countries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGlobalMapHasNoOriginAreas()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");

        Assert.Empty(map.OriginAreas);
        Assert.True(map.BirthCountries.Count > 1000);
    }
}
