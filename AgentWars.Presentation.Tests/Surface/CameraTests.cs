using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the camera pose, footprint and limits.</summary>
/// <remarks>
/// <para>Purpose: Proves the distance rules, the footprint's size, that the world's ends never show on the global map in any window shape, and that every corner of a region is in view at its widest distance.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class CameraTests
{
    /// <summary>The window shapes of the plan.</summary>
    /// <remarks>
    /// <para>Purpose: 9:16, 1:1, 4:3, 16:10, 16:9, 21:9 and 32:9.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seven numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly double[] Aspects = [9.0 / 16.0, 1.0, 4.0 / 3.0, 16.0 / 10.0, 16.0 / 9.0, 21.0 / 9.0, 32.0 / 9.0];

    /// <summary>The shared loader of maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the global map once.</para>
    /// <para>When to use: By the tests below.</para>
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
    public CameraTests(MapFixture maps) => _maps = maps;

    /// <summary>Gives the global frame in a projection.</summary>
    /// <remarks>
    /// <para>Purpose: The world's width for the limits.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A wrapping frame at zoom 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SurfaceFrame GlobalFrame() => SurfaceFrames.ForMap(_maps.Map("global"), new MillerProjection(), 5);

    /// <summary>Checks that the 16 columns cover a pose's footprint with room to spare.</summary>
    /// <remarks>
    /// <para>Purpose: The columns are placed by <see cref="SurfaceFrame.WrapOffset"/> around the footprint's middle, and together must cover it from west to east with at least 5 units on each side.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: No gap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The global frame.</param>
    /// <param name="pose">The pose.</param>
    /// <param name="aspect">The window's shape.</param>
    private static void AssertCovered(SurfaceFrame frame, CameraPose pose, double aspect)
    {
        var corners = CameraFootprint.Corners(pose, aspect);
        double west = corners.Min(corner => corner.X) - 5.0;
        double east = corners.Max(corner => corner.X) + 5.0;
        double middle = CameraFootprint.MiddleX(pose, aspect);
        double width = frame.WorldWidth;
        double columnWidth = width / 16.0;
        var spans = Enumerable.Range(0, 16)
            .Select(index =>
            {
                double centre = -(width / 2.0) + ((index + 0.5) * columnWidth);
                double shifted = centre + frame.WrapOffset(centre, middle);
                return (From: shifted - (columnWidth / 2.0), To: shifted + (columnWidth / 2.0));
            })
            .OrderBy(span => span.From)
            .ToList();
        double reach = spans[0].From;
        Assert.True(reach <= west, $"west gap: columns start at {reach}, footprint at {west}");
        foreach ((double from, double to) in spans)
        {
            Assert.True(from <= reach + 1e-6, $"gap before {from}, covered to {reach}");
            reach = Math.Max(reach, to);
        }

        Assert.True(reach >= east, $"east gap: columns end at {reach}, footprint at {east}");
    }

    /// <summary>A view name gives its distance and the limit wins.</summary>
    /// <remarks>
    /// <para>Purpose: Wide, middle and close, and a limit below 20.</para>
    /// <para>When to use: Run after a change to the pose.</para>
    /// <para>Expected outcome: The planned distances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ViewsAndZoomFollowTheRules()
    {
        var limits = new CameraLimits(500, 400, wraps: false, 16.0 / 9.0);
        Assert.Equal(limits.MaxDistance, CameraPose.ForView("wide", limits, 0, 0).Distance, 9);
        Assert.Equal(limits.MaxDistance / 2.0, CameraPose.ForView("middle", limits, 0, 0).Distance, 9);
        Assert.Equal(60.0, CameraPose.ForView("close", limits, 0, 0).Distance);
        Assert.Equal(CameraPose.MinDistance, CameraPose.ForView("closest", limits, 0, 0).Distance);
        CameraPose pose = CameraPose.ForView("close", limits, 0, 0);
        Assert.Equal(60.0 * 1.15, pose.Zoomed(1, limits).Distance, 9);
        Assert.Equal(20.0, pose.Zoomed(-20, limits).Distance);
        CameraPose widest = CameraPose.ForView("wide", limits, 0, 0);
        Assert.Equal(widest, widest.Zoomed(1, limits));
        var tiny = new CameraLimits(10, 10, wraps: false, 1.0);
        Assert.Equal(tiny.MaxDistance, new CameraPose(0, 0, 100, 0).WithDistance(100, tiny).Distance);
        Assert.True(tiny.MaxDistance < 20.0);
    }

    /// <summary>Rotation wraps and targets are clamped as the plan says.</summary>
    /// <remarks>
    /// <para>Purpose: A region clamps X and Z, and the global map clamps only Z and keeps X within one world width.</para>
    /// <para>When to use: Run after a change to the pose.</para>
    /// <para>Expected outcome: The clamped targets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TargetsAreClamped()
    {
        var region = new CameraLimits(100, 60, wraps: false, 1.0);
        CameraPose clamped = new CameraPose(80, -50, 100, 0).ClampedTo(region);
        Assert.Equal((50.0, -30.0), (clamped.TargetX, clamped.TargetZ));
        var world = new CameraLimits(100, 60, wraps: true, 1.0);
        CameraPose wrapped = new CameraPose(130, 50, 100, 0).ClampedTo(world);
        Assert.Equal((30.0, 30.0), (wrapped.TargetX, wrapped.TargetZ), new PairComparer());
        Assert.Equal(350.0, new CameraPose(0, 0, 100, 10).Rotated(-20).RotationDegrees, 9);
    }

    /// <summary>Compares pairs of doubles with a tolerance.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the test compare tuples of doubles.</para>
    /// <para>When to use: By <see cref="TargetsAreClamped"/>.</para>
    /// <para>Expected outcome: Equal when both parts are within 1e-9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class PairComparer : IEqualityComparer<(double, double)>
    {
        /// <summary>Compares two pairs.</summary>
        /// <remarks>
        /// <para>Purpose: Tolerant equality.</para>
        /// <para>When to use: By xunit.</para>
        /// <para>Expected outcome: True within the tolerance.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="x">The first pair.</param>
        /// <param name="y">The second pair.</param>
        public bool Equals((double, double) x, (double, double) y) => Math.Abs(x.Item1 - y.Item1) < 1e-9 && Math.Abs(x.Item2 - y.Item2) < 1e-9;

        /// <summary>Gives a hash code.</summary>
        /// <remarks>
        /// <para>Purpose: Required by the interface.</para>
        /// <para>When to use: By xunit.</para>
        /// <para>Expected outcome: A constant, because only equality matters.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="obj">The pair.</param>
        public int GetHashCode((double, double) obj) => 0;
    }

    /// <summary>The widest global distance is about 0.54 of the world's width at 16:9, where the camera looks straight down.</summary>
    /// <remarks>
    /// <para>Purpose: At a top view the footprint is the window's shape, so its diagonal is 0.91 of the world's width. The numbers are 0.91 over the diagonal of the view at distance 1, for 16:9, 4:3, 21:9 and 9:16.</para>
    /// <para>When to use: Run after a change to the footprint or the tilt.</para>
    /// <para>Expected outcome: The widest distance over the world width is near 0.54, 0.66, 0.43 and 0.96, and the camera looks straight down there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GlobalLimitMatchesThePlannedNumbers()
    {
        SurfaceFrame frame = GlobalFrame();
        foreach ((double aspect, double share) in new[] { (16.0 / 9.0, 0.539), (4.0 / 3.0, 0.659), (21.0 / 9.0, 0.433), (9.0 / 16.0, 0.958) })
        {
            double widest = new CameraLimits(frame.WorldWidth, frame.WorldDepth, wraps: true, aspect).MaxDistance;
            Assert.InRange(widest / frame.WorldWidth, share - 0.01, share + 0.01);
            Assert.Equal(90.0, CameraPose.TiltAt(widest), 9);
        }
    }

    /// <summary>The global map's widest distance grows where the view's east-west reach is shorter than its diagonal.</summary>
    /// <remarks>
    /// <para>Purpose: The ground's columns limit how far the view reaches east and west, which at a rotation of 0 is the window's width. Turning the camera brings that reach toward the diagonal, and the distance back to <see cref="CameraLimits.MaxDistance"/>, never below it. A region's limit does not depend on the rotation.</para>
    /// <para>When to use: Run after a change to the limits.</para>
    /// <para>Expected outcome: At a rotation of 0 the footprint reaches 0.91 of the world's width east to west. Every rotation allows at least <see cref="CameraLimits.MaxDistance"/>, and the diagonal's rotation allows that and no more. Turning the camera at the farthest distance brings it in to the new rotation's limit. A region allows <see cref="CameraLimits.MaxDistance"/> at every rotation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WidestDistanceFollowsTheRotation()
    {
        SurfaceFrame frame = GlobalFrame();
        foreach (double aspect in Aspects)
        {
            var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, wraps: true, aspect);
            var corners = CameraFootprint.Corners(new CameraPose(0, 0, limits.MaxDistanceAt(0.0), 0), aspect);
            double reach = corners.Max(corner => corner.X) - corners.Min(corner => corner.X);
            Assert.Equal(0.91 * frame.WorldWidth, reach, 6);
            for (double turn = 0; turn < 360; turn += 5)
            {
                Assert.True(limits.MaxDistanceAt(turn) >= limits.MaxDistance, $"{aspect} at {turn}");
            }

            double diagonal = Math.Atan2(1.0, aspect) * 180.0 / Math.PI;
            Assert.Equal(limits.MaxDistance, limits.MaxDistanceAt(diagonal), 6);
            CameraPose turned = new CameraGlider().Step(new CameraPose(0, 0, limits.MaxDistanceAt(0.0), 0), 0.1, diagonal, limits);
            Assert.Equal(limits.MaxDistance, turned.Distance, 6);
        }

        var region = new CameraLimits(400, 160, wraps: false, 16.0 / 9.0);
        for (double turn = 0; turn < 180; turn += 37)
        {
            Assert.Equal(region.MaxDistance, region.MaxDistanceAt(turn));
        }
    }

    /// <summary>The columns cover the footprint on the global map in every window shape, rotation and target.</summary>
    /// <remarks>
    /// <para>Purpose: No end of the world shows at the widest distance of each rotation.</para>
    /// <para>When to use: Run after a change to the limits or the scrolling.</para>
    /// <para>Expected outcome: Full coverage with 5 units to spare.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ColumnsCoverTheFootprintEverywhere()
    {
        SurfaceFrame frame = GlobalFrame();
        double width = frame.WorldWidth;
        foreach (double aspect in Aspects)
        {
            var limits = new CameraLimits(width, frame.WorldDepth, wraps: true, aspect);
            foreach (double target in new[] { -(width / 2.0), -(width / 2.0) + 1, -(width / 4.0), -0.5, 0, 0.5, width / 4.0, (width / 2.0) - 1, (width / 2.0) - 0.001 })
            {
                for (double turn = 0; turn < 360; turn += 15)
                {
                    var pose = new CameraPose(target, 0, limits.MaxDistanceAt(turn), turn);
                    AssertCovered(frame, pose, aspect);
                }
            }
        }
    }

    /// <summary>A wide window that replaces a narrow one is covered at the narrow window's widest distance.</summary>
    /// <remarks>
    /// <para>Purpose: After a change of shape, the old distance is brought inside the new limit.</para>
    /// <para>When to use: Run after a change to the limits.</para>
    /// <para>Expected outcome: Full coverage for each pair of shapes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShapeChangesStayCovered()
    {
        SurfaceFrame frame = GlobalFrame();
        foreach (double from in Aspects)
        {
            foreach (double to in Aspects)
            {
                var narrow = new CameraLimits(frame.WorldWidth, frame.WorldDepth, wraps: true, from);
                var wide = new CameraLimits(frame.WorldWidth, frame.WorldDepth, wraps: true, to);
                CameraPose pose = new CameraPose(frame.WorldWidth / 3.0, 0, narrow.MaxDistance, 37.0).WithDistance(narrow.MaxDistance, wide);
                AssertCovered(frame, pose, to);
            }
        }
    }

    /// <summary>All four corners of a region's frame are in view at the widest distance, and the limit is tight.</summary>
    /// <remarks>
    /// <para>Purpose: A wide and a tall region, and Western Europe, in every window shape. A distance 2 percent smaller cuts a corner off.</para>
    /// <para>When to use: Run after a change to the limits.</para>
    /// <para>Expected outcome: Every corner inside the footprint at the limit and one outside at 98 percent of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RegionCornersAreInView()
    {
        SurfaceFrame europe = SurfaceFrames.ForMap(_maps.Map("western_europe"), new MillerProjection(), 6);
        (double Width, double Depth)[] sizes = [(400, 100), (100, 160), (europe.WorldWidth, europe.WorldDepth)];
        foreach ((double width, double depth) in sizes)
        {
            foreach (double aspect in Aspects)
            {
                var limits = new CameraLimits(width, depth, wraps: false, aspect);
                (double X, double Z)[] corners = [(-width / 2, -depth / 2), (width / 2, -depth / 2), (width / 2, depth / 2), (-width / 2, depth / 2)];
                var at = CameraFootprint.Corners(new CameraPose(0, 0, limits.MaxDistance, 0), aspect);
                var tight = CameraFootprint.Corners(new CameraPose(0, 0, limits.MaxDistance * 0.98, 0), aspect);
                Assert.All(corners, corner => Assert.True(Inside(at, corner, 1e-6), $"{width}x{depth} at {aspect}: {corner} is out of view"));
                Assert.Contains(corners, corner => !Inside(tight, corner, 0.0));
            }
        }
    }

    /// <summary>The farthest distance is the farthest corner, grows with the distance and ignores the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The far plane of the camera follows this value, and a fixed far plane lost ground at the widest view of Eastern Europe in a tall window.</para>
    /// <para>When to use: Run after a change to the footprint.</para>
    /// <para>Expected outcome: Equal to the distance to the farthest corner, in proportion to the distance while the tilt holds, and above the distance itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FarthestDistanceFollowsTheFootprint()
    {
        foreach (double aspect in Aspects)
        {
            var pose = new CameraPose(300, -200, 30, 70);
            (double x, double y, double z) = pose.Position();
            double expected = CameraFootprint.Corners(pose, aspect).Max(corner => Math.Sqrt(Math.Pow(corner.X - x, 2) + (y * y) + Math.Pow(corner.Z - z, 2)));
            Assert.Equal(expected, CameraFootprint.FarthestDistance(30, aspect), 6);
            Assert.Equal(CameraFootprint.FarthestDistance(30, aspect) * 3.0, CameraFootprint.FarthestDistance(90, aspect), 6);
            Assert.True(CameraFootprint.FarthestDistance(30, aspect) > 30);
            Assert.True(CameraFootprint.FarthestDistance(400, aspect) > 400);
        }
    }

    /// <summary>Tells whether a point is inside the convex quadrilateral of a footprint.</summary>
    /// <remarks>
    /// <para>Purpose: A point is in view when it is on the inner side of all four edges.</para>
    /// <para>When to use: By <see cref="RegionCornersAreInView"/>.</para>
    /// <para>Expected outcome: True inside, with a slack for rounding.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="quad">The four corners in order.</param>
    /// <param name="point">The point.</param>
    /// <param name="slack">The distance outside that still counts as inside.</param>
    private static bool Inside(System.Collections.Immutable.ImmutableArray<(double X, double Z)> quad, (double X, double Z) point, double slack)
    {
        for (int index = 0; index < 4; index++)
        {
            (double ax, double az) = quad[index];
            (double bx, double bz) = quad[(index + 1) % 4];
            double length = Math.Sqrt(Math.Pow(bx - ax, 2) + Math.Pow(bz - az, 2));
            double side = (((bx - ax) * (point.Z - az)) - ((bz - az) * (point.X - ax))) / length;
            if (side < -slack)
            {
                return false;
            }
        }

        return true;
    }
}
