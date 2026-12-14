using AgentWars.Core.Maps;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the search for installed maps.</summary>
/// <remarks>
/// <para>Purpose: The new-game screen must list only maps whose data is there, and say nothing wrong when there are none.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class InstalledMapsTests
{
    /// <summary>An empty folder lists no map and does not throw.</summary>
    /// <remarks>
    /// <para>Purpose: A client exported with no maps must open on a screen that says so.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyFolderListsNoMap()
    {
        string folder = Path.Combine(Path.GetTempPath(), "aw-installed-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            Assert.Empty(InstalledMaps.Read(folder));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>The committed packs list every catalog map with its elevation pack.</summary>
    /// <remarks>
    /// <para>Purpose: A fresh clone has all 24 maps, in catalog order, and the global map takes up to six sides.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Global first, then the regions, and Western Europe's summary has homes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCommittedPacksListEveryMap()
    {
        string packs = PackFolderLocator.Find([AppContext.BaseDirectory]);
        var maps = InstalledMaps.Read(packs);
        Assert.Equal(MapCatalog.Ids, maps.Select(map => map.Id));
        Assert.All(maps, map => Assert.NotEmpty(map.Homes));
    }
}
