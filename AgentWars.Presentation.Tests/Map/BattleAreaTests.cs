using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the cells and the surface of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the pipeline's battle footprint test, checks the cells of the steep and flat test hexes, builds the surface of a hex beside 180 degrees and of a polar hex, and checks that every boundary point of every battle cell of each Western Europe hex has battle-level tiles.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleAreaTests
{
    /// <summary>The shared loader of maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loads each map once.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The fixture that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapFixture _maps;

    /// <summary>The test output.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the counts that the documents quote.</para>
    /// <para>When to use: By the checks.</para>
    /// <para>Expected outcome: The writer that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ITestOutputHelper _output;

    /// <summary>Takes the shared fixture and the test output.</summary>
    /// <remarks>
    /// <para>Purpose: Lets xunit pass the collection fixture and the output.</para>
    /// <para>When to use: Called by xunit.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    /// <param name="output">The test output.</param>
    public BattleAreaTests(MapFixture maps, ITestOutputHelper output) => (_maps, _output) = (maps, output);

    /// <summary>The pipeline's cases: a hex with its neighbours has 607 cells and a lone hex 343.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>test_battle_footprint.py</c>.</para>
    /// <para>When to use: Run after a change to the area rule.</para>
    /// <para>Expected outcome: The same counts, and an error for an unknown hex or a resolution that is not finer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MatchesThePipelineCases()
    {
        var hex = HexCell.Parse("831f80fffffffff");
        HashSet<HexCell> withNeighbours = [.. HexGrid.Disk(hex, 1)];
        Assert.Equal(607, BattleArea.CellsFor(hex, withNeighbours, 6).Length);
        Assert.Equal(343, BattleArea.Core(hex, 6).Length);
        Assert.Equal(343, BattleArea.CellsFor(hex, new HashSet<HexCell> { hex }, 6).Length);
        Assert.Throws<ArgumentException>(() => BattleArea.CellsFor(hex, new HashSet<HexCell>(), 6));
        Assert.Throws<ArgumentException>(() => BattleArea.CellsFor(hex, new HashSet<HexCell> { hex }, 3));
        Assert.Equal(BattleArea.CellsFor(hex, withNeighbours, 6), BattleArea.CellsFor(hex, withNeighbours, 6));
    }

    /// <summary>The steep and flat test hexes of both maps have their cells, sorted, with all children.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the sizes of the battles that the screenshots use.</para>
    /// <para>When to use: Run after a change to the area rule.</para>
    /// <para>Expected outcome: Every cell sorted, every child present, and the margin larger than the core.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    /// <param name="steep">The steep hex.</param>
    /// <param name="flat">The flat hex.</param>
    [Theory]
    [InlineData("western_europe", "831f9dfffffffff", "831969fffffffff")]
    [InlineData("global", "813c3ffffffffff", "816abffffffffff")]
    public void TestHexesHaveTheirCells(string mapId, string steep, string flat)
    {
        GameMap map = _maps.Map(mapId);
        foreach (string text in new[] { steep, flat })
        {
            var hex = HexCell.Parse(text);
            var cells = BattleArea.CellsFor(hex, map);
            var core = BattleArea.Core(hex, map.Profile.Resolutions.Tactical);
            Assert.Equal(cells.OrderBy(cell => cell.ToString(), StringComparer.Ordinal), cells);
            Assert.All(core, cell => Assert.Contains(cell, cells));
            Assert.True(cells.Length > core.Length);
            Assert.Equal(7 * 7 * 7, core.Length);
        }
    }

    /// <summary>The surface of a hex beside 180 degrees and of a polar hex builds, and every cell has texels.</summary>
    /// <remarks>
    /// <para>Purpose: Battles use an azimuthal frame, which needs no special case at 180 degrees or at a pole.</para>
    /// <para>When to use: Run after a change to the battle surface.</para>
    /// <para>Expected outcome: Every cell of each surface has at least one texel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SurfacesBuildBesideTheAntimeridianAndAtAPole()
    {
        GameMap map = _maps.Map("global");
        using ElevationPack pack = ElevationPack.Open(AgentWars.Core.Tests.Support.PackFolder.Root(), "global");
        HexCell beside = map.Hexes.Keys.OrderBy(cell => Math.Abs(Math.Abs(HexGrid.Center(cell).Longitude) - 179.9)).First();
        HexCell polar = map.Hexes.Keys.OrderByDescending(cell => Math.Abs(HexGrid.Center(cell).Latitude)).First();
        Assert.True(Math.Abs(HexGrid.Center(polar).Latitude) > 80.0);
        foreach (HexCell hex in new[] { beside, polar })
        {
            MapSurface surface = BattleSurface.Build(map, pack, hex, CancellationToken.None);
            HashSet<int> seen = [];
            for (int row = 0; row < surface.Frame.Rows; row++)
            {
                for (int column = 0; column < surface.Frame.Columns; column++)
                {
                    seen.Add(surface.CellNumberAt(column, row));
                }
            }

            Assert.Equal(surface.Cells.Length, seen.Count(number => number > 0));
            Assert.False(surface.Frame.Wraps);
        }
    }

    /// <summary>Every boundary point of every battle cell of each Western Europe hex has battle-level tiles.</summary>
    /// <remarks>
    /// <para>Purpose: The fallback to the strategic level is only for corners of the margin, so a hex of the map never loses its battle detail.</para>
    /// <para>When to use: Run after a change to the pipeline's coverage or the tiles.</para>
    /// <para>Expected outcome: No missing tile for the core cells of any hex, and a count of how many margin points had to fall back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattleTilesCoverEveryCellOfEveryHex()
    {
        GameMap map = _maps.Map("western_europe");
        using ElevationPack pack = ElevationPack.Open(AgentWars.Core.Tests.Support.PackFolder.Root(), "western_europe");
        int zoom = pack.Manifest.BattleZoom;
        int missingCore = 0;
        int missingMargin = 0;
        int points = 0;
        foreach (HexCell hex in map.Hexes.Keys)
        {
            HashSet<HexCell> core = [.. BattleArea.Core(hex, map.Profile.Resolutions.Tactical)];
            foreach (HexCell cell in BattleArea.CellsFor(hex, map))
            {
                foreach (LatLng corner in HexGrid.Boundary(cell))
                {
                    points++;
                    if (pack.TileAt(TileAt(corner, zoom)) is null)
                    {
                        _ = core.Contains(cell) ? missingCore++ : missingMargin++;
                    }
                }
            }
        }

        _output.WriteLine($"battle tiles: {points} boundary points, {missingCore} missing in core cells, {missingMargin} missing in margin cells");
        Assert.Equal(0, missingCore);
        Assert.True(missingMargin < points / 100);
    }

    /// <summary>Gives the tile that holds a point at a zoom.</summary>
    /// <remarks>
    /// <para>Purpose: Web Mercator tile math, as the pipeline writes the tiles.</para>
    /// <para>When to use: By <see cref="BattleTilesCoverEveryCellOfEveryHex"/>.</para>
    /// <para>Expected outcome: A tile address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point.</param>
    /// <param name="zoom">The zoom.</param>
    private static TileAddress TileAt(LatLng point, int zoom)
    {
        double scale = Math.Pow(2, zoom);
        double x = (point.Longitude + 180.0) / 360.0 * scale;
        double y = (1.0 - (Math.Asinh(Math.Tan(point.Latitude * Math.PI / 180.0)) / Math.PI)) / 2.0 * scale;
        return new TileAddress(zoom, (int)Math.Floor(x), (int)Math.Floor(y));
    }
}
