using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests the place names of tactical cells.</summary>
/// <remarks>
/// <para>Purpose: Checks the reference's tactical caption rule: cities first, then the strategic rule.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The captions of the reference's format.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TacticalPlacesTests
{
    /// <summary>A city that names the cell's only state and country wins.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the city caption with its state in brackets and the country's flag.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The caption is the country, then the city and its state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACityThatCoversTheStatesAndCountriesNamesTheCell()
    {
        var record = new NamingRecordJson(
            "861844707ffffff",
            [new NamingCountryJson("France", Scalerank: 0, CountryCode: "FR", Continent: "Europe")],
            [new NamingStateJson("Bretagne", "France", 3, "FR")],
            [new NamingCityJson("Lorient", "France", 84952, 7, "FR", "Bretagne")]);

        HexPlace? place = HexPlaces.OfTactical(record);

        Assert.NotNull(place);
        Assert.Equal("France: Lorient (Bretagne)", place.CaptionText);
        Assert.Equal("FR", place.Caption[0].FlagCode);
    }

    /// <summary>A city that leaves out a country falls back to the strategic rule.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that the cities must cover every country before they win.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The caption is the state caption.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACityThatLeavesOutACountryFallsBackToTheStates()
    {
        var record = new NamingRecordJson(
            "861844707ffffff",
            [new NamingCountryJson("France", CountryCode: "FR", Continent: "Europe"), new NamingCountryJson("Spain", CountryCode: "ES", Continent: "Europe")],
            [new NamingStateJson("Morbihan", "France", 3, "FR"), new NamingStateJson("Navarra", "Spain", 3, "ES")],
            [new NamingCityJson("Lorient", "France", 84952, 7, "FR", "Bretagne")]);

        Assert.Equal("France: Morbihan; Spain: Navarra", HexPlaces.OfTactical(record)!.CaptionText);
    }

    /// <summary>A real cell of Western Europe gets its caption from the pack.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the lookup on the committed pack. The cell's city Lorient names the state Bretagne while the state row says Morbihan, so the cities do not cover the states and the reference falls back to the state caption.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The caption names the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACellOfWesternEuropeIsNamedFromThePack()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

        HexPlace? place = map.TacticalPlaces.Of(HexCell.Parse("861844707ffffff"));

        Assert.NotNull(place);
        Assert.Equal("France: Morbihan", place.CaptionText);
        Assert.Null(map.TacticalPlaces.Of(HexCell.Parse("8001fffffffffff")));
    }
}
