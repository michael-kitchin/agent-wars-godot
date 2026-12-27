using AgentWars.Presentation.Build;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Tests where a build panel stands and how it leans.</summary>
/// <remarks>
/// <para>Purpose: The panel is between the hex center and the camera and leans back.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PanelGeometryTests
{
    /// <summary>The panel stands a radius and a half toward the camera at every turn.</summary>
    /// <param name="yaw">The camera's turn.</param>
    /// <param name="x">The expected X from the center.</param>
    /// <param name="z">The expected Z from the center.</param>
    [Theory]
    [InlineData(0.0, 0.0, 3.0)]
    [InlineData(90.0, 3.0, 0.0)]
    [InlineData(180.0, 0.0, -3.0)]
    [InlineData(270.0, -3.0, 0.0)]
    public void ThePanelStandsTowardTheCamera(double yaw, double x, double z)
    {
        PanelPlace place = PanelGeometry.Place(10.0, 20.0, yaw);
        Assert.Equal(10.0 + x, place.X, 9);
        Assert.Equal(20.0 + z, place.Z, 9);
        (double cameraX, _, double cameraZ) = new CameraPose(10.0, 20.0, 100.0, yaw).Position();
        Assert.True(((cameraX - 10.0) * (place.X - 10.0)) + ((cameraZ - 20.0) * (place.Z - 20.0)) > 0.0);
    }

    /// <summary>The face starts at the clearance and leans back from there.</summary>
    [Fact]
    public void TheFaceLeansBack()
    {
        var corners = PanelGeometry.FaceCorners(new PanelPlace(0.0, 0.0, 0.0), 5.0);
        double lean = PanelGeometry.LeanDegrees * Math.PI / 180.0;
        double front = PanelGeometry.Thickness / 2.0 * Math.Sin(lean);
        Assert.Equal(5.0 + PanelGeometry.Clearance + front, corners[0].Y, 9);
        Assert.Equal(corners[0].Y + (PanelGeometry.Height * Math.Cos(lean)), corners[3].Y, 9);
        Assert.Equal(PanelGeometry.Height * Math.Sin(lean), corners[0].Z - corners[3].Z, 9);
        Assert.Equal(PanelGeometry.Width, corners[1].X - corners[0].X, 9);
        Assert.True(corners[0].X < 0.0);
    }
}
