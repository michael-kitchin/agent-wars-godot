using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the arithmetic that turns a world point into a screen point.</summary>
/// <remarks>
/// <para>Purpose: The names are placed off the main thread with this instead of the engine's camera, so it must agree with the camera's own footprint.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CameraProjectorTests
{
    /// <summary>The target is the middle of the screen</summary>
    /// <remarks>
    /// <para>Purpose: The camera looks at its target</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At every rotation the target projects to the middle of a 1920 by 1080 view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTargetIsTheMiddleOfTheScreen()
    {
        foreach (double turn in new[] { 0.0, 33.0, 90.0, 215.0 })
        {
            var pose = new CameraPose(12.5, -7.0, 60.0, turn);
            (double X, double Y, double Scale)? at = new CameraProjector(pose, 1920, 1080).Project(12.5, 0.0, -7.0);
            Assert.NotNull(at);
            Assert.Equal(960.0, at.Value.X, 6);
            Assert.Equal(540.0, at.Value.Y, 6);
        }
    }

    /// <summary>The footprint corners are the corners of the screen</summary>
    /// <remarks>
    /// <para>Purpose: The projector and the footprint of the camera must agree</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each ground corner projects to a corner of the view, at two aspects and rotations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFootprintCornersAreTheCornersOfTheScreen()
    {
        foreach ((double width, double height, double turn) in new[] { (1920.0, 1080.0, 0.0), (1280.0, 720.0, 70.0), (1000.0, 1000.0, 300.0) })
        {
            var pose = new CameraPose(-3.0, 40.0, 80.0, turn);
            var projector = new CameraProjector(pose, width, height);
            (double X, double Z)[] corners = [.. CameraFootprint.Corners(pose, width / height)];
            (double X, double Y)[] expected = [(0, 0), (width, 0), (width, height), (0, height)];
            for (int index = 0; index < 4; index++)
            {
                (double X, double Y, double Scale)? at = projector.Project(corners[index].X, 0.0, corners[index].Z);
                Assert.NotNull(at);
                Assert.Equal(expected[index].X, at.Value.X, 4);
                Assert.Equal(expected[index].Y, at.Value.Y, 4);
            }
        }
    }

    /// <summary>A point behind the camera has no screen point</summary>
    /// <remarks>
    /// <para>Purpose: Names behind the camera must not be placed</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A point on the far side of the camera gives null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APointBehindTheCameraHasNoScreenPoint()
    {
        var pose = new CameraPose(0, 0, 60.0, 0);
        (double x, double y, double z) = pose.Position();
        Assert.Null(new CameraProjector(pose, 1920, 1080).Project(x, y + 5.0, z + 100.0));
    }

    /// <summary>The scale is the pixels of one world unit at the point's depth</summary>
    /// <remarks>
    /// <para>Purpose: The size of a cell on the screen follows from it</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At the target a unit is the view's height over 2 tan(22.5) times the distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheScaleIsThePixelsOfOneWorldUnitAtThePointsDepth()
    {
        var pose = new CameraPose(0, 0, 50.0, 0);
        (double X, double Y, double Scale)? at = new CameraProjector(pose, 1920, 1080).Project(0, 0, 0);
        Assert.Equal(1080.0 / (2.0 * Math.Tan(22.5 * Math.PI / 180.0) * 50.0), at!.Value.Scale, 6);
    }
}
