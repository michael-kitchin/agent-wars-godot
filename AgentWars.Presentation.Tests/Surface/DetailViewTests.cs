using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the switch to the detail view.</summary>
/// <remarks>
/// <para>Purpose: The limits for ordinary and stretched hexes, the hysteresis, the fallback to the median span, and the reach of the wheel.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class DetailViewTests
{
    /// <summary>The window's aspect in these tests.</summary>
    private const double Aspect = 16.0 / 9.0;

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
    public DetailViewTests(MapFixture maps) => _maps = maps;

    /// <summary>Runs a fresh view over distances and gives whether it is on at the last.</summary>
    /// <remarks>
    /// <para>Purpose: The view has memory, so each check starts zooming in from far away.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The state after the last distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">The middle hex's span.</param>
    /// <param name="distances">The distances in the order of the camera's move.</param>
    private static bool After(double? span, params double[] distances)
    {
        var view = new DetailView(9.0);
        bool on = false;
        foreach (double distance in distances)
        {
            on = view.Update(span, distance, Aspect);
        }

        return on;
    }

    /// <summary>An ordinary hex switches on at 22 and off at 26.</summary>
    /// <remarks>
    /// <para>Purpose: The limits that follow from the largest fill the camera reaches.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: On at 22, still on at 25 on the way out, and off at 26, for spans from 8 to 11.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(8.0)]
    [InlineData(9.5)]
    [InlineData(11.0)]
    public void AnOrdinaryHexSwitchesAtTheLimits(double span)
    {
        Assert.False(After(span, 100.0, 23.0));
        Assert.True(After(span, 100.0, 22.0));
        Assert.True(After(span, 100.0, 22.0, 25.0));
        Assert.False(After(span, 100.0, 22.0, 26.0));
    }

    /// <summary>A stretched hex is capped, so it switches on near 30.</summary>
    /// <remarks>
    /// <para>Purpose: Hexes of 39, 145 and 306 units near the poles must not start the detail view at distances of 160 and more.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: On at 29.9 and not at 31, and off at 35 on the way out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(39.3)]
    [InlineData(145.0)]
    [InlineData(306.0)]
    public void AStretchedHexIsCapped(double span)
    {
        Assert.True(After(span, 100.0, 29.9));
        Assert.False(After(span, 100.0, 31.0));
        Assert.False(After(span, 100.0, 29.9, 35.0));
    }

    /// <summary>With no hex in the middle the median span decides.</summary>
    /// <remarks>
    /// <para>Purpose: Panning over the sea off a region must not flip the view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same answers as for a hex of the median span.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithNoHexTheMedianSpanDecides()
    {
        Assert.True(After(null, 100.0, 22.0));
        Assert.False(After(null, 100.0, 23.0));
        Assert.False(After(null, 100.0, 22.0, 26.0));
    }

    /// <summary>Moving to another ordinary hex keeps the state.</summary>
    /// <remarks>
    /// <para>Purpose: The hysteresis must hold when the middle hex changes at distance 24.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: On stays on, and off stays off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MovingToAnotherHexKeepsTheState()
    {
        var on = new DetailView(9.0);
        on.Update(8.0, 22.0, Aspect);
        Assert.True(on.Update(11.0, 24.0, Aspect));
        var off = new DetailView(9.0);
        off.Update(8.0, 30.0, Aspect);
        Assert.False(off.Update(11.0, 24.0, Aspect));
    }

    /// <summary>The median span is the middle of the sorted spans.</summary>
    /// <remarks>
    /// <para>Purpose: The fallback must come from the map's ordinary hexes, and a map without hexes gives 0.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A span in the ordinary range for Western Europe, and 0 for no cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMedianSpanOfARegionIsOrdinary()
    {
        SurfaceFrame frame = SurfaceFrames.ForMap(_maps.Map("western_europe"), new MillerProjection(), 6);
        double median = HexSpan.Median(frame, _maps.Map("western_europe").Hexes.Keys);
        Assert.InRange(median, 5.0, 26.5);
        Assert.Equal(0.0, HexSpan.Median(frame, Array.Empty<HexCell>()));
    }

    /// <summary>Zooming in from the opening distance ends in the detail view, and one step out keeps it.</summary>
    /// <remarks>
    /// <para>Purpose: The camera stops at 20, so the wheel always reaches the detail view, and a step out of the closest distance still has it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: On at the closest distance and one step out, for both maps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("global", 5)]
    [InlineData("western_europe", 6)]
    public void TheWheelEndsInTheDetailView(string id, int resolution)
    {
        SurfaceFrame frame = SurfaceFrames.ForMap(_maps.Map(id), new MillerProjection(), resolution);
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, Aspect);
        var view = new DetailView(HexSpan.Median(frame, _maps.Map(id).Hexes.Keys));
        CameraPose pose = CameraPose.ForView("start", limits, 0, 0);
        bool on = false;
        for (int step = 0; step < 40; step++)
        {
            pose = pose.Zoomed(-1, limits);
            on = view.Update(null, pose.Distance, Aspect);
        }

        Assert.Equal(CameraPose.MinDistance, pose.Distance);
        Assert.True(on);
        Assert.True(view.Update(null, pose.Zoomed(1, limits).Distance, Aspect));
    }
}
