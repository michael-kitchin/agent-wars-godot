using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the chart colors.</summary>
/// <remarks>
/// <para>Purpose: Every stance, posture and agreement level has a color of its own, as in the reference.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChartColorsTests
{
    /// <summary>Colors differ within each family.</summary>
    /// <remarks>
    /// <para>Purpose: A strip stays readable.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Five, four and three distinct colors, with level 3 for more than three agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryStancePostureAndLevelHasItsOwnColor()
    {
        Assert.Equal(5, Enum.GetValues<Stance>().Select(ChartColors.StanceColor).Distinct().Count());
        Assert.Equal(4, Enum.GetValues<Posture>().Select(ChartColors.PostureColor).Distinct().Count());
        Assert.Equal(3, Enumerable.Range(1, 3).Select(ChartColors.AgreementColor).Distinct().Count());
        Assert.Equal(ChartColors.AgreementColor(3), ChartColors.AgreementColor(7));
    }
}
