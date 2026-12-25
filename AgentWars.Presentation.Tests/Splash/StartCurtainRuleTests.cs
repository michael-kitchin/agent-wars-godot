using AgentWars.Presentation.Splash;

namespace AgentWars.Presentation.Tests.Splash;

/// <summary>Tests which start skips the loading screen.</summary>
/// <remarks>
/// <para>Purpose: Proves that only the drawn global map does.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StartCurtainRuleTests
{
    /// <summary>Only the drawn global map starts without the loading screen.</summary>
    /// <remarks>
    /// <para>Purpose: A global map still loading, a regional map and a different spelling keep the loading screen.</para>
    /// <para>When to use: Run after a change to the rule.</para>
    /// <para>Expected outcome: The documented answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("global", true, true)]
    [InlineData("global", false, false)]
    [InlineData("western_europe", true, false)]
    [InlineData("Global", true, false)]
    public void OnlyTheDrawnGlobalMapSkipsLoading(string mapId, bool drawn, bool skips) => Assert.Equal(skips, StartCurtainRule.SkipsLoading(mapId, drawn));
}
