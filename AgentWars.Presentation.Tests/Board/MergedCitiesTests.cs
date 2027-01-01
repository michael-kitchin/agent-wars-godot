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
                if (item.Step <= 4 && item.Built.Length >= 20 && gone >= 0.45 * squares.Length && gone <= 0.55 * squares.Length)
                {
                    Assert.InRange((double)heaps / item.Built.Length, 0.4, 0.6);
                }
            }
        }

        foreach ((int step, (int cases, int past, double worst)) in counts.OrderBy(pair => pair.Key))
        {
            _output.WriteLine($"{mapId} step {step}: {past} of {cases} loss counts past one group, worst {worst:F2}");
            if (step <= 4)
            {
                Assert.True(past <= 0.06 * cases, $"step {step}: {past} of {cases}");
                Assert.True(worst <= 4.0, $"step {step}: {worst}");
            }
            else
            {
                Assert.True(worst <= 1.01, $"step {step}: {worst}");
            }
        }
    }

    /// <summary>A merged block is as high as its tallest standing member times the factor of its highest member's level, and high cores stand far above low fringes.</summary>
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
                    Assert.Equal(factor * standing.Max(square => square.Block!.Scale * square.Block.Height), block.Scale * block.Height, 10);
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
