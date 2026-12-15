using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the order in which the map's layers are drawn.</summary>
/// <remarks>
/// <para>Purpose: Lines, marks, names, coins and playback must lie over each other in one fixed order.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapDrawOrderTests
{
    /// <summary>The whole list rises strictly.</summary>
    /// <remarks>
    /// <para>Purpose: Two layers with one priority would sort by chance.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every priority is above the one before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWholeOrderRisesStrictly()
    {
        IReadOnlyList<int> all = MapDrawOrder.All;
        Assert.True(all.Count > 10, $"Only {all.Count} priorities are listed.");
        for (int index = 1; index < all.Count; index++)
        {
            Assert.True(all[index] > all[index - 1], $"Priority {index} ({all[index]}) is not above {all[index - 1]}.");
        }
    }

    /// <summary>Names lie under the coins, and the lines under the names.</summary>
    /// <remarks>
    /// <para>Purpose: The user's decisions: coins cover names, and names go over lines and marks.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Lines, then marks, names, coins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LinesLieUnderNamesAndNamesUnderCoins()
    {
        Assert.True(MapDrawOrder.Railways < MapDrawOrder.InfraMarks);
        Assert.True(MapDrawOrder.InfraMarks < MapDrawOrder.NameHalos);
        Assert.True(MapDrawOrder.Names < MapDrawOrder.CoinBodies);
        Assert.True(MapDrawOrder.StateBorders < MapDrawOrder.NationalBorders && MapDrawOrder.NationalBorders < MapDrawOrder.Roads);
    }

    /// <summary>The line kinds are drawn in the order the user chose.</summary>
    /// <remarks>
    /// <para>Purpose: State borders, disputed state borders, national borders, disputed national borders, roads, then railways, with the coastline outside the table.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The priorities rise in that order, and the coastline is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachLineKindHasItsPriorityInTheChosenOrder()
    {
        GroundLineKind[] order =
        [
            GroundLineKind.StateBorder, GroundLineKind.DisputedStateBorder, GroundLineKind.NationalBorder,
            GroundLineKind.DisputedNationalBorder, GroundLineKind.Road, GroundLineKind.Railway,
        ];

        Assert.Equal(order.Select(MapDrawOrder.Of).Order(), order.Select(MapDrawOrder.Of));
        Assert.Throws<ArgumentOutOfRangeException>(() => MapDrawOrder.Of(GroundLineKind.Coastline));
    }

    /// <summary>Only national borders lie over the territory border.</summary>
    /// <remarks>
    /// <para>Purpose: The user chose that a national border stays over a side's territory border, while the coastline, state borders, roads and railways stay under it.</para>
    /// <para>When to use: Run with the presentation tests.</para>
    /// <para>Expected outcome: True for the two national kinds and false for every other kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyNationalBordersLieOverTheTerritoryBorder()
    {
        GroundLineKind[] over = [.. Enum.GetValues<GroundLineKind>().Where(MapDrawOrder.LiesOverTerritoryBorders)];

        Assert.Equal([GroundLineKind.NationalBorder, GroundLineKind.DisputedNationalBorder], over.Order());
    }
}
