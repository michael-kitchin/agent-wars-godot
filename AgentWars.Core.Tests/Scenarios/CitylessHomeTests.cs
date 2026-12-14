using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Scenarios;

/// <summary>Finds the homes that have no urban cells.</summary>
/// <remarks>
/// <para>Purpose: A seat whose home holds no urban cell is knocked out at the end of the first turn, so only the one known home may be without cities.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The homes with no urban cells are exactly those that the default choice skips, and all are on the global map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CitylessHomeTests
{
    /// <summary>Lists the homes without urban cells on every installed map.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the default home choice honest as map packs change.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the global map's Antarctica.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheSkippedHomesHaveNoUrbanCells()
    {
        string root = PackFolder.Root();
        List<string> ids = ["global", .. Directory.GetDirectories(Path.Combine(root, "regions")).Select(Path.GetFileName).Where(name => name is not null && name != "qa").Select(name => name!)];
        List<string> cityless = [];
        foreach (string id in ids)
        {
            GameMap map = GameMapLoader.Load(root, id);
            cityless.AddRange(map.Homes
                .Where(home => home.Hexes.Sum(cell => map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Infrastructure.UrbanCells : 0) == 0)
                .Select(home => id + ":" + home.Id));
        }

        Assert.Equal([.. SeatResolution.CitylessHomeIds.Select(id => "global:" + id).Order(StringComparer.Ordinal)], cityless.Order(StringComparer.Ordinal));
    }
}
