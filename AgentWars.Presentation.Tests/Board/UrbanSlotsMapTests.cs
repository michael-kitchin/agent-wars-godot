using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the places of the blocks over whole real maps.</summary>
/// <remarks>
/// <para>Purpose: On the maps with the closest cells, no two blocks' squares overlap, no block or heap is on water or under a coin, the narrowing holds and the scramble is real.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class UrbanSlotsMapTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The shared maps.</param>
    public UrbanSlotsMapTests(MapFixture maps) => _maps = maps;

    /// <summary>One block with its hex and its cell.</summary>
    /// <param name="Spot">The block.</param>
    /// <param name="Site">The cell's site.</param>
    private sealed record Placed(HintSpot Spot, SlotSite Site)
    {
        /// <summary>The block's square.</summary>
        public SlotSquare Square => new(Spot.Point, Spot.Yaw, HintKinds.BlockWidth * Spot.Width);
    }

    /// <summary>Lists the sites of every urban cell that is no port.</summary>
    /// <param name="map">The map.</param>
    /// <param name="frame">The frame.</param>
    private static Dictionary<HexCell, List<SlotSite>> Sites(GameMap map, SurfaceFrame frame)
    {
        IReadOnlyDictionary<HexCell, HintLevel> levels = TerrainLevels.OfUrban(map);
        return map.Hexes.Values.Where(hex => hex.Infrastructure.UrbanCells > 0).ToDictionary(
            hex => hex.Cell,
            hex => map.Profile.Resolutions.TacticalChildrenOf(hex.Cell)
                .Where(cell => map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && tactical.IsUrban && !tactical.IsAirport && !tactical.IsSeaport)
                .Select(cell => UrbanSlots.SiteOf(frame, cell, hex.Cell, HintKinds.BlockWidth * HintKinds.StepOf(HintKind.Block, levels[cell]).WidthShare))
                .ToList());
    }

    /// <summary>Lists every block that any number of losses can leave standing, with its cell.</summary>
    /// <param name="map">The map.</param>
    /// <param name="spots">The prepared spots.</param>
    /// <param name="sites">The sites of the map.</param>
    private static List<Placed> Blocks(GameMap map, UrbanSpots spots, Dictionary<HexCell, List<SlotSite>> sites)
    {
        List<Placed> placed = [];
        foreach ((HexCell hex, List<SlotSite> cells) in sites)
        {
            HashSet<HintSpot> all = [];
            for (int lost = 0; lost <= map.Hexes[hex].Infrastructure.UrbanCells; lost += UrbanSpots.MostPerHex)
            {
                all.UnionWith(spots.Standing(hex, lost));
            }

            placed.AddRange(all.Select(spot => new Placed(spot, cells.MinBy(site => Math.Pow(site.Center.X - spot.Point.X, 2) + Math.Pow(site.Center.Z - spot.Point.Z, 2))!)));
        }

        return placed;
    }

    /// <summary>Lists the pairs of squares that overlap, comparing only squares near each other.</summary>
    /// <param name="squares">The squares.</param>
    private static int Overlapping(IReadOnlyList<SlotSquare> squares)
    {
        var buckets = new Dictionary<(int, int), List<SlotSquare>>();
        int pairs = 0;
        foreach (SlotSquare square in squares)
        {
            (int column, int row) = ((int)Math.Floor(square.Center.X), (int)Math.Floor(square.Center.Z));
            for (int x = column - 1; x <= column + 1; x++)
            {
                for (int z = row - 1; z <= row + 1; z++)
                {
                    pairs += buckets.TryGetValue((x, z), out List<SlotSquare>? near) ? near.Count(other => UrbanSlots.Overlap(square, other, 0.0, 0.0)) : 0;
                }
            }

            if (!buckets.TryGetValue((column, row), out List<SlotSquare>? own))
            {
                buckets[(column, row)] = own = [];
            }

            own.Add(square);
        }

        return pairs;
    }

    /// <summary>No two blocks overlap, and each is dry, clear of the coin, no wider than its cell allows and often off its middle.</summary>
    /// <remarks>
    /// <para>Purpose: The promises of the slots, on maps whose cells are closest.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No overlap, no water, no block under a coin, no block over the width cap, at least a tenth off their middles, and heaps that lie where their blocks stood.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    [Theory]
    [InlineData("western_europe")]
    [InlineData("northern_europe")]
    [InlineData("eastern_europe")]
    public void BlocksStandApartOnLandInTheirCells(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        MapSurface surface = _maps.MillerSurface(mapId);
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        Dictionary<HexCell, List<SlotSite>> sites = Sites(map, surface.Frame);
        List<Placed> blocks = Blocks(map, spots, sites);
        ImmutableArray<HintPoint> mesh = HintMeshData.Of(HintKind.Block);

        Assert.NotEmpty(blocks);
        Assert.Equal(0, Overlapping([.. blocks.Select(block => block.Square)]));
        Assert.All(blocks, block =>
        {
            Assert.DoesNotContain(ModelCorners.WaterUnder(surface, block.Spot, block.Square.Side, mesh), share => share >= 64);
            WorldPoint coin = surface.Frame.WorldAt(HexGrid.Center(block.Site.Hex));
            Assert.True(Math.Sqrt(Math.Pow(block.Spot.Point.X - coin.X, 2) + Math.Pow(block.Spot.Point.Z - coin.Z, 2)) >= HintPlacement.FreeRadius);
            Assert.True(block.Square.Side <= block.Site.Width + 1e-9);
        });
        Assert.True(blocks.Count(block => block.Spot.Point != block.Site.Center) * 10 >= blocks.Count);
        foreach (HexCell hex in sites.Keys)
        {
            Assert.All(spots.Fallen(hex, int.MaxValue), heap =>
            {
                HashSet<(WorldPoint, double, double)> standing = [.. blocks.Where(block => block.Site.Hex == hex).Select(block => (block.Spot.Point, block.Spot.Yaw, block.Spot.Width))];
                Assert.Contains((heap.Point, heap.Yaw, heap.Width), standing);
            });
        }
    }

    /// <summary>The center squares of a whole map, lined up with the lattice, never overlap.</summary>
    /// <remarks>
    /// <para>Purpose: A cell that finds no clear candidate takes its center square, so that guarantee must hold.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No two overlap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    [Theory]
    [InlineData("western_europe")]
    [InlineData("northern_europe")]
    [InlineData("eastern_europe")]
    public void TheFallbackSquaresNeverOverlap(string mapId)
    {
        SurfaceFrame frame = _maps.MillerSurface(mapId).Frame;
        List<SlotSquare> squares = [.. Sites(_maps.Map(mapId), frame).Values.SelectMany(sites => sites).Select(site => new SlotSquare(site.Center, site.LatticeTurn, site.Width))];

        Assert.Equal(0, Overlapping(squares));
    }

    /// <summary>Northern Europe's close cells narrow some blocks.</summary>
    [Fact]
    public void TheCloseCellsOfNorthernEuropeNarrowBlocks()
    {
        GameMap map = _maps.Map("northern_europe");
        Dictionary<HexCell, List<SlotSite>> sites = Sites(map, _maps.MillerSurface("northern_europe").Frame);
        IReadOnlyDictionary<HexCell, HintLevel> levels = TerrainLevels.OfUrban(map);

        Assert.Contains(sites.Values.SelectMany(list => list), site => site.Width < HintKinds.BlockWidth * HintKinds.StepOf(HintKind.Block, levels[site.Cell]).WidthShare);
    }
}
