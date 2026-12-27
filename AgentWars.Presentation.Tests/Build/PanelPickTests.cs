using System.Collections.Immutable;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks where a ray meets a panel's face.</summary>
/// <remarks>
/// <para>Purpose: Presses on panels rest on it.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: As each test says.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PanelPickTests
{
    /// <summary>A ray through the middle of a face meets it, and one beside it does not.</summary>
    /// <remarks>
    /// <para>Purpose: Only the face takes a press, and a nearer face gives a shorter distance.</para>
    /// <para>When to use: Run after a change to the panels' geometry.</para>
    /// <para>Expected outcome: A distance through the middle, none beside the face, and a smaller one for a face nearer the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARayMeetsOnlyTheFace()
    {
        ImmutableArray<(double X, double Y, double Z)> far = PanelGeometry.FaceCorners(new PanelPlace(0.0, 0.0, 0.0), 0.0);
        ImmutableArray<(double X, double Y, double Z)> near = PanelGeometry.FaceCorners(new PanelPlace(0.0, 2.0, 0.0), 0.0);
        double x = far.Average(corner => corner.X);
        double y = far.Average(corner => corner.Y);
        double z = far.Average(corner => corner.Z);
        var through = new GroundRayStart(x, y, z + 10.0, 0.0, 0.0, -1.0);
        double? middle = PanelPick.Hit(through, far);
        Assert.Equal(10.0, middle!.Value, 9);
        Assert.Null(PanelPick.Hit(through with { OriginX = x + PanelGeometry.Width }, far));
        Assert.True(PanelPick.Hit(through, near) < middle);
    }
}
