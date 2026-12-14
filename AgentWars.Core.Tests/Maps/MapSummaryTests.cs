using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests the summary of a map that is read without loading the map.</summary>
/// <remarks>
/// <para>Purpose: The new-game screen shows these homes, so they must be the homes of the loaded map, in the same order.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapSummaryTests
{
    /// <summary>The maps whose summaries are compared.</summary>
    /// <remarks>
    /// <para>Purpose: The global map reads its naming pack and a region its manifest.</para>
    /// <para>When to use: By the theory below.</para>
    /// <para>Expected outcome: Two map IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Maps => new() { "global", "western_europe" };

    /// <summary>A summary lists the same homes in the same order as the loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: A seat request names a home by its ID, so the lists must agree.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same IDs and names, and the same seat limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map to compare.</param>
    [Theory]
    [MemberData(nameof(Maps))]
    public void ASummaryListsTheHomesOfTheLoadedMap(string mapId)
    {
        GameMap map = RecordedStates.MapOf(mapId);

        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), mapId);

        Assert.Equal(map.Profile.MaxSides, summary.MaxSides);
        Assert.Equal(map.Profile.DisplayName, summary.DisplayName);
        Assert.Equal(map.Homes.Select(home => (home.Id, home.DisplayName)), summary.Homes.Select(home => (home.Id, home.DisplayName)));
        Assert.NotEmpty(summary.Homes);
    }

    /// <summary>A name that is not a map is refused.</summary>
    /// <remarks>
    /// <para>Purpose: No file is touched for a bad ID.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An argument exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownMapIsRefused() =>
        Assert.Throws<ArgumentException>(() => GameMapLoader.ReadSummary(PackFolder.Root(), "atlantis"));
}
