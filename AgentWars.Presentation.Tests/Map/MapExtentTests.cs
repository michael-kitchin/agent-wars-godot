using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests map extent math, ported from the reference's <c>mapExtent.test.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: Proves intervals, boxes, battle references, extent keys and the draw reference. The box test has no reference counterpart, and its values come from running the reference at tag v3.10.3.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapExtentTests
{
    /// <summary>A Bering Strait footprint, which straddles 180 degrees.</summary>
    /// <remarks>
    /// <para>Purpose: The resolution 4 children of <c>810dbffffffffff</c> plus the disk of distance 3 around each, without repeats: 607 cells.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: 607 cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<HexCell> BeringStraitFootprint = BuildFootprint();

    /// <summary>Builds the footprint in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the reference's test fixture.</para>
    /// <para>When to use: Once, for <see cref="BeringStraitFootprint"/>.</para>
    /// <para>Expected outcome: Distinct cells, in the order they were first reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<HexCell> BuildFootprint()
    {
        HashSet<HexCell> seen = [];
        List<HexCell> cells = [];
        foreach (HexCell child in HexGrid.Children(HexCell.Parse("810dbffffffffff"), 4))
        {
            foreach (HexCell near in HexGrid.Disk(child, 3))
            {
                if (seen.Add(near))
                {
                    cells.Add(near);
                }
            }
        }

        return [.. cells];
    }

    /// <summary>A footprint that straddles 180 degrees keeps one short span.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first battle reference test.</para>
    /// <para>When to use: Run it after a change to battle references.</para>
    /// <para>Expected outcome: Aligned longitudes span less than 60 degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattleFootprintAcrossTheMeridianKeepsOneShortSpan()
    {
        double reference = Assert.NotNull(MapExtent.BattleReferenceLongitude(BeringStraitFootprint, null));

        double[] aligned = [.. BeringStraitFootprint.Select(cell => WebMercator.AlignLongitude(HexGrid.Center(cell).Longitude, reference))];

        Assert.True(aligned.Max() - aligned.Min() < 60);
    }

    /// <summary>The battle reference moves into the loaded region's frame.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second battle reference test.</para>
    /// <para>When to use: Run it after a change to battle references.</para>
    /// <para>Expected outcome: Within 180 degrees of the regional reference, and 360 less than the global one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattleReferenceMovesIntoTheRegionalFrame()
    {
        double global = Assert.NotNull(MapExtent.BattleReferenceLongitude(BeringStraitFootprint, null));
        double regional = Assert.NotNull(MapExtent.BattleReferenceLongitude(BeringStraitFootprint, -100));

        Assert.True(Math.Abs(regional - -100) <= 180);
        Assert.True(Math.Abs(global - 360 - regional) < 1e-9);
    }

    /// <summary>An empty footprint has no battle reference.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third battle reference test.</para>
    /// <para>When to use: Run it after a change to battle references.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EmptyFootprintHasNoBattleReference() => Assert.Null(MapExtent.BattleReferenceLongitude([], null));

    /// <summary>The battle reference is preferred, and the regional one is the fallback.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two draw reference tests, with an owned object in place of module variables.</para>
    /// <para>When to use: Run it after a change to <see cref="DrawReference"/>.</para>
    /// <para>Expected outcome: 183 while the battle is active, and 10 when it is suspended or cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DrawReferencePrefersTheBattle()
    {
        var reference = new DrawReference { RegionalLongitude = 10, BattleLongitude = 183 };
        Assert.Equal(183, reference.Longitude);

        reference.IsBattleSuspended = true;
        Assert.Equal(10, reference.Longitude);

        reference.IsBattleSuspended = false;
        reference.BattleLongitude = null;
        Assert.Equal(10, reference.Longitude);
        Assert.Null(new DrawReference().Longitude);
    }

    /// <summary>The interval spans the short way across the antimeridian.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first interval test.</para>
    /// <para>When to use: Run it after a change to intervals.</para>
    /// <para>Expected outcome: A span of 20 degrees that crosses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IntervalSpansTheShortWay()
    {
        LongitudeInterval interval = Assert.NotNull(MapExtent.IntervalFromCenters([170, -170]));

        Assert.True(Math.Abs(interval.East - interval.West - 20) < 0.001);
        Assert.True(interval.CrossesAntimeridian);
    }

    /// <summary>A short eastern span stays on one side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second interval test.</para>
    /// <para>When to use: Run it after a change to intervals.</para>
    /// <para>Expected outcome: 10 to 30, with no crossing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShortEasternSpanStaysOnOneSide()
    {
        LongitudeInterval interval = Assert.NotNull(MapExtent.IntervalFromCenters([10, 30]));

        Assert.Equal((10.0, 30.0, false), (interval.West, interval.East, interval.CrossesAntimeridian));
    }

    /// <summary>The span runs east from 30 past 180 when that is the occupied arc.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third interval test.</para>
    /// <para>When to use: Run it after a change to intervals.</para>
    /// <para>Expected outcome: West 30 and east 185.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SpanRunsEastPastTheMeridian()
    {
        LongitudeInterval interval = Assert.NotNull(MapExtent.IntervalFromCenters([-175, 30, 170]));

        Assert.Equal((30.0, 185.0), (interval.West, interval.East));
    }

    /// <summary>Longitudes that are not finite are ignored, and none leaves nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the reference's finite filter.</para>
    /// <para>When to use: Run it after a change to intervals.</para>
    /// <para>Expected outcome: Null for none, and the finite span otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NonFiniteLongitudesAreIgnored()
    {
        Assert.Null(MapExtent.IntervalFromCenters([]));
        Assert.Null(MapExtent.IntervalFromCenters([double.NaN]));
        Assert.Equal(10.0, Assert.NotNull(MapExtent.IntervalFromCenters([double.NaN, 10])).West);
    }

    /// <summary>The key marks an empty list and uses the count and the end cells.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the key tests, with a value in place of the joined string.</para>
    /// <para>When to use: Run it after a change to <see cref="MapExtentKey"/>.</para>
    /// <para>Expected outcome: Null end cells for an empty list, otherwise the count and both ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeyUsesCountAndEndCells()
    {
        ImmutableArray<HexCell> cells = [HexCell.Parse("81003ffffffffff"), HexCell.Parse("81007ffffffffff"), HexCell.Parse("8100bffffffffff")];

        Assert.Equal(new MapExtentKey("western_europe", 0, null, null), MapExtentKey.For("western_europe", []));
        Assert.Equal(new MapExtentKey("western_europe", 3, cells[0], cells[2]), MapExtentKey.For("western_europe", cells));
    }

    /// <summary>A matching footprint is skipped unless a refit is forced, and a different one applies.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two <c>shouldApplyLoadedMapExtent</c> tests.</para>
    /// <para>When to use: Run it after a change to <see cref="MapExtentKey.ShouldApply"/>.</para>
    /// <para>Expected outcome: False for the same key, true on refit, true for a new key and true when none was applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShouldApplyOnlyWhenNeeded()
    {
        ImmutableArray<HexCell> cells = [HexCell.Parse("81003ffffffffff"), HexCell.Parse("81007ffffffffff")];
        MapExtentKey europe = MapExtentKey.For("western_europe", cells);

        Assert.False(MapExtentKey.ShouldApply(europe, europe, false));
        Assert.True(MapExtentKey.ShouldApply(europe, europe, true));
        Assert.True(MapExtentKey.ShouldApply(MapExtentKey.For("global", []), europe, false));
        Assert.True(MapExtentKey.ShouldApply(null, europe, false));
    }

    /// <summary>The Bering Strait footprint has the box and interval that the reference gives.</summary>
    /// <remarks>
    /// <para>Purpose: Covers <c>BoxForHexes</c>, which the reference does not test. The values come from running the reference at tag v3.10.3 and agree within 1e-9.</para>
    /// <para>When to use: Run it after a change to extents.</para>
    /// <para>Expected outcome: 607 cells, an interval from 169.54567230385237 to 199.07532476494924 that crosses the antimeridian, and the box below.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BoxForTheBeringStraitFootprintMatchesTheReference()
    {
        LongitudeInterval interval = Assert.NotNull(MapExtent.IntervalFromCenters(BeringStraitFootprint.Select(cell => HexGrid.Center(cell).Longitude)));
        MapExtentBox box = Assert.NotNull(MapExtent.BoxForHexes(interval, BeringStraitFootprint));

        Assert.Equal(607, BeringStraitFootprint.Length);
        Assert.Equal(169.54567230385237, interval.West, 1e-9);
        Assert.Equal(199.07532476494924, interval.East, 1e-9);
        Assert.Equal(184.3104985344008, interval.ReferenceLongitude, 1e-9);
        Assert.True(interval.CrossesAntimeridian);
        Assert.Equal(61.77836247674069, box.South, 1e-9);
        Assert.Equal(73.7088392756418, box.North, 1e-9);
        Assert.Equal(168.80240688983733, box.West, 1e-9);
        Assert.Equal(199.71292651537124, box.East, 1e-9);
        Assert.Equal(184.3104985344008, box.ReferenceLongitude, 1e-9);
        Assert.Null(MapExtent.BoxForHexes(null, BeringStraitFootprint));
    }
}
