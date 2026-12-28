using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the fit of an outline on the ground through the tilted camera.</summary>
/// <remarks>
/// <para>Purpose: An observer's frame left units near the bottom and the corners off the screen, because the fit treated the tilted view as a flat one. The fit must show every point inside the open part of the window, and use it.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OutlineFitTests
{
    /// <summary>The window in these tests, in pixels.</summary>
    private static readonly (double Width, double Height) Window = (1920.0, 1080.0);

    /// <summary>The open part of the window: below a bar of 44 pixels and left of a console of 400.</summary>
    private static readonly VisibleMapArea Open = VisibleMapArea.Of(1920.0, 1080.0, 1520.0, 44.0);

    /// <summary>A map large enough that its zoom limit never binds.</summary>
    private static readonly CameraLimits Roomy = new(100000.0, 60000.0, false, 1920.0 / 1080.0);

    /// <summary>A box on the ground, as its corners and the middles of its edges.</summary>
    /// <param name="west">The X of the west edge.</param>
    /// <param name="north">The Z of the north edge.</param>
    /// <param name="east">The X of the east edge.</param>
    /// <param name="south">The Z of the south edge.</param>
    private static WorldPoint[] Box(double west, double north, double east, double south) =>
    [
        new(west, north), new((west + east) / 2.0, north), new(east, north),
        new(west, (north + south) / 2.0), new(east, (north + south) / 2.0),
        new(west, south), new((west + east) / 2.0, south), new(east, south),
    ];

    /// <summary>A box is shown whole inside the open part of the window, at every turn.</summary>
    /// <remarks>
    /// <para>Purpose: The near corners of a box stood outside the old flat fit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every point lies inside the open area, and the box reaches within a few pixels of two of its opposite edges, so the fit uses the space. The smaller boxes are fitted where the camera rises from its tilt toward a top view, as on regional maps and in battles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The camera's rotation.</param>
    /// <param name="width">The box's width.</param>
    /// <param name="depth">The box's depth.</param>
    [Theory]
    [InlineData(0.0, 4000.0, 1500.0)]
    [InlineData(0.0, 800.0, 2500.0)]
    [InlineData(37.0, 3000.0, 3000.0)]
    [InlineData(180.0, 1200.0, 400.0)]
    [InlineData(0.0, 120.0, 60.0)]
    [InlineData(0.0, 220.0, 120.0)]
    [InlineData(37.0, 260.0, 200.0)]
    [InlineData(90.0, 150.0, 300.0)]
    public void ABoxIsShownWholeAndTight(double turn, double width, double depth)
    {
        WorldPoint[] outline = Box(-width / 2.0 + 500.0, -depth / 2.0 - 300.0, width / 2.0 + 500.0, depth / 2.0 - 300.0);
        CameraPose pose = Assert.IsType<CameraPose>(OutlineFit.PoseFor(outline, [], turn, Window, Open, Roomy));
        Assert.Equal(turn, pose.RotationDegrees);
        Assert.True(OutlineFit.Inside(outline, pose, Window, Open));
        Assert.False(OutlineFit.Inside(outline, pose with { Distance = pose.Distance * 0.97 }, Window, Open));
    }

    /// <summary>The old flat fit leaves the near corners of a box outside the window.</summary>
    /// <remarks>
    /// <para>Purpose: Records the fault that the projected fit corrects.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The flat fit of a box small enough for the tilted view, centered on it, puts a point outside the whole window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFlatFitLeavesTheNearCornersOut()
    {
        WorldPoint[] outline = Box(-60.0, -27.0, 60.0, 27.0);
        var flat = new CameraPose(0.0, 0.0, CameraFit.Distance(120.0, 54.0, 0.0, Roomy), 0.0);
        Assert.Equal(CameraPose.TiltDegrees, flat.Tilt);
        Assert.False(OutlineFit.Inside(outline, flat, Window, VisibleMapArea.Of(1920.0, 1080.0, 1920.0, 0.0)));
    }

    /// <summary>A box larger than the widest view gets the widest view, placed to cut the least off.</summary>
    /// <remarks>
    /// <para>Purpose: Geography permitting: a map's zoom limit wins over the fit. Units spread around the world were cut off at both sides while the bottom of the window showed empty sea.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The pose stands at the widest distance and keeps more of a wide, shallow box inside the area than the pose centered on it, without moving the box off the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABoxTooLargeGetsTheWidestViewWithTheLeastCut()
    {
        var tight = new CameraLimits(2000.0, 1200.0, false, 1920.0 / 1080.0);
        WorldPoint[] outline = Box(-1500.0, -300.0, 1500.0, 300.0);
        CameraPose pose = Assert.IsType<CameraPose>(OutlineFit.PoseFor(outline, [], 0.0, Window, Open, tight));
        Assert.Equal(tight.MaxDistance, pose.Distance, 6);
        var centered = new CameraPose(0.0, 0.0, tight.MaxDistance, 0.0);
        Assert.True(InsideCount(outline, pose) >= InsideCount(outline, centered));
        Assert.True(InsideCount(outline, pose) > 0);
    }

    /// <summary>Counts the points shown inside the open area.</summary>
    /// <param name="outline">The points.</param>
    /// <param name="pose">The pose.</param>
    private static int InsideCount(WorldPoint[] outline, CameraPose pose) => outline.Count(point => OutlineFit.Inside([point], pose, Window, Open));

    /// <summary>Bad input gives no pose.</summary>
    /// <remarks>
    /// <para>Purpose: An empty outline, a window with no size or a point that is not finite cannot be framed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadInputGivesNoPose()
    {
        Assert.Null(OutlineFit.PoseFor([], [], 0.0, Window, Open, Roomy));
        Assert.Null(OutlineFit.PoseFor(Box(0, 0, 10, 10), [], 0.0, (0.0, 0.0), Open, Roomy));
        Assert.Null(OutlineFit.PoseFor([new WorldPoint(double.NaN, 0.0)], [], 0.0, Window, Open, Roomy));
    }
}
