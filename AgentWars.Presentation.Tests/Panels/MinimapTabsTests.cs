using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the minimap tabs and the terrain legend.</summary>
/// <remarks>
/// <para>Purpose: The reference opens with its row hidden and only Control on, and its legend matches the map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each tab changes only its own layer, hiding the row closes the legend, and each legend chip is a ground color of the map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MinimapTabsTests
{


    /// <summary>A new client has no row, no legend and only Control on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference starts that way and keeps nothing between runs.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No tab but Control reads as pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRowStartsHiddenWithOnlyControlOn()
    {
        var tabs = new MinimapTabs();
        Assert.False(tabs.RowShown);
        Assert.False(tabs.LegendOpen);
        Assert.Equal([MinimapTab.Control], Enum.GetValues<MinimapTab>().Where(tabs.IsPressed));
    }

    /// <summary>A layer tab turns its layer on and off and leaves the others.</summary>
    /// <remarks>
    /// <para>Purpose: The reference says none of the four changes the others.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Weather, Tech and Production turn on and off, Control turns off, and a change is announced each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachLayerTabFlipsOnlyItsOwnLayer()
    {
        var tabs = new MinimapTabs();
        int changes = 0;
        tabs.Changed += () => changes++;
        tabs.Toggle(MinimapTab.Weather);
        tabs.Toggle(MinimapTab.Production);
        Assert.True(tabs.Layers.Weather && tabs.Layers.Production && tabs.Layers.Control && !tabs.Layers.Tech);
        tabs.Toggle(MinimapTab.Control);
        tabs.Toggle(MinimapTab.Tech);
        Assert.True(tabs.Layers.Weather && tabs.Layers.Production && tabs.Layers.Tech && !tabs.Layers.Control);
        tabs.Toggle(MinimapTab.Weather);
        Assert.False(tabs.Layers.Weather);
        Assert.Equal(5, changes);
        Assert.False(tabs.Layers.Held);
    }

    /// <summary>Hiding the row closes the legend and leaves the layers as they were.</summary>
    /// <remarks>
    /// <para>Purpose: The legend tab is in the row, so nothing could close it otherwise.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The legend is shut, and Weather stays on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HidingTheRowClosesTheLegendAndKeepsTheLayers()
    {
        var tabs = new MinimapTabs();
        tabs.SetRowShown(true);
        tabs.Toggle(MinimapTab.Legend);
        tabs.Toggle(MinimapTab.Weather);
        Assert.True(tabs.LegendOpen);
        tabs.SetRowShown(false);
        Assert.False(tabs.LegendOpen);
        Assert.True(tabs.Layers.Weather);
        tabs.SetRowShown(true);
        Assert.False(tabs.LegendOpen);
    }

    /// <summary>Each tab has its own tip sentence.</summary>
    /// <remarks>
    /// <para>Purpose: The reference gives each tab its own text.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Five different sentences, none empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTabHasItsOwnTip()
    {
        string[] tips = [.. Enum.GetValues<MinimapTab>().Select(tab => ControlTips.Text(MinimapTabs.TipOf(tab)))];
        Assert.Equal(5, tips.Distinct(StringComparer.Ordinal).Count());
        Assert.All(tips, tip => Assert.NotEmpty(tip));
        Assert.Equal("Weather", MinimapTabs.LabelOf(MinimapTab.Weather));
    }

    /// <summary>The legend lists the eight kinds, then Urban, Rubble and Fortified.</summary>
    /// <remarks>
    /// <para>Purpose: The reference fixes the order and the words.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Eleven rows in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLegendListsElevenRowsInTheReferencesOrder()
    {
        Assert.Equal(["Water", "Coastal", "Wetlands", "Plains", "Forest", "Mountain", "Desert", "Arctic", "Urban", "Rubble", "Fortified"], TerrainLegend.Rows.Select(row => row.Label));
        Assert.Single(TerrainLegend.Rows, row => row.Ticks);
    }

    /// <summary>Each terrain chip has the color that the map paints that kind with.</summary>
    /// <remarks>
    /// <para>Purpose: The legend is built from the same palette, so it can never disagree with the map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The chip colors equal the palette entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryLegendChipIsAGroundColorOfTheMap()
    {
        TerrainKind[] kinds = [TerrainKind.Water, TerrainKind.Coastal, TerrainKind.Wetlands, TerrainKind.Plains, TerrainKind.Forest, TerrainKind.Mountain, TerrainKind.Desert, TerrainKind.Arctic];
        for (int index = 0; index < kinds.Length; index++)
        {
            Assert.Equal(TerrainPalette.ColorOf(kinds[index]), TipIcons.SwatchColor(TerrainLegend.Rows[index].Swatch));
        }
    }

    /// <summary>The legend opens 6 px to the right of the panel, or under it when there is no room.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps 12 px to spare at the map edge.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A wide map puts it beside the panel, and a narrow one under it at the left inset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLegendOpensBesideThePanelOrUnderItOnANarrowMap()
    {
        Assert.Equal((298.0, 12.0, true), LegendPlacement.Of(1000, 292, 270, 150));
        Assert.Equal((12.0, 276.0, false), LegendPlacement.Of(450, 292, 270, 150));
        Assert.True(LegendPlacement.Of(298 + 150 + 12, 292, 270, 150).Beside);
        Assert.False(LegendPlacement.Of(298 + 150 + 11, 292, 270, 150).Beside);
    }
}
