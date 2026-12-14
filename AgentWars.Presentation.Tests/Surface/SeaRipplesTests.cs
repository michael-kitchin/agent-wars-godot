using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the strength of the sea's ripples and their noise picture.</summary>
/// <remarks>
/// <para>Purpose: The wide view has no ripples and every region opens with them, and the picture is the same everywhere and joins at its edges.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class SeaRipplesTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public SeaRipplesTests(MapFixture maps) => _maps = maps;

    /// <summary>The strength is full, falls evenly and ends.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the three parts of the curve.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 1 at 0.6 of the largest distance, 0.5 at 0.675, 0 at 0.75 and beyond, and 0 for a bad largest distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStrengthIsFullFallsAndEnds()
    {
        Assert.Equal(1.0, SeaRipples.Strength(20.0, 100.0));
        Assert.Equal(1.0, SeaRipples.Strength(60.0, 100.0));
        Assert.Equal(0.5, SeaRipples.Strength(67.5, 100.0), 9);
        Assert.Equal(0.0, SeaRipples.Strength(75.0, 100.0));
        Assert.Equal(0.0, SeaRipples.Strength(100.0, 100.0));
        Assert.Equal(0.0, SeaRipples.Strength(10.0, 0.0));
    }

    /// <summary>The named views of both maps have the planned strength.</summary>
    /// <remarks>
    /// <para>Purpose: The global map's wide view has none and its middle view has full strength, and Western Europe has full strength at every named view except its widest.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Wide 0 on the global map, and 1 at middle, close and closest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("global", 5)]
    [InlineData("western_europe", 6)]
    public void TheNamedViewsHaveThePlannedStrength(string id, int resolution)
    {
        SurfaceFrame frame = SurfaceFrames.ForMap(_maps.Map(id), new MillerProjection(), resolution);
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, 16.0 / 9.0);
        double Of(string view) => SeaRipples.Strength(CameraPose.ForView(view, limits, 0, 0).Distance, limits.MaxDistance);
        Assert.Equal(0.0, Of("wide"));
        Assert.Equal(1.0, Of("middle"));
        Assert.Equal(1.0, Of("close"));
        Assert.Equal(1.0, Of("closest"));
    }

    /// <summary>Every region opens with ripples at every window shape.</summary>
    /// <remarks>
    /// <para>Purpose: The opening distance of a map is 0.49 to 0.57 of its largest, which is under the fade.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Strength 1 at the opening distance of every map in the catalog, at the shapes 1.6, 1.78 and 2.1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRegionOpensWithRipples()
    {
        foreach (string id in AgentWars.Core.Maps.MapCatalog.Ids.Where(id => id != "global"))
        {
            SurfaceFrame frame = SurfaceFrames.ForMap(_maps.Map(id), new MillerProjection(), 6);
            foreach (double aspect in new[] { 1.6, 16.0 / 9.0, 2.1 })
            {
                var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, aspect);
                Assert.True(SeaRipples.Strength(CameraFit.Opening(limits), limits.MaxDistance) == 1.0, $"{id} at {aspect}");
            }
        }
    }

    /// <summary>The noise is the same on every call, joins at its edges and has a mean of half.</summary>
    /// <remarks>
    /// <para>Purpose: A texture that repeats must not show a seam, and the mean keeps the sea's average color.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal arrays, a step across the edge no larger than the step inside the picture, and a mean within 0.5 percent of 127.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNoiseIsStableTileableAndCentered()
    {
        byte[] noise = SeaRipples.NoiseTexture();
        Assert.Equal(SeaRipples.NoiseSize * SeaRipples.NoiseSize, noise.Length);
        Assert.Equal(noise, SeaRipples.NoiseTexture());
        Assert.InRange(noise.Average(value => (double)value) / 255.0, 0.495, 0.505);
        double mean = noise.Average(value => (double)value);
        double deviation = Math.Sqrt(noise.Average(value => (value - mean) * (value - mean)));
        Assert.InRange(deviation, 45.0, 55.0);
        Assert.True(noise.Max() - noise.Min() >= 150, "The noise should use most of the range.");
        int size = SeaRipples.NoiseSize;
        int widest = 0;
        for (int y = 0; y < size - 1; y++)
        {
            for (int x = 0; x < size - 1; x++)
            {
                widest = Math.Max(widest, Math.Abs(noise[(y * size) + x] - noise[(y * size) + x + 1]));
                widest = Math.Max(widest, Math.Abs(noise[(y * size) + x] - noise[((y + 1) * size) + x]));
            }
        }

        for (int y = 0; y < size; y++)
        {
            Assert.True(Math.Abs(noise[(y * size) + size - 1] - noise[y * size]) <= widest, $"The left and right edges differ in row {y}.");
        }

        for (int x = 0; x < size; x++)
        {
            Assert.True(Math.Abs(noise[((size - 1) * size) + x] - noise[x]) <= widest, $"The top and bottom edges differ in column {x}.");
        }
    }
}
