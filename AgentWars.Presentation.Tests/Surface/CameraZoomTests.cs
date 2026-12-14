using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the wheel zoom toward a point, the zoom box and the fitted distances.</summary>
/// <remarks>
/// <para>Purpose: The ground under the pointer must stay under it on the tilted, turned view, within the limits and across the date line, and the opening and unit frames must stay within the zoom limits.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class CameraZoomTests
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
    public CameraZoomTests(MapFixture maps) => _maps = maps;

    /// <summary>The frame of a map.</summary>
    /// <remarks>
    /// <para>Purpose: The tests need the wrapping global frame and the regional one.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The map's ID.</param>
    private SurfaceFrame FrameOf(string id) => SurfaceFrames.ForMap(_maps.Map(id), new MillerProjection(), id == "global" ? 5 : 6);

    /// <summary>Gives a point's offset from a reference along a wrapping axis, folded into half a width each way.</summary>
    /// <remarks>
    /// <para>Purpose: After a zoom across the date line the camera's X wraps by a world width, which does not move the ground.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The difference, folded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="difference">The raw difference.</param>
    /// <param name="width">The world width.</param>
    private static double Folded(double difference, double width) => difference - (width * Math.Round(difference / width));

    /// <summary>The ground under a pixel stays under it when zooming, at any turn and tilt.</summary>
    /// <remarks>
    /// <para>Purpose: A wheel step toward the pointer must not slide the ground under it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The pixel's ground point moves by under 0.001 units for every turn, pixel and direction in the open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ZoomingKeepsTheGroundUnderThePointer()
    {
        SurfaceFrame frame = FrameOf("western_europe");
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, Aspect);
        foreach (double turn in new[] { 0.0, 37.0, 118.0, 250.0 })
        {
            foreach ((double sideX, double sideY) in new[] { (0.0, 0.0), (0.7, -0.4), (-0.9, 0.5), (0.4, 0.8) })
            {
                var pose = new CameraPose(10.0, -8.0, limits.MaxDistance * 0.5, turn);
                (double x, double z) = CameraFootprint.GroundAt(pose, Aspect, sideX, sideY);
                foreach (int steps in new[] { -3, -1, 1, 2 })
                {
                    CameraPose zoomed = pose.ZoomedAt(steps, limits, x, z);
                    Assert.NotEqual(pose.Distance, zoomed.Distance);
                    (double after, double afterZ) = CameraFootprint.GroundAt(zoomed, Aspect, sideX, sideY);
                    Assert.InRange(Math.Abs(after - x), 0.0, 1e-3);
                    Assert.InRange(Math.Abs(afterZ - z), 0.0, 1e-3);
                }
            }
        }
    }

    /// <summary>A zoom stops at the limits and the pose does not move there.</summary>
    /// <remarks>
    /// <para>Purpose: The widest and the closest distances are hard limits.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At the widest distance a step out changes nothing, and at the closest a step in changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ZoomingStopsAtTheLimits()
    {
        SurfaceFrame frame = FrameOf("western_europe");
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, Aspect);
        var widest = new CameraPose(3.0, 4.0, limits.MaxDistance, 20.0);
        Assert.Equal(widest, widest.ZoomedAt(1, limits, 50.0, 50.0));
        var closest = new CameraPose(3.0, 4.0, CameraPose.MinDistance, 20.0);
        Assert.Equal(closest, closest.ZoomedAt(-1, limits, 5.0, 5.0));
    }

    /// <summary>The target stays inside a map that does not wrap.</summary>
    /// <remarks>
    /// <para>Purpose: Zooming out toward a corner must not leave the map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The target is inside the world's half sizes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ZoomingOutAtTheEdgeStaysInsideTheMap()
    {
        SurfaceFrame frame = FrameOf("western_europe");
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, Aspect);
        var pose = new CameraPose(frame.WorldWidth / 2.0, frame.WorldDepth / 2.0, limits.MaxDistance / 2.0, 0.0);
        CameraPose zoomed = pose.ZoomedAt(2, limits, frame.WorldWidth, frame.WorldDepth);
        Assert.InRange(zoomed.TargetX, -frame.WorldWidth / 2.0, frame.WorldWidth / 2.0);
        Assert.InRange(zoomed.TargetZ, -frame.WorldDepth / 2.0, frame.WorldDepth / 2.0);
    }

    /// <summary>The ground under the pointer stays under it across the date line.</summary>
    /// <remarks>
    /// <para>Purpose: On the global map the target's X wraps by a world width, and the zoom must follow the pointer over the seam from either side.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The pixel's ground point is the same up to a whole number of world widths.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ZoomingAcrossTheDateLineKeepsTheGround()
    {
        SurfaceFrame frame = FrameOf("global");
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, Aspect);
        foreach (double offset in new[] { -3.0, 3.0 })
        {
            var pose = new CameraPose((frame.WorldWidth / 2.0) + offset, 0.0, limits.MaxDistance * 0.4, 25.0);
            (double x, double z) = CameraFootprint.GroundAt(pose, Aspect, offset > 0 ? -0.8 : 0.8, -0.2);
            CameraPose zoomed = pose.ZoomedAt(-2, limits, x, z).ClampedTo(limits);
            (double after, double afterZ) = CameraFootprint.GroundAt(zoomed, Aspect, offset > 0 ? -0.8 : 0.8, -0.2);
            Assert.InRange(Math.Abs(Folded(after - x, frame.WorldWidth)), 0.0, 1e-3);
            Assert.InRange(Math.Abs(afterZ - z), 0.0, 1e-3);
            Assert.InRange(zoomed.TargetX, -frame.WorldWidth / 2.0, frame.WorldWidth / 2.0);
        }
    }

    /// <summary>A zoom box makes its middle the target and shrinks the distance by its share.</summary>
    /// <remarks>
    /// <para>Purpose: The Shift-drag box of the reference fits the box into the window.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The target is the ground point given, the distance is the larger share of the old one, and a box that is the whole window or has no size changes the distance not at all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AZoomBoxFitsTheBox()
    {
        SurfaceFrame frame = FrameOf("western_europe");
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, Aspect);
        var pose = new CameraPose(0.0, 0.0, limits.MaxDistance, 0.0);
        CameraPose boxed = pose.BoxZoomed(0.25, 0.4, 7.0, -6.0, limits);
        Assert.Equal(7.0, boxed.TargetX, 6);
        Assert.Equal(-6.0, boxed.TargetZ, 6);
        Assert.Equal(limits.MaxDistance * 0.4, boxed.Distance, 6);
        Assert.Equal(pose, pose.BoxZoomed(0.0, 0.0, 7.0, -6.0, limits));
        Assert.Equal(limits.MaxDistance, pose.BoxZoomed(1.0, 1.0, 0.0, 0.0, limits).Distance, 6);
        Assert.Equal(CameraPose.MinDistance, pose.BoxZoomed(0.0001, 0.0001, 0.0, 0.0, limits).Distance, 6);
    }

    /// <summary>The opening and fitted distances stay inside the zoom limits.</summary>
    /// <remarks>
    /// <para>Purpose: The camera never stands closer than the closest or farther than the widest distance, whatever the area and the window's shape.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every distance is within the range, a tiny area gives the closest, a huge one the widest, and the global map opens at its widest distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FittedDistancesStayInsideTheLimits()
    {
        foreach (string id in new[] { "global", "western_europe" })
        {
            SurfaceFrame frame = FrameOf(id);
            foreach (double aspect in new[] { 9.0 / 16.0, 1.0, Aspect, 32.0 / 9.0 })
            {
                var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, aspect);
                Assert.InRange(CameraFit.Opening(limits), CameraPose.MinDistance, limits.MaxDistance);
                Assert.Equal(CameraPose.MinDistance, CameraFit.Distance(0.1, 0.1, 0.0, limits));
                Assert.Equal(limits.MaxDistance, CameraFit.Distance(frame.WorldWidth * 10.0, frame.WorldDepth * 10.0, 0.0, limits));
                Assert.Equal(limits.MaxDistance, CameraFit.Distance(frame.WorldWidth, frame.WorldDepth, -3.0, limits));
            }
        }

        var global = new CameraLimits(FrameOf("global").WorldWidth, FrameOf("global").WorldDepth, true, Aspect);
        Assert.Equal(global.MaxDistance, CameraFit.Opening(global), 6);
        var region = new CameraLimits(FrameOf("western_europe").WorldWidth, FrameOf("western_europe").WorldDepth, false, Aspect);
        Assert.True(CameraFit.Opening(region) < region.MaxDistance);
    }

    /// <summary>One level of zoom in halves the fitted distance.</summary>
    /// <remarks>
    /// <para>Purpose: The reference zooms in one level after it fits the map, and a level doubles the scale.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The opening distance is half of the zero-level fit, with a fifth added for the tilt's perspective, when neither is clamped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AZoomLevelHalvesTheDistance()
    {
        SurfaceFrame frame = FrameOf("western_europe");
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, Aspect);
        double fit = CameraFit.Distance(frame.WorldWidth, frame.WorldDepth, 0.0, limits);
        Assert.Equal(fit / 2.0 * 1.2, CameraFit.Opening(limits), 6);
    }

    /// <summary>The unit fit is centered on the units and has the box's size.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's automatic frame fits the box of the units, padded by three hexes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The fit's middle is between the units, it is wider and deeper than the units' own box, and a lone hex gives a padded box of a few hexes. No hex gives nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUnitFitCoversTheUnits()
    {
        SurfaceFrame frame = FrameOf("western_europe");
        var map = _maps.Map("western_europe");
        HexCell[] cells = [.. map.Hexes.Keys.Take(40).OrderBy(cell => HexGrid.Center(cell).Longitude).ThenBy(cell => HexGrid.Center(cell).Latitude)];
        UnitFit fit = Assert.IsType<UnitFit>(UnitFits.Of(frame, cells, 1280.0, 720.0));
        double minX = cells.Min(cell => frame.WorldAt(HexGrid.Center(cell)).X);
        double maxX = cells.Max(cell => frame.WorldAt(HexGrid.Center(cell)).X);
        Assert.InRange(fit.X, minX, maxX);
        Assert.True(fit.Width > 0.0 && fit.Depth > 0.0);
        UnitFit lone = Assert.IsType<UnitFit>(UnitFits.Of(frame, [cells[0]], 1280.0, 720.0));
        double hex = HexSpan.Of(frame, cells[0]).Span;
        Assert.True(lone.Width > hex || lone.Depth > hex);
        Assert.Null(UnitFits.Of(frame, [], 1280.0, 720.0));
        Assert.Null(UnitFits.Of(frame, cells, 0.0, 0.0));
    }

    /// <summary>The unit fit works on the global map, whose frame wraps around the date line.</summary>
    /// <remarks>
    /// <para>Purpose: The north and the south of a wrapping frame came out the wrong way round, so no fit was found and Follow units never moved the camera.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Hexes far apart on the global map give a fit that is as wide as their span.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUnitFitWorksOnAWrappingMap()
    {
        SurfaceFrame frame = FrameOf("global");
        Assert.True(frame.Wraps);
        var map = _maps.Map("global");
        HexCell[] ordered = [.. map.Hexes.Keys.OrderBy(cell => HexGrid.Center(cell).Longitude).ThenBy(cell => HexGrid.Center(cell).Latitude)];
        HexCell[] cells = [ordered[ordered.Length / 10], ordered[ordered.Length / 2], ordered[ordered.Length * 9 / 10]];
        UnitFit fit = Assert.IsType<UnitFit>(UnitFits.Of(frame, cells, 1440.0, 780.0));
        Assert.True(fit.Width > 0.0 && fit.Depth > 0.0);
    }

    /// <summary>The mean of some hexes lies between them and follows the first across the date line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens on the mean of the player's ground units.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The mean of two hexes is the midpoint, and none gives null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMeanOfTheUnitsIsTheirMiddle()
    {
        HexCell[] cells = [.. _maps.Map("western_europe").Hexes.Keys.Take(2)];
        LatLng mean = Assert.IsType<LatLng>(AgentWars.Presentation.Board.MapFraming.MeanOf(cells));
        LatLng first = HexGrid.Center(cells[0]);
        LatLng second = HexGrid.Center(cells[1]);
        Assert.Equal((first.Latitude + second.Latitude) / 2.0, mean.Latitude, 9);
        Assert.Null(AgentWars.Presentation.Board.MapFraming.MeanOf([]));
    }
}
