using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests the cells and codes of a battle's area.</summary>
/// <remarks>
/// <para>Purpose: Ports the five cases of the reference's footprint test, the one case of its sub-unit count test, and checks the area against the battles that the reference exported.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleAreaTests
{
    /// <summary>The hex of the reference's global fixture.</summary>
    /// <remarks>
    /// <para>Purpose: A normal hexagon that has six neighbors on the global map.</para>
    /// <para>When to use: By the first test.</para>
    /// <para>Expected outcome: A strategic cell at resolution 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string GlobalFixture = "81263ffffffffff";

    /// <summary>Makes a small map with the given strategic hexes at resolutions 3 and 6.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's footprint tests set the loaded footprint to a list of hexes, and this does the same for a copy of the test map.</para>
    /// <para>When to use: By the tests of the regional edge.</para>
    /// <para>Expected outcome: A map whose hexes are exactly the ones given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">The strategic hexes on the map.</param>
    private static GameMap MapOf(IEnumerable<HexCell> hexes) =>
        TestMaps.Create() with
        {
            Hexes = hexes.ToImmutableSortedDictionary(
                cell => cell,
                cell => new StrategicHex(cell, TerrainKind.Plains, HexRole.MemberLand, new LandMass(0, [1], []), default)),
        };

    /// <summary>A global hexagon adds three rings around 343 children.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first footprint case: counts, caching, a cell four rings out and the code lookup.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 343 core cells and 607 cells, the same instance on a second call and no code for a cell outside.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGlobalHexagonAddsThreeRingsAroundItsChildren()
    {
        GameMap map = RecordedStates.MapOf("global");
        HexCell hex = HexCell.Parse(GlobalFixture);

        BattleArea area = BattleArea.For(map, hex);

        Assert.Equal(343, area.Core.Length);
        Assert.Equal(607, area.Cells.Length);
        ImmutableArray<HexCell> children = map.Profile.Resolutions.TacticalChildrenOf(hex);
        Assert.All(children, child =>
        {
            Assert.True(area.IsCore(child));
            Assert.True(area.Contains(child));
        });
        Assert.All(area.Cells.Where(cell => !area.IsCore(cell)), cell => Assert.NotEqual(hex, map.Profile.Resolutions.StrategicParentOf(cell)));
        Assert.Same(area, BattleArea.For(map, hex));
        Assert.NotSame(area, BattleArea.For(map, map.Profile.Resolutions.StrategicCellAt(new LatLng(10, 10))));
        HexCell outside = FourRingsOutside(area.Core);
        Assert.DoesNotContain(outside, area.Cells);
        Assert.Null(area.TryCode(outside));
        Assert.Equal(HexCodes.IndexToCode(0), area.TryCode(area.Cells[0]));
        Assert.Equal(area.Cells[0], area.TryCell(area.TryCode(area.Cells[0])));
        Assert.Null(area.TryCell("aa"));
        Assert.Null(area.TryCell("A"));
    }

    /// <summary>A hexagon at resolution 3 has the same footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second footprint case. The ring count is in tactical steps, so the shape is the same at every resolution.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 343 core cells and 607 cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AResolutionThreeHexagonHasTheSameFootprint()
    {
        GameMap probe = TestMaps.Create();
        HexCell strategic = probe.Profile.Resolutions.StrategicCellAt(new LatLng(12, 34));
        GameMap map = MapOf(HexGrid.Disk(strategic, 1));

        BattleArea area = BattleArea.For(map, strategic);

        Assert.Equal(343, area.Core.Length);
        Assert.Equal(607, area.Cells.Length);
    }

    /// <summary>A regional edge keeps only margin cells whose hex is on the map.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third footprint case, with a map of one hex, of the hex and its neighbors, and of the hex and one neighbor.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the core with one hex, 607 cells with all neighbors, and cells of the two hexes with one neighbor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARegionalEdgeKeepsOnlyMarginCellsThatAreOnTheMap()
    {
        HexCell enclosing = TestMaps.Create().Profile.Resolutions.StrategicCellAt(new LatLng(12, 34));
        HexCell neighbor = HexGrid.Disk(enclosing, 1).First(cell => cell != enclosing);

        BattleArea coreOnly = BattleArea.For(MapOf([enclosing]), enclosing);
        Assert.Equal(343, coreOnly.Cells.Length);
        Assert.Equal(coreOnly.Core.Order(), coreOnly.Cells.Order());

        BattleArea full = BattleArea.For(MapOf(HexGrid.Disk(enclosing, 1)), enclosing);
        Assert.Equal(607, full.Cells.Length);

        GameMap partialMap = MapOf([enclosing, neighbor]);
        BattleArea partial = BattleArea.For(partialMap, enclosing);
        Assert.InRange(partial.Cells.Length, 344, 606);
        Assert.All(partial.Cells, cell => Assert.Contains(partialMap.Profile.Resolutions.StrategicParentOf(cell), new[] { enclosing, neighbor }));
        Assert.NotSame(full, partial);
        Assert.Equal(Enumerable.Range(0, partial.Cells.Length).Select(HexCodes.IndexToCode), partial.Cells.Select(cell => partial.TryCode(cell)));
    }

    /// <summary>A resolution 1 pentagon has a footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's last footprint case. A pentagon has fewer children and rings.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A core and a footprint that is at least as big.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APentagonFootprintIsNotEmpty()
    {
        GameMap map = RecordedStates.MapOf("global");
        HexCell pentagon = HexGrid.Pentagons(1).First(cell => map.Hexes.ContainsKey(cell));

        BattleArea area = BattleArea.For(map, pentagon);

        Assert.NotEmpty(area.Core);
        Assert.True(area.Cells.Length >= area.Core.Length);
    }

    /// <summary>An index outside the table has no code.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>indexToCode</c> refuses a position below zero and one past the last code.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both throw, and the first and last codes are AA and 99.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACodeIndexOutsideTheTableIsRefused()
    {
        Assert.Equal("AA", HexCodes.IndexToCode(0));
        Assert.Equal("99", HexCodes.IndexToCode(1295));
        Assert.Throws<InvalidOperationException>(() => HexCodes.IndexToCode(-1));
        Assert.Throws<InvalidOperationException>(() => HexCodes.IndexToCode(1296));
    }

    /// <summary>The areas of the exported battles match the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: The footprint, core, terrain and country names of every battle start that the reference exported must be the same cells in the same order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal lists, an equal terrain kind for every cell and equal names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAreasOfTheExportedBattlesMatch()
    {
        int compared = 0;
        foreach (GoldenCase start in ExportedBattles.Starts().Where(start => start.Result is { } result && result.GetProperty("snapshot").ValueKind == System.Text.Json.JsonValueKind.Object))
        {
            GameMap map = RecordedStates.MapOf(start.Args[0].GetProperty("mapId").GetString()!);
            System.Text.Json.JsonElement snapshot = start.Answer.GetProperty("snapshot");
            HexCell hex = HexCell.Parse(snapshot.GetProperty("enclosingStrategicH3Index").GetString()!);

            BattleArea area = BattleArea.For(map, hex);

            Assert.Equal(Cells(snapshot.GetProperty("tacticalChildH3Indexes")), area.Cells);
            Assert.Equal(Cells(snapshot.GetProperty("coreChildH3Indexes")), area.Core);
            ImmutableSortedDictionary<HexCell, TerrainKind> kinds = BattleTerrain.ForArea(map, area);
            foreach (System.Text.Json.JsonElement pair in snapshot.GetProperty("tacticalTerrainKindByH3").EnumerateArray())
            {
                Assert.Equal(pair[1].GetString(), TerrainKindNames.Of(kinds[HexCell.Parse(pair[0].GetString()!)]));
            }

            Assert.Equal(area.Cells.Length, kinds.Count);
            var names = BattleCountries.NamesFor(map, area.Cells).ToDictionary(pair => pair.Cell, pair => pair.Name);
            var expected = snapshot.TryGetProperty("tacticalCountryNameByH3", out System.Text.Json.JsonElement listed) && listed.ValueKind == System.Text.Json.JsonValueKind.Array
                ? listed.EnumerateArray().ToDictionary(pair => HexCell.Parse(pair[0].GetString()!), pair => pair[1].GetString()!)
                : [];
            Assert.Equal(expected.OrderBy(pair => pair.Key), names.OrderBy(pair => pair.Key));
            compared++;
        }

        Assert.True(compared >= 60, $"Only {compared} battles were compared.");
    }

    /// <summary>Reads a list of cells from the golden file.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the comparison above short.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: The cells, in the file's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="list">The JSON array of cell names.</param>
    private static ImmutableArray<HexCell> Cells(System.Text.Json.JsonElement list) => [.. list.EnumerateArray().Select(item => HexCell.Parse(item.GetString()!))];

    /// <summary>Finds a cell exactly four rings outside the core.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's helper of the same job. Such a cell must not be in the footprint.</para>
    /// <para>When to use: By the first test.</para>
    /// <para>Expected outcome: A cell whose nearest core cell is four steps away.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when there is none.</para>
    /// </remarks>
    /// <param name="core">The core cells.</param>
    private static HexCell FourRingsOutside(ImmutableArray<HexCell> core)
    {
        HashSet<HexCell> coreSet = [.. core];
        HashSet<HexCell> withinThree = [.. core.SelectMany(cell => HexGrid.Disk(cell, 3))];
        HexCell boundary = core.First(cell => HexGrid.Disk(cell, 1).Any(near => !coreSet.Contains(near)));
        return HexGrid.Disk(boundary, 4).First(cell => !withinThree.Contains(cell));
    }
}
