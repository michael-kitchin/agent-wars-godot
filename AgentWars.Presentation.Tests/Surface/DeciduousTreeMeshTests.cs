using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the mesh of the deciduous tree.</summary>
/// <remarks>
/// <para>Purpose: The model must be a round crown of the cone's height on a short darker trunk, wound outward.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DeciduousTreeMeshTests
{
    /// <summary>The crown is as tall as the cone tree and no wider, and the trunk is shorter and darker.</summary>
    [Fact]
    public void ACrownOfTheConesHeightStandsOnADarkTrunk()
    {
        var corners = DeciduousTreeMesh.Corners();
        var trunk = corners.Where(corner => corner.Share < 1.0).Select(corner => corner.Point).ToArray();
        var crown = corners.Where(corner => corner.Share == 1.0).Select(corner => corner.Point).ToArray();

        Assert.Equal(0.0, corners.Min(corner => corner.Point.Y), 9);
        Assert.Equal(1.0, crown.Max(point => point.Y), 9);
        Assert.InRange(crown.Min(point => point.Y), 0.2, trunk.Max(point => point.Y));
        Assert.All(crown, point => Assert.InRange(Math.Sqrt((point.X * point.X) + (point.Z * point.Z)), 0.0, 0.36 + 1e-9));
        Assert.Equal(20 * 3, crown.Length);
        Assert.Equal(DeciduousTreeMesh.TrunkShare, corners[0].Share);
    }

    /// <summary>Every face winds clockwise seen from outside, as the engine's front faces do.</summary>
    [Fact]
    public void EveryCrownFaceFacesOutward()
    {
        var crown = DeciduousTreeMesh.Corners().Where(corner => corner.Share == 1.0).Select(corner => corner.Point).ToArray();
        var middle = new HintPoint(0.0, 0.64, 0.0);
        for (int first = 0; first < crown.Length; first += 3)
        {
            HintPoint a = crown[first];
            HintPoint normal = (crown[first + 2] - a).Cross(crown[first + 1] - a);
            Assert.True(normal.Dot(((a + crown[first + 1] + crown[first + 2]) * (1.0 / 3.0)) - middle) > 0.0);
        }
    }
}
