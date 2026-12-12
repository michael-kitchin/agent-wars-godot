using AgentWars.Core.Geometry;

namespace AgentWars.Core.Tests.Geometry;

/// <summary>Tests the strategic and tactical resolutions of a map.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's resolution tests: strategic parents and tactical children follow a profile, and the ordered list of every strategic cell has 842 cells on the global map.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapResolutionsTests
{
    /// <summary>With resolutions 3 and 6, a strategic hexagon has 343 tactical children that each have it as parent.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first reference test.</para>
    /// <para>When to use: Run it after a change to <see cref="MapResolutions"/>.</para>
    /// <para>Expected outcome: Resolution 3 at the point, 343 children at resolution 6, and the parent round trip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ProfileOfThreeAndSixGivesThreeHundredFortyThreeChildren()
    {
        var map = new MapResolutions(3, 6);

        HexCell strategic = map.StrategicCellAt(new LatLng(12, 34));
        System.Collections.Immutable.ImmutableArray<HexCell> children = map.TacticalChildrenOf(strategic);

        Assert.Equal(3, strategic.Resolution);
        Assert.True(map.IsStrategicCell(strategic));
        Assert.Equal(343, children.Length);
        Assert.All(children, child =>
        {
            Assert.True(map.IsTacticalCell(child));
            Assert.Equal(strategic, map.StrategicParentOf(child));
        });
    }

    /// <summary>The global list has 842 cells in order, and a finer profile gives another list.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second reference test, without a process-wide map to restore.</para>
    /// <para>When to use: Run it after a change to <see cref="MapResolutions.AllStrategicCells"/>.</para>
    /// <para>Expected outcome: 842 sorted cells at resolution 1, and cells at resolution 3 for the other profile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OrderedListFollowsTheProfile()
    {
        System.Collections.Immutable.ImmutableArray<HexCell> global = MapResolutions.Global.AllStrategicCells();
        System.Collections.Immutable.ImmutableArray<HexCell> finer = new MapResolutions(3, 6).AllStrategicCells();

        Assert.Equal(842, global.Length);
        Assert.Equal(global.Select(cell => cell.ToString()).Order(StringComparer.Ordinal), global.Select(cell => cell.ToString()));
        Assert.Equal(1, global[0].Resolution);
        Assert.Equal(3, finer[0].Resolution);
        Assert.NotEqual(842, finer.Length);
        Assert.Equal(new MapResolutions(1, 4), MapResolutions.Global);
    }
}
