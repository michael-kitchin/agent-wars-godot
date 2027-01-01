using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests where blocks stand on the street grids of whole real maps.</summary>
/// <remarks>
/// <para>Purpose: On the maps with the closest cells, every block stands in the middle of a street square of its cell, one to a square, fits between the streets, is dry and clear of the coin, and touches no other block.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class UrbanSquaresMapTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The shared maps.</param>
    public UrbanSquaresMapTests(MapFixture maps) => _maps = maps;

    /// <summary>One block with its hex and its grid.</summary>
    /// <param name="Spot">The block.</param>
    /// <param name="Hex">The strategic hex.</param>
    /// <param name="Grid">The hex's street grid.</param>
    private sealed record Placed(HintSpot Spot, HexCell Hex, StreetLattice Grid)
    {
        /// <summary>The side of the square that holds the block's long side.</summary>
        public double Side => HintKinds.BlockWidth * Spot.Width;
    }

    /// <summary>Lists every block of a map with no city lost.</summary>
    /// <param name="map">The map.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="spots">The prepared spots.</param>
    private static List<Placed> Blocks(GameMap map, MapSurface surface, UrbanSpots spots)
    {
        List<Placed> placed = [];
        foreach (StrategicHex hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0))
        {
            ImmutableArray<HintSpot> all = spots.Standing(hex.Cell, 0);
            if (!all.IsEmpty)
            {
                StreetLattice grid = StreetLattice.For(map, surface.Frame, hex.Cell, map.Profile.Resolutions.TacticalChildrenOf(hex.Cell), StreetSizes.WorldSpacingShare)!;
                placed.AddRange(all.Select(spot => new Placed(spot, hex.Cell, grid)));
            }
        }

        return placed;
    }

    /// <summary>Says whether two squares overlap, by the separating axes of both.</summary>
    /// <param name="first">One block.</param>
    /// <param name="second">The other.</param>
    private static bool Overlap(Placed first, Placed second)
    {
        double x = second.Spot.Point.X - first.Spot.Point.X;
        double z = second.Spot.Point.Z - first.Spot.Point.Z;
        static double Spread(double yaw, double axis) => Math.Abs(Math.Cos(yaw - axis)) + Math.Abs(Math.Sin(yaw - axis));
        foreach (double yaw in (ReadOnlySpan<double>)[first.Spot.Yaw, first.Spot.Yaw + (Math.PI / 2.0), second.Spot.Yaw, second.Spot.Yaw + (Math.PI / 2.0)])
        {
            double apart = Math.Abs((x * Math.Cos(yaw)) - (z * Math.Sin(yaw)));
            double reach = (first.Side / 2.0 * Spread(first.Spot.Yaw, yaw)) + (second.Side / 2.0 * Spread(second.Spot.Yaw, yaw));
            if (apart >= reach - 1e-12)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Lists the pairs of blocks that overlap, comparing only blocks near each other.</summary>
    /// <param name="blocks">The blocks.</param>
    private static int Overlapping(IReadOnlyList<Placed> blocks)
    {
        var buckets = new Dictionary<(int, int), List<Placed>>();
        int pairs = 0;
        foreach (Placed block in blocks)
        {
            (int column, int row) = ((int)Math.Floor(block.Spot.Point.X), (int)Math.Floor(block.Spot.Point.Z));
            for (int x = column - 1; x <= column + 1; x++)
            {
                for (int z = row - 1; z <= row + 1; z++)
                {
                    pairs += buckets.TryGetValue((x, z), out List<Placed>? near) ? near.Count(other => Overlap(block, other)) : 0;
                }
            }

            if (!buckets.TryGetValue((column, row), out List<Placed>? own))
            {
                buckets[(column, row)] = own = [];
            }

            own.Add(block);
        }

        return pairs;
    }

    /// <summary>Every block stands in a square of its hex's streets, one to a square, between the lines, dry, clear of the coin and apart.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [InlineData("western_europe")]
    [InlineData("northern_europe")]
    [InlineData("eastern_europe")]
    public void BlocksStandOneToASquareBetweenTheStreets(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        MapSurface surface = _maps.MillerSurface(mapId);
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        List<Placed> blocks = Blocks(map, surface, spots);
        ImmutableArray<HintPoint> mesh = HintMeshData.Of(HintKind.Block);

        Assert.NotEmpty(blocks);
        Assert.Equal(0, Overlapping(blocks));
        Assert.All(blocks, block =>
        {
            (double u, double v) = block.Grid.GridOf(block.Spot.Point);
            Assert.Equal(0.5, u - Math.Floor(u), 6);
            Assert.Equal(0.5, v - Math.Floor(v), 6);
            Assert.True(block.Side <= (StreetSizes.BlockFit * block.Grid.Spacing) + 1e-9);
            Assert.Equal(block.Grid.Yaw, block.Spot.Yaw, 9);
            Assert.DoesNotContain(ModelCorners.WaterUnder(surface, block.Spot, block.Side, mesh), share => share >= 64);
            WorldPoint coin = surface.Frame.WorldAt(HexGrid.Center(block.Hex));
            Assert.True(Math.Sqrt(Math.Pow(block.Spot.Point.X - coin.X, 2) + Math.Pow(block.Spot.Point.Z - coin.Z, 2)) >= HintPlacement.FreeRadius);
        });
        Assert.Equal(blocks.Count, blocks.Select(block => (block.Hex, block.Grid.GridOf(block.Spot.Point) is var at ? ((int)Math.Floor(at.U), (int)Math.Floor(at.V)) : default)).Distinct().Count());
        foreach (IGrouping<HexCell, Placed> hex in blocks.GroupBy(block => block.Hex))
        {
            Dictionary<WorldPoint, double> standing = hex.ToDictionary(block => block.Spot.Point, block => block.Spot.Width);
            ImmutableArray<HintSpot> heaps = [.. spots.Fallen(hex.Key, int.MaxValue).Where(heap => standing.ContainsKey(heap.Point))];
            Assert.Equal(standing.Count, heaps.Length);
            Assert.All(heaps, heap => Assert.InRange(heap.Width / standing[heap.Point], HintKinds.RubbleSpread.Low - 1e-9, HintKinds.RubbleSpread.High + 1e-9));
        }
    }
}
