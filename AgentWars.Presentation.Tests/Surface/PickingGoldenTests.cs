using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Checks picking on the raised ground against the reference's recorded hex lookups.</summary>
/// <remarks>
/// <para>Purpose: Each point is aimed at from above and from four sides at 55 degrees, on the real surface at the Default and High exaggeration. The picked hex and the hex in the cell numbers must equal the recorded hex. The recorded values are never changed to make a test pass.</para>
/// <para>When to use: Runs with the presentation tests. The global surfaces are large, so each test builds one, checks it, and lets it go.</para>
/// <para>Expected outcome: No mismatches, at least 85 percent of the points checked and at least 80 percent of the tilted rays kept.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class PickingGoldenTests
{
    /// <summary>The shared loader of maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loads each map once.</para>
    /// <para>When to use: By the checks.</para>
    /// <para>Expected outcome: The fixture that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapFixture _maps;

    /// <summary>Takes the shared fixture.</summary>
    /// <remarks>
    /// <para>Purpose: Lets xunit pass the collection fixture.</para>
    /// <para>When to use: Called by xunit.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    public PickingGoldenTests(MapFixture maps) => _maps = maps;

    /// <summary>Builds a surface, checks it at both exaggerations, and asserts the counts.</summary>
    /// <remarks>
    /// <para>Purpose: The body that every test shares.</para>
    /// <para>When to use: By each test.</para>
    /// <para>Expected outcome: Passes when nothing is wrong and enough was checked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    /// <param name="projection">The projection.</param>
    /// <param name="regional">Whether to use the center and corner points of every hex, besides the recorded points.</param>
    private void Check(string mapId, IMapProjection projection, bool regional)
    {
        GameMap map = _maps.Map(mapId);
        int resolution = map.Profile.Resolutions.Strategic;
        List<GoldenPoint> points = PickingChecker.RecordedPoints(resolution);
        if (regional)
        {
            points.AddRange(PickingChecker.HexPoints(map.Hexes.Keys));
        }

        MapSurface surface = PickingChecker.BuildSurface(map, projection);
        var baseGround = new DrawnGround(surface, 1.0);
        foreach (ReliefExaggeration setting in new[] { ReliefExaggeration.Default, ReliefExaggeration.High })
        {
            DrawnGround ground = baseGround.WithExaggeration(ExaggerationTable.Factor(setting, resolution, battle: false));
            PickingCounts counts = PickingChecker.Run(ground, points);
            Console.Error.WriteLine(counts.Describe($"{mapId} {projection.GetType().Name} {setting}"));
            Assert.Empty(counts.Wrong);
            Assert.True(counts.PointsChecked >= 0.85 * counts.Points, $"{counts.PointsChecked} of {counts.Points} points");
            Assert.True(counts.TiltedKept >= 0.80 * counts.TiltedRays, $"{counts.TiltedKept} of {counts.TiltedRays} tilted rays");
            Assert.Equal(counts.PointsChecked, counts.AboveRays);
        }
    }

    /// <summary>The global map in Miller.</summary>
    /// <remarks>
    /// <para>Purpose: Resolution 1 on the whole world.</para>
    /// <para>When to use: Run after a change to picking.</para>
    /// <para>Expected outcome: See the class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GlobalPicksInMiller() => Check("global", new MillerProjection(), regional: false);

    /// <summary>The global map in Web Mercator.</summary>
    /// <remarks>
    /// <para>Purpose: Resolution 1 on the whole world.</para>
    /// <para>When to use: Run after a change to picking.</para>
    /// <para>Expected outcome: See the class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GlobalPicksInWebMercator() => Check("global", new WebMercatorProjection(), regional: false);

    /// <summary>Western Europe in Miller.</summary>
    /// <remarks>
    /// <para>Purpose: Resolution 3 with steep ground.</para>
    /// <para>When to use: Run after a change to picking.</para>
    /// <para>Expected outcome: See the class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WesternEuropePicksInMiller() => Check("western_europe", new MillerProjection(), regional: true);

    /// <summary>Western Europe in Web Mercator.</summary>
    /// <remarks>
    /// <para>Purpose: Resolution 3 with steep ground.</para>
    /// <para>When to use: Run after a change to picking.</para>
    /// <para>Expected outcome: See the class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WesternEuropePicksInWebMercator() => Check("western_europe", new WebMercatorProjection(), regional: true);
}
