using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the meshes of a piece.</summary>
/// <remarks>
/// <para>Purpose: The layers have their size, chamfer and groove, and every triangle faces out.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PieceMeshTests
{
    /// <summary>A stack is as wide as the radius and as high as its layers, with a chamfer on each layer and a groove in it.</summary>
    /// <param name="layers">The layers.</param>
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(PieceGeometry.MaxLayers)]
    public void AStackHasItsSizeChamferAndGroove(int layers)
    {
        PieceMeshData mesh = PieceMesh.Layers(layers);
        Assert.Equal((layers * PieceMesh.Segments * 5 * 4) + (2 * (PieceMesh.Segments + 1)), mesh.Positions.Length);
        Assert.Equal(mesh.Positions.Length, mesh.Normals.Length);
        double[] radii = [.. mesh.Positions.Select(point => Math.Sqrt((point.X * point.X) + (point.Z * point.Z)))];
        Assert.Equal(PieceGeometry.Radius, radii.Max(), 9);
        Assert.Equal(0.0, mesh.Positions.Min(point => point.Y), 9);
        Assert.Equal(PieceGeometry.StackHeight(layers), mesh.Positions.Max(point => point.Y), 9);
        Assert.Contains(radii, radius => Math.Abs(radius - (PieceGeometry.Radius - PieceGeometry.Chamfer)) < 1e-9);
        Assert.Contains(radii, radius => radius > PieceGeometry.Radius - PieceGeometry.Chamfer && radius < PieceGeometry.Radius - 1e-3);
    }

    /// <summary>Normals have length one, and each triangle is clockwise seen from the side they face.</summary>
    [Fact]
    public void EveryTriangleFacesOut()
    {
        foreach (PieceMeshData mesh in new[] { PieceMesh.Layers(2), PieceMesh.Tab(), PieceMesh.Ring(1.0, 1.2) })
        {
            Assert.All(mesh.Normals, normal => Assert.Equal(1.0, Math.Sqrt((normal.X * normal.X) + (normal.Y * normal.Y) + (normal.Z * normal.Z)), 9));
            for (int index = 0; index < mesh.Indices.Length; index += 3)
            {
                (double X, double Y, double Z) a = mesh.Positions[mesh.Indices[index]];
                (double X, double Y, double Z) b = mesh.Positions[mesh.Indices[index + 1]];
                (double X, double Y, double Z) c = mesh.Positions[mesh.Indices[index + 2]];
                (double X, double Y, double Z) n = mesh.Normals[mesh.Indices[index]];
                (double X, double Y, double Z) u = (b.X - a.X, b.Y - a.Y, b.Z - a.Z);
                (double X, double Y, double Z) v = (c.X - a.X, c.Y - a.Y, c.Z - a.Z);
                double facing = (((u.Y * v.Z) - (u.Z * v.Y)) * n.X) + (((u.Z * v.X) - (u.X * v.Z)) * n.Y) + (((u.X * v.Y) - (u.Y * v.X)) * n.Z);
                Assert.True(facing < 0.0, $"Triangle {index / 3} faces in.");
            }
        }
    }

    /// <summary>A tab is one layer at its own radius.</summary>
    [Fact]
    public void ATabIsOneSmallLayer()
    {
        PieceMeshData tab = PieceMesh.Tab();
        Assert.Equal(PieceGeometry.TabThickness, tab.Positions.Max(point => point.Y), 9);
        Assert.Equal(PieceGeometry.TabRadius, tab.Positions.Max(point => Math.Sqrt((point.X * point.X) + (point.Z * point.Z))), 9);
    }
}
