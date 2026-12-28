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
    /// <para>Expected outcome: Every distance is within the range, a tiny area gives the closest, a huge one the widest, and the global map opens far enough out that the camera has begun to rise toward a top view.</para>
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
        Assert.InRange(CameraFit.Opening(global), CameraPose.TopDownFromDistance, global.MaxDistance);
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

    /// <summary>The unit fit holds every unit hex and three hexes of ground beyond it.</summary>
    /// <remarks>
    /// <para>Purpose: The owner asked for the observer's frame to show every visible unit and three hexes beyond, on every side, as far as the map reaches.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The outline's box holds every corner of the hexes, a lone hex inside the map gets at least three hexes of span on each side, and no hex gives nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUnitFitCoversTheUnitsAndThreeHexesBeyond()
    {
        SurfaceFrame frame = FrameOf("western_europe");
        var map = _maps.Map("western_europe");
        HexCell[] cells = [.. map.Hexes.Keys.OrderBy(cell => HexGrid.Center(cell).Longitude).ThenBy(cell => HexGrid.Center(cell).Latitude).Skip(200).Take(40)];
        UnitFit fit = Assert.IsType<UnitFit>(UnitFits.Of(frame, cells, 3));
        Assert.Equal(8, fit.Outline.Length);
        Assert.All(cells.SelectMany(cell => HexGrid.Boundary(cell)), corner =>
        {
            WorldPoint point = frame.WorldAt(corner);
            Assert.InRange(point.X, fit.Outline.Min(p => p.X) - 1e-6, fit.Outline.Max(p => p.X) + 1e-6);
            Assert.InRange(point.Z, fit.Outline.Min(p => p.Z) - 1e-6, fit.Outline.Max(p => p.Z) + 1e-6);
        });
        HexCell middle = map.Hexes.Keys.OrderBy(cell => Math.Abs(frame.WorldAt(HexGrid.Center(cell)).X) + Math.Abs(frame.WorldAt(HexGrid.Center(cell)).Z)).First();
        UnitFit lone = Assert.IsType<UnitFit>(UnitFits.Of(frame, [middle], 3));
        double hex = HexSpan.Of(frame, middle).Span;
        Assert.True(lone.Outline.Max(p => p.X) - lone.Outline.Min(p => p.X) >= 6.0 * hex);
        Assert.True(lone.Outline.Max(p => p.Z) - lone.Outline.Min(p => p.Z) >= 6.0 * hex);
        Assert.Null(UnitFits.Of(frame, [], 3));
    }

    /// <summary>The unit fit works on the global map, whose frame wraps around the date line.</summary>
    /// <remarks>
    /// <para>Purpose: The north and the south of a wrapping frame came out the wrong way round, so no fit was found and Follow units never moved the camera. Hexes on both sides of the date line must take the short way across it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Hexes far apart give a fit, and two hexes beside the date line give a narrow one.</para>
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
        UnitFit fit = Assert.IsType<UnitFit>(UnitFits.Of(frame, cells, 3));
        Assert.True(fit.Outline.Max(p => p.X) > fit.Outline.Min(p => p.X));
        UnitFit across = Assert.IsType<UnitFit>(UnitFits.Of(frame, [ordered[0], ordered[^1]], 3));
        Assert.True(across.Outline.Max(p => p.X) - across.Outline.Min(p => p.X) < frame.WorldWidth / 4.0);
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

    /// <summary>The camera rises from its tilt to a top view at the far distances, and a zoom across the rise keeps the ground under the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: The tilt follows the distance, so the zoom toward the pointer works out the pointer's direction and keeps it, not a share of the distance.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 55 degrees up to 120 units, rising without a step, 90 from 200 units, and the pixel's ground moves by under 0.001 units on the global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ZoomingAcrossTheRiseKeepsTheGroundUnderThePointer()
    {
        Assert.Equal(CameraPose.TiltDegrees, CameraPose.TiltAt(CameraPose.TopDownFromDistance));
        Assert.Equal(CameraPose.TiltDegrees, CameraPose.TiltAt(double.NaN));
        Assert.Equal(90.0, CameraPose.TiltAt(CameraPose.TopDownDistance), 9);
        Assert.Equal(90.0, CameraPose.TiltAt(1000.0), 9);
        double last = CameraPose.TiltDegrees;
        for (double distance = 121.0; distance < CameraPose.TopDownDistance; distance += 4.0)
        {
            double tilt = CameraPose.TiltAt(distance);
            Assert.True(tilt > last && tilt - last < 4.0);
            last = tilt;
        }

        SurfaceFrame frame = FrameOf("global");
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, Aspect);
        foreach (double turn in new[] { 0.0, 37.0, 250.0 })
        {
            foreach ((double sideX, double sideY) in new[] { (0.0, 0.0), (0.7, -0.4), (-0.9, 0.9), (0.4, -0.95) })
            {
                var pose = new CameraPose(10.0, -8.0, 150.0, turn);
                (double x, double z) = CameraFootprint.GroundAt(pose, Aspect, sideX, sideY);
                foreach (int steps in new[] { -4, -1, 1, 3 })
                {
                    CameraPose zoomed = pose.ZoomedAt(steps, limits, x, z);
                    (double after, double afterZ) = CameraFootprint.GroundAt(zoomed, Aspect, sideX, sideY);
                    Assert.InRange(Math.Abs(after - x), 0.0, 1e-3);
                    Assert.InRange(Math.Abs(afterZ - z), 0.0, 1e-3);
                }
            }
        }
    }

    /// <summary>A camera that looks straight down projects the ground where its footprint says, with north up the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The projector's axes must not fall apart at the top view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each corner of the footprint lands on its window corner, for an unturned and a turned camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATopViewProjectsItsFootprintToTheWindowCorners()
    {
        foreach (double turn in new[] { 0.0, 90.0, 211.0 })
        {
            var pose = new CameraPose(30.0, -12.0, 300.0, turn);
            Assert.Equal(90.0, pose.Tilt, 9);
            var projector = new CameraProjector(pose, 1920.0, 1080.0);
            var corners = CameraFootprint.Corners(pose, Aspect);
            (double X, double Y)[] window = [(0.0, 0.0), (1920.0, 0.0), (1920.0, 1080.0), (0.0, 1080.0)];
            for (int index = 0; index < 4; index++)
            {
                (double X, double Y, double Scale) at = projector.Project(corners[index].X, 0.0, corners[index].Z)!.Value;
                Assert.InRange(Math.Abs(at.X - window[index].X), 0.0, 1e-6);
                Assert.InRange(Math.Abs(at.Y - window[index].Y), 0.0, 1e-6);
            }
        }
    }

    /// <summary>An observer's frame of units spread around the world keeps every unit inside, with the slack shared on both sides.</summary>
    /// <remarks>
    /// <para>Purpose: Units from California to Japan and down to the South Atlantic need more than the widest view with three hexes beyond them, though their own hexes fit. The fit then fell back to the first target that kept the unit hexes in, which was the farthest north, so the south and east units stood on the edge of the window while the Arctic showed empty.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The camera stands at its widest distance for its rotation of 0, looking straight down. Every unit hex is inside the open area, at least a third of a hex from its edge, and the spaces left and right of the units, and above and below them, differ by under a hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWorldSpreadFrameSharesItsSlack()
    {
        SurfaceFrame frame = FrameOf("global");
        var map = _maps.Map("global");
        (double Width, double Height) window = (1920.0, 1040.0);
        VisibleMapArea open = VisibleMapArea.Of(window.Width, window.Height, window.Width - 110.0, 66.0);
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, window.Width / window.Height);
        LatLng[] places = [new(38.0, -120.0), new(47.0, -95.0), new(36.0, 136.0), new(-36.0, -12.0), new(-24.0, -46.0), new(52.0, 40.0), new(10.0, 78.0)];
        HexCell[] cells = [.. places.Select(place => map.Hexes.Keys.OrderBy(cell => Math.Abs(HexGrid.Center(cell).Latitude - place.Latitude) + Math.Abs(HexGrid.Center(cell).Longitude - place.Longitude)).First())];
        UnitFit fit = Assert.IsType<UnitFit>(UnitFits.Of(frame, cells, 3));
        CameraPose pose = Assert.IsType<CameraPose>(OutlineFit.PoseFor(fit.Outline, fit.Cells, 0.0, window, open, limits));
        Assert.Equal(limits.MaxDistanceAt(0.0), pose.Distance, 6);
        Assert.Equal(90.0, pose.Tilt, 9);
        double hex = HexSpan.Of(frame, cells[0]).Span;
        var projector = new CameraProjector(pose, window.Width, window.Height);
        double pixelsPerUnit = projector.Project(pose.TargetX, 0.0, pose.TargetZ)!.Value.Scale;
        double[] ys = [.. fit.Cells.Select(point => projector.Project(point.X, 0.0, point.Z)!.Value.Y)];
        double[] xs = [.. fit.Cells.Select(point => projector.Project(point.X, 0.0, point.Z)!.Value.X)];
        double margin = hex * pixelsPerUnit / 3.0;
        Assert.All(xs, x => Assert.InRange(x, open.Left + margin, open.Left + open.Width - margin));
        Assert.All(ys, y => Assert.InRange(y, open.Top + margin, open.Top + open.Height - margin));
        double above = ys.Min() - open.Top;
        double below = open.Top + open.Height - ys.Max();
        Assert.InRange(Math.Abs(above - below), 0.0, hex * pixelsPerUnit);
        double left = xs.Min() - open.Left;
        double right = open.Left + open.Width - xs.Max();
        Assert.InRange(Math.Abs(left - right), 0.0, hex * pixelsPerUnit);
    }

    /// <summary>An observer's frame of sides that reach around most of the world keeps every unit in view.</summary>
    /// <remarks>
    /// <para>Purpose: Two sides held hexes from Hudson Bay and Brazil to Japan, with a ship east of Japan and a unit near Hawaii. The widest distance was set by the view's diagonal, so the view was only about 0.8 of the world wide, and the fit left units at the east edge out while the Pacific west of the Americas showed empty. At a rotation of 0 the camera may now stand out until the view's width, which the ground's columns must cover, is 0.91 of the world.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The camera stands farther out than <see cref="CameraLimits.MaxDistance"/>, within the widest distance at its rotation, and every unit hex is inside the open area at least a third of a hex from its edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFrameAroundMostOfTheWorldKeepsEveryUnit()
    {
        SurfaceFrame frame = FrameOf("global");
        var map = _maps.Map("global");
        (double Width, double Height) window = (1920.0, 1040.0);
        VisibleMapArea open = VisibleMapArea.Of(window.Width, window.Height, window.Width - 56.0, 66.0);
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, window.Width / window.Height);
        LatLng[] places = [new(60.0, -85.0), new(48.0, -65.0), new(25.0, -40.0), new(40.0, -3.0), new(41.0, 35.0), new(55.0, 40.0), new(35.0, 100.0), new(37.0, 127.0), new(36.0, 138.0), new(35.0, 150.0), new(21.0, -157.0), new(-10.0, -50.0), new(-30.0, -55.0)];
        HexCell[] cells = [.. places.Select(place => map.Hexes.Keys.OrderBy(cell => Math.Abs(HexGrid.Center(cell).Latitude - place.Latitude) + Math.Abs(HexGrid.Center(cell).Longitude - place.Longitude)).First())];
        UnitFit fit = Assert.IsType<UnitFit>(UnitFits.Of(frame, cells, 3));
        CameraPose pose = Assert.IsType<CameraPose>(OutlineFit.PoseFor(fit.Outline, fit.Cells, 0.0, window, open, limits));
        Assert.InRange(pose.Distance, limits.MaxDistance * 1.01, limits.MaxDistanceAt(0.0) + 1e-9);
        double hex = HexSpan.Of(frame, cells[0]).Span;
        var projector = new CameraProjector(pose, window.Width, window.Height);
        double margin = hex * projector.Project(pose.TargetX, 0.0, pose.TargetZ)!.Value.Scale / 3.0;
        Assert.All(fit.Cells, point =>
        {
            var at = projector.Project(point.X, 0.0, point.Z)!.Value;
            Assert.InRange(at.X, open.Left + margin, open.Left + open.Width - margin);
            Assert.InRange(at.Y, open.Top + margin, open.Top + open.Height - margin);
        });
    }

    /// <summary>An observer's frame keeps every unit out from under the minimap and the message dock.</summary>
    /// <remarks>
    /// <para>Purpose: The expanded minimap floats over the top left of the map and the message dock over the bottom right. A fit to the open area alone put the pieces of a side in Central Asia half under the minimap.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every unit hex lies inside the open area and at least <see cref="CoveredParts.PieceMargin"/> pixels from both panels, while a fit that ignores the panels leaves a unit under one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFrameKeepsUnitsFromUnderThePanels()
    {
        SurfaceFrame frame = FrameOf("global");
        var map = _maps.Map("global");
        (double Width, double Height) window = (1920.0, 1080.0);
        VisibleMapArea open = VisibleMapArea.Of(window.Width, window.Height, window.Width - 56.0, 44.0) with
        {
            Covered = [new CoveredPart(12.0, 56.0, 280.0, 200.0), new CoveredPart(1230.0, 970.0, 620.0, 96.0)],
        };
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, window.Width / window.Height);
        LatLng[] places = [new(50.0, 55.0), new(47.0, 63.0), new(43.0, 60.0), new(38.0, 61.0), new(18.0, -66.0), new(15.0, -61.0), new(19.0, -99.0), new(13.0, -85.0), new(-25.0, 122.0), new(-30.0, 140.0), new(-42.0, 173.0)];
        HexCell[] cells = [.. places.Select(place => map.Hexes.Keys.OrderBy(cell => Math.Abs(HexGrid.Center(cell).Latitude - place.Latitude) + Math.Abs(HexGrid.Center(cell).Longitude - place.Longitude)).First())];
        UnitFit fit = Assert.IsType<UnitFit>(UnitFits.Of(frame, cells, 3));
        CameraPose pose = Assert.IsType<CameraPose>(OutlineFit.PoseFor(fit.Outline, fit.Cells, 0.0, window, open, limits));
        var projector = new CameraProjector(pose, window.Width, window.Height);
        Assert.All(fit.Cells, point =>
        {
            var at = projector.Project(point.X, 0.0, point.Z)!.Value;
            Assert.InRange(at.X, open.Left, open.Left + open.Width);
            Assert.InRange(at.Y, open.Top, open.Top + open.Height);
            Assert.Equal(0.0, CoveredParts.Escape(open.Covered, at.X, at.Y));
        });
        Assert.False(CoveredParts.AnyHidden(fit.Cells, pose, window, open.Covered));
        CameraPose blind = Assert.IsType<CameraPose>(OutlineFit.PoseFor(fit.Outline, fit.Cells, 0.0, window, open with { Covered = default }, limits));
        Assert.True(CoveredParts.AnyHidden(fit.Cells, blind, window, open.Covered));
    }
}
