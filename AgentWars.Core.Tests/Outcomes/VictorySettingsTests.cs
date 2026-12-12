using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;

namespace AgentWars.Core.Tests.Outcomes;

/// <summary>Tests the win rule settings.</summary>
/// <remarks>
/// <para>Purpose: Ports the request case and the home loss shares of the reference's victory rules test.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class VictorySettingsTests
{
    /// <summary>Last side standing never has a limit, and the limit rule keeps a listed limit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the request case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The limit, or 50.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARequestKeepsAListedLimitOnly()
    {
        Assert.Equal(new VictorySettings(VictoryRule.LastSideStanding, null), VictorySettings.ForRequest(VictoryRule.LastSideStanding, 40));
        Assert.Equal(new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 40), VictorySettings.ForRequest(VictoryRule.MostCityHexesAtTurnLimit, 40));
        Assert.Equal(50, VictorySettings.ForRequest(VictoryRule.MostCityHexesAtTurnLimit, 15).TurnLimit);
        Assert.Equal(100, VictorySettings.ForRequest(VictoryRule.MostCityHexesAtTurnLimit, 100).TurnLimit);
        Assert.Equal(50, VictorySettings.ForRequest(VictoryRule.MostCityHexesAtTurnLimit, null).TurnLimit);
        Assert.Equal(50, VictorySettings.DefaultTurnLimit);
    }

    /// <summary>The home loss share is 80 percent on the global map and 90 percent on regional maps.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the share case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 0.8 and 0.9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHomeLossShareDependsOnTheMap()
    {
        Assert.Equal(0.8, MapCatalog.Global.HomeLossShare);
        Assert.Equal(0.9, (MapCatalog.Global with { Id = "western_europe" }).HomeLossShare);
    }
}
