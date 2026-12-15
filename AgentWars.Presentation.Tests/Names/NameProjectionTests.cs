using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;
using static AgentWars.Presentation.Tests.Names.PlaceNameTestData;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the projection of name places onto the screen.</summary>
/// <remarks>
/// <para>Purpose: A name must be placed on the copy of the land that is in view, never behind the camera or outside a region's frame, and the cut of the pack to the view must reach over the antimeridian.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NameProjectionTests
{
    /// <summary>Makes a flat frame 64 units wide, a Miller map whose north edge is at 51 degrees.</summary>
    /// <remarks>
    /// <para>Purpose: A small ground for the cases.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: A frame that wraps or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wraps">Whether the frame wraps.</param>
    private static SurfaceFrame Frame(bool wraps) => new()
    {
        Projection = new MillerProjection(),
        West = -Math.PI,
        North = 1.0,
        TexelSize = 2.0 * Math.PI / 64.0,
        Columns = 64,
        Rows = 48,
        UnitsPerPlane = 64.0 / (2.0 * Math.PI),
        UnitsPerMeter = 0.5,
        Wraps = wraps,
    };

    /// <summary>Makes the projection of a flat ground for a camera.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the set-up of the cases.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: A projection on a 1920 by 1080 view with zero offsets unless given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="pose">The camera.</param>
    /// <param name="offsets">The column offsets, or null for zeros.</param>
    private static NameProjection Projection(SurfaceFrame frame, CameraPose pose, double[]? offsets = null) =>
        new(new DrawnGround(GroundFactory.Surface(frame, (_, _) => 0.0), 1.0), offsets ?? new double[TerrainColumns.Count], new CameraProjector(pose, 1920, 1080));

    /// <summary>An anchor under the camera's target is in the middle of the screen</summary>
    /// <remarks>
    /// <para>Purpose: The projection is the camera's own</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A point of the map under the target is at the middle, and east of it is to the right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAnchorUnderTheCamerasTargetIsInTheMiddleOfTheScreen()
    {
        SurfaceFrame frame = Frame(false);
        WorldPoint target = frame.WorldAt(new LatLng(10, 20));
        NameProjection projection = Projection(frame, new CameraPose(target.X, target.Z, 30, 0));
        (double X, double Y)? middle = projection.Anchor(10, 20);
        Assert.NotNull(middle);
        Assert.Equal(960, middle.Value.X, 3);
        Assert.Equal(540, middle.Value.Y, 3);
        Assert.True(projection.Anchor(10, 25)!.Value.X > 960);
    }

    /// <summary>A point behind the camera or outside the frame has no place</summary>
    /// <remarks>
    /// <para>Purpose: A name must not be placed where it cannot be seen</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null behind the camera, and null north of the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APointBehindTheCameraOrOutsideTheFrameHasNoPlace()
    {
        SurfaceFrame frame = Frame(false);
        WorldPoint target = frame.WorldAt(new LatLng(10, 20));
        NameProjection projection = Projection(frame, new CameraPose(target.X, target.Z, 3, 0));
        Assert.Null(projection.Anchor(-25, 20));
        Assert.Null(Projection(frame, new CameraPose(target.X, target.Z, 30, 0)).Anchor(70, 20));
    }

    /// <summary>A column's offset moves its names with it</summary>
    /// <remarks>
    /// <para>Purpose: On the global map the names follow the copy of the land that is in view</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Moving the column of a point by one world width moves the point out of view with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AColumnsOffsetMovesItsNamesWithIt()
    {
        SurfaceFrame frame = Frame(true);
        WorldPoint target = frame.WorldAt(new LatLng(10, 20));
        var pose = new CameraPose(target.X, target.Z, 30, 0);
        double[] offsets = new double[TerrainColumns.Count];
        (double X, double Y)? home = Projection(frame, pose, offsets).Anchor(10, 20);
        offsets[TerrainColumns.IndexOf(frame, target.X)] = frame.WorldWidth;
        (double X, double Y)? away = Projection(frame, pose, offsets).Anchor(10, 20);
        Assert.Equal(960, home!.Value.X, 3);
        Assert.True(Math.Abs(away!.Value.X - 960) > 960);
    }

    /// <summary>The geographic view reaches over the antimeridian</summary>
    /// <remarks>
    /// <para>Purpose: Names on both sides of 180 degrees must be looked at</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: With the camera at 180 degrees both a feature at 175 and one at minus 175 meet the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGeographicViewReachesOverTheAntimeridian()
    {
        SurfaceFrame frame = Frame(true);
        WorldPoint target = frame.WorldAt(new LatLng(10, 179.9));
        GeographicView view = NameProjection.ViewOf(frame, new CameraPose(target.X, target.Z, 12, 0), 16.0 / 9.0);
        Assert.True(view.Meets(Feature("east", PlaceNameKind.Country, [Anchor(10, 175, 1)])));
        Assert.True(view.Meets(Feature("west", PlaceNameKind.Country, [Anchor(10, -175, 1)])), view.ToString());
        Assert.False(view.Meets(Feature("far", PlaceNameKind.Country, [Anchor(10, 0, 1)])), view.ToString());
    }
}
