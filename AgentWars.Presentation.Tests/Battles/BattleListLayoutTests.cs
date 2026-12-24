using AgentWars.Presentation.Battles.Entry;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the widths of the Tactical Battles list.</summary>
/// <remarks>
/// <para>Purpose: The list must be as wide as the reference's, within the visible map, with columns that fill the table.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleListLayoutTests
{
    /// <summary>A wide area gives the reference's 655 px, and a narrow one leaves 12 px on each side.</summary>
    /// <remarks>
    /// <para>Purpose: Checks both ends of the panel width.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 655 and 476.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePanelIsAtMost655AndLeaves12OnEachSideOfTheArea()
    {
        Assert.Equal(655d, BattleListLayout.Of(1920).Panel);
        Assert.Equal(476d, BattleListLayout.Of(500).Panel);
    }

    /// <summary>The four columns add up to the table's width, and the parties take a fifth each.</summary>
    /// <remarks>
    /// <para>Purpose: The radio is 44 px, each party 20% and the hex column the rest, as the reference's colgroup.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The sum equals the table's width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(1920)]
    [InlineData(800)]
    [InlineData(500)]
    public void TheColumnsAddUpToTheTable(double area)
    {
        BattleListLayout layout = BattleListLayout.Of(area);
        Assert.Equal(layout.Table, layout.Radio + layout.Hex + layout.Yours + layout.Enemy, 6);
        Assert.Equal(44d, layout.Radio);
        Assert.Equal(layout.Table * 0.2, layout.Yours, 6);
        Assert.Equal(layout.Yours, layout.Enemy);
    }

    /// <summary>A tiny area gives no negative width.</summary>
    /// <remarks>
    /// <para>Purpose: The widths are never below 0.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Every width is 0 or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATinyAreaGivesNoNegativeWidth()
    {
        foreach (double area in new[] { 0d, 10d, 40d, double.NaN })
        {
            BattleListLayout layout = BattleListLayout.Of(area);
            Assert.All(new[] { layout.Panel, layout.Table, layout.Radio, layout.Hex, layout.Yours, layout.Enemy }, width => Assert.True(width >= 0));
        }
    }
}
