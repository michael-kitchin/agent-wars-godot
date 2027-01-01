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

    /// <summary>Names lie under the pieces, and the lines under the names.</summary>
    /// <remarks>
    /// <para>Purpose: The user's decisions: pieces cover names, and names go over lines and marks.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Lines, then marks, names, pieces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LinesLieUnderNamesAndNamesUnderPieces()
    {
        Assert.True(MapDrawOrder.Railways < MapDrawOrder.InfraMarks);
        Assert.True(MapDrawOrder.InfraMarks < MapDrawOrder.NameHalos);
        Assert.True(MapDrawOrder.Names < MapDrawOrder.PieceBodies);
        // The blur takes the ground and the streets, and every line is drawn after it.
        Assert.True(MapDrawOrder.StreetGrid < MapDrawOrder.MiniatureBlur && MapDrawOrder.MiniatureBlur < MapDrawOrder.StateBorders);
        // Front lines lie over the ground's lines and under the lights, the marks and the pieces.
        Assert.True(MapDrawOrder.Railways < MapDrawOrder.FrontLines && MapDrawOrder.FrontLines < MapDrawOrder.CityLights);
        Assert.True(MapDrawOrder.StateBorders < MapDrawOrder.NationalBorders && MapDrawOrder.NationalBorders < MapDrawOrder.Roads);
    }

    /// <summary>The selection ring lies on the ground, over the lines and under the labels and pieces.</summary>
    /// <remarks>
    /// <para>Purpose: The ring is drawn without a depth test, so its priority alone decides what it covers. Above the piece bodies it would cross a selected piece.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every kind of line, then the ring, then the airport, seaport and city marks, the names, the inspection labels and the pieces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSelectionRingLiesOverTheLinesAndUnderThePieces()
    {
        GroundLineKind[] lines = [.. Enum.GetValues<GroundLineKind>().Where(kind => kind != GroundLineKind.Coastline)];

        Assert.All(lines, kind => Assert.True(MapDrawOrder.Of(kind) < MapDrawOrder.SelectionRings, $"{kind} is not under the selection ring."));
        Assert.True(MapDrawOrder.SelectionRings < MapDrawOrder.InfraMarks);
        Assert.True(MapDrawOrder.SelectionRings < MapDrawOrder.NameHalos);
        Assert.True(MapDrawOrder.SelectionRings < MapDrawOrder.InspectionHalos);
        Assert.True(MapDrawOrder.SelectionRings < MapDrawOrder.PieceBodies);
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

    /// <summary>Roads and railways lie beneath the blocks, and borders do not.</summary>
    [Fact]
    public void OnlyRoadsAndRailwaysLieUnderTheBlocks()
    {
        GroundLineKind[] under = [.. Enum.GetValues<GroundLineKind>().Where(MapDrawOrder.LiesUnderBlocks)];

        Assert.Equal([GroundLineKind.Road, GroundLineKind.Railway], under.Order());
    }

    /// <summary>A disk's black rim is drawn before its fill, so the fill keeps its own color.</summary>
    [Fact]
    public void TheDiskRimLiesUnderItsFill()
    {
        Assert.True(MapDrawOrder.OfDisk(rim: true) < MapDrawOrder.OfDisk(rim: false), "The rim would cover the fill.");
        Assert.True(MapDrawOrder.FortificationWalls < MapDrawOrder.OfDisk(rim: true));
    }

    /// <summary>The weather's places keep the cloud under everything a player reads.</summary>
    /// <remarks>
    /// <para>Purpose: The shimmer lowest, the clouds over the ground lines and under the disks and the selection ring, and the particles over the pieces and under the orders.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each in its place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWeatherLiesInItsPlaces()
    {
        Assert.Equal(MapDrawOrder.HeatShimmer, MapDrawOrder.All.Min());
        Assert.True(MapDrawOrder.Railways < MapDrawOrder.LowerCloudSheet && MapDrawOrder.LowerCloudSheet < MapDrawOrder.UpperCloudSheet);
        Assert.True(MapDrawOrder.UpperCloudSheet < MapDrawOrder.FortificationWalls && MapDrawOrder.FortificationWalls < MapDrawOrder.InfraDisks);
        Assert.True(MapDrawOrder.UpperCloudSheet < MapDrawOrder.InfraDisks && MapDrawOrder.InfraDisks < MapDrawOrder.SelectionRings);
        Assert.True(MapDrawOrder.PieceBadges < MapDrawOrder.WeatherParticles && MapDrawOrder.WeatherParticles < MapDrawOrder.OrderLines);
    }
}
