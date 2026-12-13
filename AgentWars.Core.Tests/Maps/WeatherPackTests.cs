using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Ports the cases of the reference's weather pack test, and checks the pack sizes.</summary>
/// <remarks>
/// <para>Purpose: Guards the pack reading and the month lookup on loaded maps.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: 842 records on the global map, 272 on Western Europe, and the lookups below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WeatherPackTests
{
    /// <summary>A known hex is not all mild, and an unknown hex is.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the lookup and the mild default.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Snow on turn 1 of the global map for a northern hex, and mild for a cell off the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnownHexIsNotAllMildAndAnUnknownOneIs()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");
        Assert.Equal(842, map.Weather.Count);
        Assert.Equal(WeatherState.Snow, WeatherRules.StateAt(map, HexCell.Parse("8101bffffffffff"), 1, 1));
        Assert.Equal(WeatherState.Mild, WeatherRules.StateAt(map, HexCell.Parse("8001fffffffffff"), 1, 1));
    }

    /// <summary>A weekly map keeps January for five turns.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the calendar of a regional map with the weather lookup.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The state on turn 5 equals turn 1, and turn 6 equals February.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWeeklyJanuaryLastsFiveTurns()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "western_europe");
        Assert.Equal(272, map.Weather.Count);
        foreach (HexCell cell in map.Weather.Keys.Take(40))
        {
            Assert.Equal(WeatherRules.StateAt(map, cell, 1, 1), WeatherRules.StateAt(map, cell, 5, 1));
            Assert.Equal(map.Weather[cell][1].Display, WeatherRules.StateAt(map, cell, 6, 1));
        }
    }
}
