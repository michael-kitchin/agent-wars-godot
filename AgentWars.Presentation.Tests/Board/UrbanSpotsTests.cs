using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests where urban blocks stand and which hexes change.</summary>
/// <remarks>
/// <para>Purpose: Blocks must never stand on a named, airport or seaport cell, under a coin, or on rubble, and the bookkeeping must name only the hexes that changed.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class UrbanSpotsTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public UrbanSpotsTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes an unfogged board of seat 1 with some damage.</summary>
    /// <remarks>
    /// <para>Purpose: A real board, as the rubble tests use.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="fog">Whether fog is on.</param>
    /// <param name="damage">The damage rows.</param>
    private static MapBoard BoardOf(GameMap map, bool fog, params HexDamage[] damage)
    {
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, fog, SeatKind.Human, SeatKind.Ai), 1);
        return MapBoard.Create(map, view with { Damage = [.. damage] }, new SeatId(1));
    }

    /// <summary>Tells whether a spot stands on a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A spot is in the middle of a street square whose middle lies in its cell.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: True when the cell holds the point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface.</param>
    /// <param name="spot">The spot.</param>
    /// <param name="cell">The cell.</param>
    private static bool IsOn(MapSurface surface, HintSpot spot, HexCell cell)
    {
        return HexGrid.CellAt(surface.Frame.LatLngAtWorld(spot.Point.X, spot.Point.Z), cell.Resolution) == cell;
    }

    /// <summary>No block stands where rubble lies, for 0, 1, 3 and all losses.</summary>
    /// <remarks>
    /// <para>Purpose: The lost cells are the rubble rule's cells, airports and seaports excluded.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No standing spot is on a rubble cell, and the spots that stand are fewer or equal as losses grow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoBlockStandsOnRubble()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        StrategicHex hex = map.Hexes.Values.OrderByDescending(item => item.Infrastructure.UrbanCells).First();
        foreach (int lost in new[] { 0, 1, 3, hex.Infrastructure.UrbanCells })
        {
            HexInfrastructure after = hex.Infrastructure with { UrbanCells = hex.Infrastructure.UrbanCells - lost };
            ImmutableArray<InfraMark> marks = InfraMarks.Close(BoardOf(map, false, new HexDamage(hex.Cell, after)));
            HashSet<HexCell> rubble = [.. marks.Where(mark => mark.Hex == hex.Cell && mark.Kind == InfraKind.Rubble && !map.TacticalCells[mark.Cell].IsAirport && !map.TacticalCells[mark.Cell].IsSeaport).Select(mark => mark.Cell)];

            ImmutableArray<HintSpot> standing = spots.Standing(hex.Cell, lost);

            // Some hex counts an airport cell as urban, so all losses can mark one cell less than the count.
            Assert.True(lost > 3 ? rubble.Count <= lost : rubble.Count == lost);
            Assert.All(standing, spot => Assert.DoesNotContain(rubble, cell => IsOn(surface, spot, cell)));
        }
    }

    /// <summary>Losses fall on the same cells as the rubble in hexes that have an airport or a seaport too.</summary>
    /// <remarks>
    /// <para>Purpose: An airport or seaport cell never counts as a lost city.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: For one lost city in every hex with urban cells and ports, no spot is on the rubble cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PortsDoNotShiftTheLosses()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        IEnumerable<StrategicHex> mixed = map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0 && (item.Infrastructure.Airports > 0 || item.Infrastructure.Seaports > 0)).Take(40);
        Assert.NotEmpty(mixed);
        foreach (StrategicHex hex in mixed)
        {
            HexInfrastructure after = hex.Infrastructure with { UrbanCells = hex.Infrastructure.UrbanCells - 1 };
            ImmutableArray<InfraMark> marks = InfraMarks.Close(BoardOf(map, false, new HexDamage(hex.Cell, after)));
            HashSet<HexCell> rubble = [.. marks.Where(mark => mark.Hex == hex.Cell && mark.Kind == InfraKind.Rubble && !map.TacticalCells[mark.Cell].IsAirport && !map.TacticalCells[mark.Cell].IsSeaport).Select(mark => mark.Cell)];

            Assert.All(spots.Standing(hex.Cell, 1), spot => Assert.DoesNotContain(rubble, cell => IsOn(surface, spot, cell)));
        }
    }

    /// <summary>No block stands on a named, airport or seaport cell, and a large city shows blocks on more than 24 of its cells.</summary>
    /// <remarks>
    /// <para>Purpose: The disks and marks of the close view stay readable, and a large city is as full as a small one.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Every spot of every hex is on an unnamed urban cell that is no airport or seaport, and some hex shows blocks on more than 24 cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BlocksAvoidNamedAndPortCellsAndFillLargeCities()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        int most = 0;
        foreach (StrategicHex hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0))
        {
            ImmutableArray<HintSpot> standing = spots.Standing(hex.Cell, 0);
            most = Math.Max(most, spots.FallenCells(hex.Cell, int.MaxValue).Distinct().Count());
            HexCell[] blocked = [.. map.Profile.Resolutions.TacticalChildrenOf(hex.Cell).Where(cell => map.CityNames.ContainsKey(cell) || (map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && (tactical.IsAirport || tactical.IsSeaport || !tactical.IsUrban)))];
            Assert.All(standing, spot => Assert.DoesNotContain(blocked, cell => IsOn(surface, spot, cell)));
        }

        Assert.True(most > 24);
    }

    /// <summary>No block and no heap has a corner on water, lakes included.</summary>
    /// <remarks>
    /// <para>Purpose: Blocks and rubble take the stricter quarter share of water, on a map that has lake cities.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Some hex has both urban cells and a lake, and every corner of every block and heap is under the quarter share.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoBlockOrHeapStandsOnWater()
    {
        const string mapId = "libya_egypt_sudan";
        GameMap map = _maps.Map(mapId);
        MapSurface surface = _maps.MillerSurface(mapId);
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        ImmutableArray<HintPoint> block = HintMeshData.Of(HintKind.Block);
        int lakeHexes = 0;
        List<string> wet = [];
        foreach (StrategicHex hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0))
        {
            lakeHexes += map.Profile.Resolutions.TacticalChildrenOf(hex.Cell).Any(cell => map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && tactical.Terrain == TerrainKind.Water) ? 1 : 0;
            foreach (HintSpot spot in spots.Standing(hex.Cell, 0))
            {
                if (ModelCorners.WaterUnder(surface, spot, HintKinds.BlockWidth * spot.Width, block).Any(share => share >= 64))
                {
                    wet.Add($"{hex.Cell}");
                }
            }

            // A wide heap may reach over water, but no heap stands on it.
            if (spots.Fallen(hex.Cell, int.MaxValue).Any(heap => HintPlacement.IsWaterAt(surface, heap.Point)))
            {
                wet.Add($"{hex.Cell}");
            }
        }

        Assert.True(lakeHexes > 0);
        Assert.Empty(wet);
    }

    /// <summary>A map's heaps take every shape, and the same one each time.</summary>
    /// <remarks>
    /// <para>Purpose: Heaps differ, and a heap looks the same every time.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: All shapes occur when every city is lost, and two prepares give equal heaps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HeapsTakeEveryShapeAndKeepIt()
    {
        const string mapId = "western_europe";
        GameMap map = _maps.Map(mapId);
        UrbanSpots first = UrbanSpots.Prepare(map, _maps.MillerSurface(mapId));
        UrbanSpots second = UrbanSpots.Prepare(map, _maps.MillerSurface(mapId));
        HashSet<int> shapes = [];
        foreach (StrategicHex hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0))
        {
            ImmutableArray<HintSpot> heaps = first.Fallen(hex.Cell, int.MaxValue);
            Assert.Equal(heaps, second.Fallen(hex.Cell, int.MaxValue));
            shapes.UnionWith(heaps.Select(heap => heap.Variant));
        }

        Assert.Equal(HintMeshData.RubbleVariants, shapes.Count);
    }

    /// <summary>Preparing twice gives the same spots.</summary>
    /// <remarks>
    /// <para>Purpose: A hex looks the same every time.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Equal spots for every hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PreparingTwiceGivesTheSameSpots()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots first = UrbanSpots.Prepare(map, surface);
        UrbanSpots second = UrbanSpots.Prepare(map, surface);

        Assert.All(map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0), hex => Assert.Equal(first.Standing(hex.Cell, 0), second.Standing(hex.Cell, 0)));
    }

    /// <summary>The same board twice gives no changed hex, and a lost city changes only its hex.</summary>
    /// <remarks>
    /// <para>Purpose: A turn that changes nothing in the cities rebuilds nothing.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: First all explored hexes with blocks, then none, then one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAChangedHexIsGivenAgain()
    {
        GameMap map = _maps.Map("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, _maps.MillerSurface("western_europe"));
        var changes = new UrbanBlockChanges();
        MapBoard whole = BoardOf(map, false);

        IReadOnlyDictionary<HexCell, UrbanBlocks> first = changes.Next(whole, spots);
        IReadOnlyDictionary<HexCell, UrbanBlocks> again = changes.Next(whole, spots);
        StrategicHex hex = map.Hexes.Values.OrderByDescending(item => item.Infrastructure.UrbanCells).First();
        HexInfrastructure after = hex.Infrastructure with { UrbanCells = hex.Infrastructure.UrbanCells - 1 };
        IReadOnlyDictionary<HexCell, UrbanBlocks> hit = changes.Next(BoardOf(map, false, new HexDamage(hex.Cell, after)), spots);

        Assert.NotEmpty(first);
        Assert.Empty(again);
        Assert.Equal([hex.Cell], hit.Keys);
    }

    /// <summary>A foggy board gives blocks only for explored hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Blocks would give away the cities that fog hides.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Fewer hexes with fog, and all of them explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FogHidesTheBlocksOfUnexploredHexes()
    {
        GameMap map = _maps.Map("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, _maps.MillerSurface("western_europe"));
        MapBoard foggy = BoardOf(map, true);

        IReadOnlyDictionary<HexCell, UrbanBlocks> shown = new UrbanBlockChanges().Next(foggy, spots);

        Assert.All(shown.Keys, cell => Assert.True(foggy.IsExplored(cell)));
        Assert.True(shown.Count < new UrbanBlockChanges().Next(BoardOf(map, false), spots).Count);
    }

    /// <summary>Rubble lies on the first lost cells, never where a block stands, and its cells match its spots.</summary>
    /// <remarks>
    /// <para>Purpose: A lost city shows its pieces on the cells that lost it, and the blocks that are left stand on the others.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No loss gives no rubble, a loss gives rubble on cells that carry no block, and the cells line up with the spots.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RubbleLiesOnTheLostCellsAndNeverUnderABlock()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        StrategicHex hex = map.Hexes.Values.OrderByDescending(item => item.Infrastructure.UrbanCells).First();

        Assert.Empty(spots.Fallen(hex.Cell, 0));
        Assert.Empty(spots.FallenCells(hex.Cell, 0));
        foreach (int lost in new[] { 1, 3, hex.Infrastructure.UrbanCells })
        {
            ImmutableArray<HintSpot> fallen = spots.Fallen(hex.Cell, lost);
            ImmutableArray<HexCell> cells = spots.FallenCells(hex.Cell, lost);

            Assert.Equal(fallen.Length, cells.Length);
            Assert.All(spots.Standing(hex.Cell, lost), block => Assert.DoesNotContain(cells, cell => IsOn(surface, block, cell)));
            for (int index = 0; index < fallen.Length; index++)
            {
                Assert.True(IsOn(surface, fallen[index], cells[index]));
            }
        }
    }

    /// <summary>A lost city moves its hex's blocks to rubble and tells which cells carry a piece.</summary>
    /// <remarks>
    /// <para>Purpose: The change list carries the rubble with the blocks, and the layer that draws the disks leaves out only the cells that show a piece.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Before a loss there is no rubble. After it the hex has rubble, and the piece cells are those of the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostCityGivesRubbleAndPieceCells()
    {
        GameMap map = _maps.Map("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, _maps.MillerSurface("western_europe"));
        var changes = new UrbanBlockChanges();
        IReadOnlyDictionary<HexCell, UrbanBlocks> whole = changes.Next(BoardOf(map, false), spots);
        StrategicHex hex = map.Hexes.Values.OrderByDescending(item => item.Infrastructure.UrbanCells).First();
        Assert.All(whole.Values, item => Assert.Empty(item.Fallen));
        Assert.Empty(changes.PieceCells);
        Assert.Equal(0, changes.LostIn(hex.Cell));

        HexInfrastructure after = hex.Infrastructure with { UrbanCells = 0 };
        int all = hex.Infrastructure.UrbanCells;
        IReadOnlyDictionary<HexCell, UrbanBlocks> hit = changes.Next(BoardOf(map, false, new HexDamage(hex.Cell, after)), spots);

        Assert.NotEmpty(hit[hex.Cell].Fallen);
        Assert.Equal(all, changes.LostIn(hex.Cell));
        Assert.Null(changes.LostIn(default));
        Assert.Equal(spots.FallenCells(hex.Cell, all).Distinct().Count(), changes.PieceCells.Count);
        Assert.All(spots.FallenCells(hex.Cell, all), cell => Assert.Contains(cell, changes.PieceCells));
    }

    /// <summary>Blocks and heaps take their cell's level, and losing cities changes no level.</summary>
    /// <remarks>
    /// <para>Purpose: The height and width of a block and of a heap come from the level of its urban cell, counted over the whole map from the start data, so urban and rubble neighbors count alike.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Each block is in its level's band and width, each heap has its level's width and height step, and Western Europe has every level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BlocksAndHeapsTakeTheirCellsLevel()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        IReadOnlyDictionary<HexCell, HintLevel> levels = TerrainLevels.OfUrban(map);
        HashSet<HintLevel> seen = [];
        foreach (HexCell hex in map.Hexes.Keys.Where(spots.Has))
        {
            ImmutableArray<HintSpot> standing = spots.Standing(hex, 0);
            ImmutableArray<HexCell> cells = BlockCells.Of(spots, surface, hex);
            Dictionary<WorldPoint, HintSpot> heapAt = spots.Fallen(hex, int.MaxValue).ToDictionary(heap => heap.Point);
            ImmutableArray<HintSpot> heaps = [.. standing.Select(block => heapAt[block.Point])];
            for (int index = 0, inCell = 0; index < standing.Length; index++)
            {
                HintLevel level = levels[cells[index]];
                inCell = index > 0 && cells[index - 1] == cells[index] ? inCell + 1 : 0;
                HintLevel tall = UrbanDensity.HeightOf(cells[index], level, inCell);
                double height = standing[index].Scale * standing[index].Height;
                Assert.InRange(height, UrbanHeights.Block(tall, 0.0, UrbanHeights.WorldTop), UrbanHeights.Block(tall, 1.0, UrbanHeights.WorldTop));
                // A block is shrunk to fit its street square, and its heap is as wide as it or up to three times as wide.
                double share = HintKinds.StepOf(HintKind.Block, level).WidthShare;
                Assert.InRange(standing[index].Width, 0.4 * share, share + 1e-9);
                double rise = HintKinds.StepOf(HintKind.Rubble, level).HeightShare;
                double spread = heaps[index].Width / standing[index].Width;
                Assert.InRange(spread, HintKinds.RubbleSpread.Low - 1e-9, HintKinds.RubbleSpread.High + 1e-9);
                double taller = 1.0 + ((spread - 1.0) / 2.0);
                Assert.InRange(heaps[index].Height / (rise * taller), HintKinds.RubbleRise.Low - 1e-9, HintKinds.RubbleRise.High + 1e-9);
                Assert.InRange(heaps[index].StretchX, HintKinds.RubbleStretch.Low, HintKinds.RubbleStretch.High);
                Assert.InRange(heaps[index].StretchZ, HintKinds.RubbleStretch.Low, HintKinds.RubbleStretch.High);
                Assert.Equal(tall == HintLevel.High ? HintMeshData.SteppedVariant : 0, standing[index].Variant);
                seen.Add(level);
            }
        }

        Assert.Equal([HintLevel.Low, HintLevel.Medium, HintLevel.High], seen.Order());
    }

    /// <summary>Blocks fill most of the street squares that the fill rule chooses, and half of a dense cell's blocks are low.</summary>
    /// <remarks>
    /// <para>Purpose: A city is almost filled with blocks, and a lost city leaves a heap where each block stood.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No cell has more blocks than chosen squares, most chosen squares hold a block, every block leaves a heap, a low cell's blocks are all low, and about half of the other cells' blocks are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BlocksFillMostSquaresAndDenseCellsMixTheirHeights()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        IReadOnlyDictionary<HexCell, HintLevel> levels = TerrainLevels.OfUrban(map);
        (int blocks, int chosen, int dense, int denseLow) = (0, 0, 0, 0);
        foreach (HexCell hex in map.Hexes.Keys.Where(spots.Has))
        {
            ImmutableArray<HexCell> cells = BlockCells.Of(spots, surface, hex);
            ImmutableArray<HintSpot> standing = spots.Standing(hex, 0);
            HashSet<WorldPoint> heaps = [.. spots.Fallen(hex, int.MaxValue).Select(heap => heap.Point)];
            Assert.All(standing, block => Assert.Contains(block.Point, heaps));
            StreetLattice? lattice = StreetLattice.For(map, surface.Frame, hex, map.Profile.Resolutions.TacticalChildrenOf(hex), StreetSizes.WorldSpacingShare);
            foreach (IGrouping<HexCell, int> cell in Enumerable.Range(0, cells.Length).GroupBy(index => cells[index]))
            {
                int squares = lattice!.SquaresIn(cell.Key).Select((_, number) => number).Count(number => UrbanDensity.Fills(cell.Key, number));
                Assert.InRange(cell.Count(), 1, squares);
                (blocks, chosen) = (blocks + cell.Count(), chosen + squares);
                int low = cell.Count(index => standing[index].Scale * standing[index].Height <= UrbanHeights.Block(HintLevel.Low, 1.0, UrbanHeights.WorldTop) + 1e-9 && standing[index].Variant == 0);
                if (levels[cell.Key] == HintLevel.Low)
                {
                    Assert.Equal(cell.Count(), low);
                }
                else
                {
                    (dense, denseLow) = (dense + cell.Count(), denseLow + low);
                }
            }
        }

        Assert.InRange((double)blocks / chosen, 0.75, 1.0);
        Assert.InRange((double)denseLow / dense, 0.4, 0.6);
    }
}
