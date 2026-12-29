using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests which color each face of a wall takes.</summary>
/// <remarks>
/// <para>Purpose: Vertical faces are stone gray and horizontal faces take the controller's color.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WallSurfacesTests
{
    /// <summary>Walls of two controllers share one stone surface for their sides, and each color holds only tops.</summary>
    [Fact]
    public void SidesAreStoneAndTopsTakeTheControllersColor()
    {
        WallSolid solid = WallMesh.Of(new WallPart([new PlanePoint(0.0, 0.0), new PlanePoint(4.0, 0.0)], Closed: false, 1.0, 0.5), (_, _) => 0.0);
        RgbColor red = new(0xA0, 0x10, 0x40);
        RgbColor teal = new(0x10, 0x60, 0x60);
        var surfaces = new WallSurfaces();
        surfaces.Add(solid, red);
        surfaces.Add(solid, teal);
        surfaces.Add(solid, red);

        WallSurface[] result = [.. surfaces.Surfaces()];

        Assert.Equal([WallDimensions.SideColor, red, teal], result.Select(surface => surface.Color));
        Assert.Equal(3 * solid.Sides.Length, result[0].Triangles.Length);
        Assert.Equal(2 * solid.Caps.Length, result[1].Triangles.Length);
        Assert.All(result.Skip(1).SelectMany(surface => surface.Triangles), point => Assert.Equal(0.5, point.Y, 9));
        Assert.All(result.Skip(1), surface => Assert.False(surface.Snow));
    }
}
