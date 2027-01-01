using System.Collections.Immutable;
using System.Diagnostics;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests which merged blocks and heaps of real maps show as cities are lost.</summary>
/// <remarks>
/// <para>Purpose: Proves that the share of heaps follows the losses, that a block's height follows its level and that rubble alone lies under the piece.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MergedCitiesTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Where counts are printed.</summary>
    private readonly ITestOutputHelper _output;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The shared maps.</param>
    /// <param name="output">Where counts are printed.</param>
    public MergedCitiesTests(MapFixture maps, ITestOutputHelper output)
    {
        _maps = maps;
        _output = output;
    }

    /// <summary>One hex at one step with what its built groups hold.</summary>
    /// <param name="Hex">The hex.</param>
    /// <param name="Step">The step.</param>
    /// <param name="Cities">The hex's cities.</param>
    /// <param name="Groups">Every group.</param>
    private sealed record Case(HexCell Hex, int Step, int Cities, ImmutableArray<MergedGroup> Groups)
    {
        /// <summary>The built groups.</summary>
        public MergedGroup[] Built { get; } = [.. Groups.Where(group => group.Built)];
    }

    /// <summary>Every hex of a map at every merged step.</summary>
    /// <param name="city">The map.</param>
    private static IEnumerable<Case> Cases(MergedSamples city) =>
        from step in CityMergeScale.Steps.Skip(1)
        from hex in city.Hexes
        select new Case(hex, step, city.Map.Hexes[hex].Infrastructure.UrbanCells, MergedGroupCutter.Cut(city.Surface, city.Spots, hex, step));

    /// <summary>No loss shows no heap, a full one only heaps, each further loss only adds heaps and at most three built groups, and a group falls when it is wholly lost.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [MemberData(nameof(MergedSamples.Maps), MemberType = typeof(MergedSamples))]
    public void HeapsOnlyGrow(string mapId)
    {
        var city = new MergedSamples(_maps, mapId);
        var clock = Stopwatch.StartNew();
        MergedCities merged = MergedCities.Prepare(city.Surface, city.Spots);
        _output.WriteLine($"{mapId}: prepared in {clock.ElapsedMilliseconds} ms");
        foreach (Case item in Cases(city))
        {
            UrbanBlocks before = merged.Blocks(item.Step, item.Hex, 0);
            Assert.Empty(before.Fallen);
            Assert.Equal(item.Built.Length, before.Standing.Length);
            for (int lost = 1; lost <= item.Cities; lost++)
            {
                UrbanBlocks now = merged.Blocks(item.Step, item.Hex, lost);
                Assert.True(before.Fallen.All(now.Fallen.Contains), $"{item.Hex} step {item.Step} lost a heap");
                Assert.InRange(before.Standing.Length - now.Standing.Length, 0, 3);
                foreach (MergedGroup group in item.Built)
                {
                    GroupSquare[] blocks = [.. group.Squares.Where(square => square.Block is not null)];
                    bool shown = now.Standing.Any(block => block.Point == group.Footprint.Center);
                    Assert.NotEqual(shown, now.Fallen.Contains(group.Heap));
                    Assert.True(!blocks.All(square => square.Place < lost) || !shown, $"{item.Hex} step {item.Step} shows a lost group");
                    Assert.True(!blocks.All(square => square.Place >= lost) || shown, $"{item.Hex} step {item.Step} dropped a whole group");
                }

                before = now;
            }

            Assert.Empty(merged.Blocks(item.Step, item.Hex, item.Cities).Standing);
            Assert.Equal(before, merged.Blocks(item.Step, item.Hex, item.Cities));
        }
    }

    /// <summary>The share of heaps among the built groups follows the share of their lost blocks.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [MemberData(nameof(MergedSamples.Maps), MemberType = typeof(MergedSamples))]
    public void TheShareOfHeapsFollowsTheLosses(string mapId)
    {
        var city = new MergedSamples(_maps, mapId);
        MergedCities merged = MergedCities.Prepare(city.Surface, city.Spots);
        Dictionary<int, (int Cases, int Past, double Worst)> counts = [];
        List<double> halves = [];
        foreach (Case item in Cases(city).Where(item => item.Built.Length > 0))
        {
            GroupSquare[] squares = [.. item.Built.SelectMany(group => group.Squares).Where(square => square.Block is not null)];
            for (int lost = 1; lost <= item.Cities; lost++)
            {
                int gone = squares.Count(square => square.Place < lost);
                int heaps = item.Built.Length - merged.Blocks(item.Step, item.Hex, lost).Standing.Length;
                double apart = Math.Abs(heaps - ((double)gone * item.Built.Length / squares.Length));
                (int cases, int past, double worst) = counts.GetValueOrDefault(item.Step);
                counts[item.Step] = (cases + 1, past + (apart > 1.0 + 1e-9 ? 1 : 0), Math.Max(worst, apart));
                if (item.Built.Length >= 20 && gone >= 0.45 * squares.Length && gone <= 0.55 * squares.Length)
                {
                    double share = (double)heaps / item.Built.Length;
                    Assert.InRange(share, 0.3, 0.7);
                    halves.Add(share);
                }
            }
        }

        foreach ((int step, (int cases, int past, double worst)) in counts.OrderBy(pair => pair.Key))
        {
            _output.WriteLine($"{mapId} step {step}: {past} of {cases} loss counts past one group, worst {worst:F2}");
            Assert.True(past <= 0.06 * cases, $"step {step}: {past} of {cases}");
            Assert.True(worst <= 4.2, $"step {step}: {worst}");
        }

        // A half-lost large city looks half lost: nearly so each time, and closely on average.
        Assert.InRange(halves.Average(), 0.45, 0.55);
    }

    /// <summary>A merged block is as high as its tallest standing member times the factor of its highest member's level, but never a slab, and high cores stand far above low fringes.</summary>
    [Fact]
    public void HeightsFollowTheLevels()
    {
        var city = new MergedSamples(_maps, "western_europe");
        MergedCities merged = MergedCities.Prepare(city.Surface, city.Spots);
        foreach (Case item in Cases(city).Where(item => item.Built.Length > 0))
        {
            foreach (int lost in (int[])[0, item.Cities / 2])
            {
                foreach (HintSpot block in merged.Blocks(item.Step, item.Hex, lost).Standing)
                {
                    GroupSquare[] standing = [.. item.Built.Single(group => group.Footprint.Center == block.Point).Squares.Where(square => square.Block is not null && square.Place >= lost)];
                    HintLevel level = standing.Max(square => square.Level);
                    double factor = level == HintLevel.Low ? 0.7 : level == HintLevel.Medium ? 1.0 : 1.35;
                    double shorter = HintKinds.BlockWidth * block.Width * Math.Min(block.StretchX, block.StretchZ);
                    Assert.Equal(Math.Max(factor * standing.Max(square => square.Block!.Scale * square.Block.Height), Math.Min(0.35 * shorter, 0.6)), block.Scale * block.Height, 10);
                    Assert.Equal(level == HintLevel.High ? HintMeshData.SteppedVariant : 0, block.Variant);
                    Assert.True(block.Scale * block.Height < 1.3);
                    Assert.True(block.OnLowestGround);
                }
            }
        }

        foreach (HexCell hex in city.Hexes.OrderByDescending(hex => city.Map.Hexes[hex].Infrastructure.UrbanCells).Take(5))
        {
            ImmutableArray<HintSpot> blocks = merged.Blocks(2, hex, 0).Standing;
            double[] high = [.. blocks.Where(block => block.Variant == HintMeshData.SteppedVariant).Select(block => block.Scale)];
            double[] low = [.. blocks.Where(block => block.Scale < 0.34 * 0.7 + 1e-9).Select(block => block.Scale)];
            Assert.NotEmpty(high);
            Assert.NotEmpty(low);
            Assert.True(high.Average() >= 2.0 * low.Average(), $"{hex}: {high.Average()} against {low.Average()}");
        }
    }

    /// <summary>A spread-out city keeps its outline: at every step most of its blocks are in a group that is drawn.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [MemberData(nameof(MergedSamples.Maps), MemberType = typeof(MergedSamples))]
    public void MostBlocksAreInAGroupThatShows(string mapId)
    {
        var city = new MergedSamples(_maps, mapId);
        foreach (IGrouping<int, Case> step in Cases(city).GroupBy(item => item.Step))
        {
            int blocks = step.Sum(item => item.Groups.Sum(group => group.Squares.Count(square => square.Block is not null)));
            int kept = step.Sum(item => item.Built.Sum(group => group.Squares.Count(square => square.Block is not null)));
            _output.WriteLine($"{mapId} step {step.Key}: {kept} of {blocks} blocks are in a group that shows");
            Assert.True(kept >= 0.7 * blocks, $"step {step.Key}: {kept} of {blocks}");
        }
    }

    /// <summary>The merged rubble of a lost city covers about as much ground as its single heaps, and lies where they do.</summary>
    [Fact]
    public void ALostCityStaysAFieldOfRubble()
    {
        var city = new MergedSamples(_maps, "western_europe");
        MergedCities merged = MergedCities.Prepare(city.Surface, city.Spots);
        foreach (HexCell hex in city.Hexes.OrderByDescending(hex => city.Map.Hexes[hex].Infrastructure.UrbanCells).ThenBy(hex => hex).Take(5))
        {
            StreetLattice grid = city.Grid(hex);
            int cities = city.Map.Hexes[hex].Infrastructure.UrbanCells;
            int reach = (int)(6.0 / grid.Spacing);
            WorldPoint[] points = [.. from column in Enumerable.Range(-reach, 2 * reach) from row in Enumerable.Range(-reach, 2 * reach) select grid.PointAt(column + 0.3, row + 0.6)];
            bool[] single = Covered(points, city.Spots.Fallen(hex, cities));
            foreach (int step in CityMergeScale.Steps.Skip(1))
            {
                bool[] now = Covered(points, merged.Blocks(step, hex, cities).Fallen);
                double size = (double)now.Count(hit => hit) / single.Count(hit => hit);
                double kept = (double)now.Zip(single).Count(pair => pair.First && pair.Second) / single.Count(hit => hit);
                _output.WriteLine($"{hex} step {step}: {size:F2} of the ground, {kept:F2} of the same places");
                Assert.InRange(size, 0.6, 1.4);
                Assert.True(kept >= 0.45, $"{hex} step {step}: {kept}");
            }
        }
    }

    /// <summary>Says which points lie under a heap, by the triangles of its model.</summary>
    /// <param name="points">The points.</param>
    /// <param name="heaps">The heaps.</param>
    private static bool[] Covered(WorldPoint[] points, ImmutableArray<HintSpot> heaps)
    {
        List<WorldPoint[]> triangles = [];
        foreach (HintSpot heap in heaps)
        {
            double width = HintKinds.BlockWidth * heap.Width;
            (double cosine, double sine) = (Math.Cos(heap.Yaw), Math.Sin(heap.Yaw));
            triangles.AddRange(HintMeshData.Rubble(heap.Variant).Select(corner =>
            {
                (double x, double z) = (corner.X * width * heap.StretchX, corner.Z * width * heap.StretchZ);
                return new WorldPoint(heap.Point.X + (x * cosine) + (z * sine), heap.Point.Z - (x * sine) + (z * cosine));
            }).Chunk(3));
        }

        static double Side(WorldPoint point, WorldPoint from, WorldPoint to) => ((point.X - to.X) * (from.Z - to.Z)) - ((from.X - to.X) * (point.Z - to.Z));
        return
        [
            .. points.Select(point => triangles.Any(corners =>
            {
                double[] sides = [Side(point, corners[0], corners[1]), Side(point, corners[1], corners[2]), Side(point, corners[2], corners[0])];
                return sides.All(side => side >= 0.0) || sides.All(side => side <= 0.0);
            })),
        ];
    }

    /// <summary>Merged heaps lie under the piece where cells are lost, and no merged block has its middle there.</summary>
    [Fact]
    public void OnlyRubbleLiesUnderThePiece()
    {
        var city = new MergedSamples(_maps, "western_europe");
        MergedCities merged = MergedCities.Prepare(city.Surface, city.Spots);
        Dictionary<int, int> under = CityMergeScale.Steps.Skip(1).ToDictionary(step => step, _ => 0);
        foreach (Case item in Cases(city))
        {
            WorldPoint coin = city.Surface.Frame.WorldAt(HexGrid.Center(item.Hex));
            bool Under(HintSpot spot) => Math.Sqrt(Math.Pow(spot.Point.X - coin.X, 2) + Math.Pow(spot.Point.Z - coin.Z, 2)) < HintPlacement.FreeRadius;
            Assert.DoesNotContain(merged.Blocks(item.Step, item.Hex, 0).Standing, Under);
            under[item.Step] += merged.Blocks(item.Step, item.Hex, item.Cities).Fallen.Count(Under);
        }

        Assert.All(under.Values, count => Assert.True(count > 0));
    }
}
