using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests the names that tactical cells show for their cities.</summary>
/// <remarks>
/// <para>Purpose: Ports the three city cases of the reference's tactical map overlay tests, and counts the named cells of two real maps.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers, 2,407 named cells on the global map and 277 in Western Europe.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CityNamesTests
{
    /// <summary>Makes a city row with a population and a scalerank.</summary>
    /// <remarks>
    /// <para>Purpose: Fills in the fields that matter to the reduction.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A city row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static NamingCityJson City(string name, double population, double scalerank) => new(name, null, population, scalerank, null);

    /// <summary>Reduces one record of cities.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the reduction with the global map's label limit of 6.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The text of the cell, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string? Reduce(string cell, params NamingCityJson[] cities)
    {
        var pack = new NamingPackJson("1.2.0", 4, 1, [new NamingRecordJson(cell, [], [], [.. cities])]);
        return CityNames.Build(pack, 6).TryGetValue(HexCell.Parse(cell), out string? text) ? text : null;
    }

    /// <summary>The lowest scalerank wins.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first reference case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: BigCity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLowestScalerankWins() =>
        Assert.Equal("BigCity", Reduce("8401341ffffffff", City("Small", 100, 2), City("BigCity", 9, 0), City("Mid", 50, 1)));

    /// <summary>Tied winners are joined, by population and then by name.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second reference case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A / B, with the city of a worse rank ignored. A larger population comes first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TiedWinnersAreJoinedByPopulationThenName()
    {
        Assert.Equal("A / B", Reduce("8401349ffffffff", City("B", 5, 1), City("A", 5, 1), City("Z", 10, 2)));
        Assert.Equal("Big / A", Reduce("8401349ffffffff", City("A", 5, 1), City("Big", 50, 1)));
    }

    /// <summary>A scalerank above the limit is ignored, and the limit itself is labeled.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third reference case. The cells are valid ones, where the reference's are not checked, so the two answers use two cells.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No entry for rank 7, and one for rank 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARankAboveTheLimitIsIgnored()
    {
        Assert.Null(Reduce("8401341ffffffff", City("OnlySeven", 1, 7)));
        Assert.Equal("RankSix", Reduce("8401349ffffffff", City("RankSix", 1, 6)));
    }

    /// <summary>The real maps have the planned numbers of named cells.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the reduction and the loader against the packs.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 2,407 named cells on the global map and 277 in Western Europe.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("global", 2407)]
    [InlineData("western_europe", 277)]
    public void TheRealMapsHaveTheirNamedCells(string mapId, int expected) =>
        Assert.Equal(expected, GameMapLoader.Load(PackFolder.Root(), mapId).CityNames.Count);
}
