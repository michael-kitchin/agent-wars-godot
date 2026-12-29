using System.Collections.Immutable;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the triangles of a wall on the ground.</summary>
/// <remarks>
/// <para>Purpose: The cap follows the terrain, the wall starts below it, and every face looks outward.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WallMeshTests
{
    /// <summary>A straight open part along the X axis.</summary>
    private static readonly WallPart Straight = new([new PlanePoint(0.0, 0.0), new PlanePoint(4.0, 0.0)], Closed: false, 1.0, 0.5);

    /// <summary>A slope that rises along X and along Z.</summary>
    /// <param name="x">The world X.</param>
    /// <param name="z">The world Z.</param>
    private static double Slope(double x, double z) => (0.5 * x) + z;

    /// <summary>The cap is level across and follows the slope, and the bottom is below both sides.</summary>
    [Fact]
    public void TheWallFollowsTheGround()
    {
        WallSolid solid = WallMesh.Of(Straight, Slope);

        Assert.All(solid.Caps, point => Assert.Equal((0.5 * point.X) + 0.5, point.Y, 9));
        Assert.All(solid.Sides, point => Assert.True(point.Y >= (0.5 * point.X) - 0.5 - WallDimensions.Sink - 1e-9));
        Assert.Contains(solid.Sides, point => Math.Abs(point.Y - (Slope(point.X, -0.5) - WallDimensions.Sink)) < 1e-9);
    }

    /// <summary>Caps look up, and sides and ends look away from the wall's middle.</summary>
    [Fact]
    public void EveryFaceLooksOutward()
    {
        WallSolid solid = WallMesh.Of(Straight, (_, _) => 0.0);
        var middle = new HintPoint(2.0, 0.2, 0.0);

        Assert.All(Faces(solid.Caps), face => Assert.True(face.Normal.Y > 0.0));
        Assert.All(Faces(solid.Sides), face => Assert.True(face.Normal.Dot(face.Middle - middle) > 0.0));
        Assert.Equal(2 * 8, Faces(solid.Caps).Length);
        Assert.Equal((4 * 8) + 4, Faces(solid.Sides).Length);
    }

    /// <summary>A closed part has no ends.</summary>
    [Fact]
    public void AClosedPartHasNoEnds()
    {
        var square = new WallPart([new PlanePoint(1.0, 1.0), new PlanePoint(-1.0, 1.0), new PlanePoint(-1.0, -1.0), new PlanePoint(1.0, -1.0)], Closed: true, 0.2, 0.5);

        Assert.Equal(4 * 8 * 4, Faces(WallMesh.Of(square, (_, _) => 0.0).Sides).Length);
    }

    /// <summary>Gives the middle and the outward normal of each triangle, as the engine works it out.</summary>
    /// <param name="corners">Three corners for each triangle.</param>
    private static ImmutableArray<(HintPoint Middle, HintPoint Normal)> Faces(ImmutableArray<HintPoint> corners) =>
    [
        .. Enumerable.Range(0, corners.Length / 3).Select(index =>
        {
            (HintPoint a, HintPoint b, HintPoint c) = (corners[index * 3], corners[(index * 3) + 1], corners[(index * 3) + 2]);
            return ((a + b + c) * (1.0 / 3.0), (c - a).Cross(b - a));
        }),
    ];
}
