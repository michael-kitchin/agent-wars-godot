using AgentWars.Presentation.Settings;

namespace AgentWars.Presentation.Tests.Settings;

/// <summary>Tests which tabs of the Settings dialog show.</summary>
/// <remarks>
/// <para>Purpose: An empty Match tab is hidden, and a replay or a match keeps it.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SettingsTabsTests
{
    /// <summary>The Match tab shows only with values and rows.</summary>
    /// <param name="hasMatch">Whether values come from a match or a replay.</param>
    /// <param name="rows">The row count.</param>
    /// <param name="shown">Whether the tab shows.</param>
    [Theory]
    [InlineData(false, 0, false)]
    [InlineData(false, 5, false)]
    [InlineData(true, 0, false)]
    [InlineData(true, 12, true)]
    public void TheMatchTabShowsOnlyWithValuesAndRows(bool hasMatch, int rows, bool shown) =>
        Assert.Equal(shown, SettingsTabs.ShowsMatch(hasMatch, rows));

    /// <summary>The tabs read Match, Settings and About.</summary>
    /// <remarks>
    /// <para>Purpose: The documents and the players know the tabs by these names.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The three names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTabsHaveTheirNames() => Assert.Equal(["Match", "Settings", "About"], new[] { SettingsTabs.Match, SettingsTabs.Computer, SettingsTabs.About });
}
