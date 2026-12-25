using AgentWars.Presentation.Splash;

namespace AgentWars.Presentation.Tests.Splash;

/// <summary>Tests the splash logo's ring.</summary>
/// <remarks>
/// <para>Purpose: Proves the counts, the normals, the radii, the refused sizes and the winding.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HexRingGeometryTests
{
    /// <summary>The splash's own sizes.</summary>
    private const double Outer = 1.0;

    /// <summary>The splash's band width.</summary>
    private const double Band = 0.16;

    /// <summary>The splash's depth.</summary>
    private const double Depth = 0.18;

    /// <summary>The ring has four faces on each of six sides.</summary>
    /// <remarks>
    /// <para>Purpose: A missing face would leave a hole.</para>
    /// <para>When to use: Run after a change to the geometry.</para>
    /// <para>Expected outcome: 96 vertices, 96 normals and 144 indices in range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRingHasEveryFace()
    {
        HexRingMesh ring = HexRingGeometry.Build(Outer, Band, Depth);

        Assert.Equal((96, 96, 144), (ring.Vertices.Length, ring.Normals.Length, ring.Indices.Length));
        Assert.All(ring.Indices, index => Assert.InRange(index, 0, 95));
        Assert.All(ring.Normals, normal => Assert.Equal(1.0, Math.Sqrt((normal.X * normal.X) + (normal.Y * normal.Y) + (normal.Z * normal.Z)), 9));
    }

    /// <summary>The corners lie on the outer and the inner radius, and the front faces look along +Z.</summary>
    /// <remarks>
    /// <para>Purpose: The band is as wide as asked, measured across an edge.</para>
    /// <para>When to use: Run after a change to the geometry.</para>
    /// <para>Expected outcome: Every corner at one of the two radii and at half the depth, both radii present, and 24 front corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCornersLieOnTheTwoRadii()
    {
        HexRingMesh ring = HexRingGeometry.Build(Outer, Band, Depth);
        double inner = Outer - (Band / Math.Cos(Math.PI / 6.0));
        double[] radii = [.. ring.Vertices.Select(vertex => Math.Sqrt((vertex.X * vertex.X) + (vertex.Y * vertex.Y)))];

        Assert.All(radii, radius => Assert.True(Math.Abs(radius - Outer) < 1e-9 || Math.Abs(radius - inner) < 1e-9, $"Radius {radius}"));
        Assert.Contains(radii, radius => Math.Abs(radius - Outer) < 1e-9);
        Assert.Contains(radii, radius => Math.Abs(radius - inner) < 1e-9);
        Assert.All(ring.Vertices, vertex => Assert.Equal(Depth / 2.0, Math.Abs(vertex.Z), 9));
        Assert.Equal(24, ring.Normals.Count(normal => normal == (0.0, 0.0, 1.0)));
        Assert.Contains((0.0, Outer), ring.Vertices.Select(vertex => (Math.Round(vertex.X, 9), Math.Round(vertex.Y, 9))));
    }

    /// <summary>Every triangle is clockwise seen from the side its normal points to.</summary>
    /// <remarks>
    /// <para>Purpose: Godot draws clockwise faces and culls the others.</para>
    /// <para>When to use: Run after a change to the geometry.</para>
    /// <para>Expected outcome: Each triangle's cross product points against its normal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTriangleIsClockwiseFromOutside()
    {
        HexRingMesh ring = HexRingGeometry.Build(Outer, Band, Depth);

        for (int at = 0; at < ring.Indices.Length; at += 3)
        {
            (double X, double Y, double Z) a = ring.Vertices[ring.Indices[at]];
            (double X, double Y, double Z) b = ring.Vertices[ring.Indices[at + 1]];
            (double X, double Y, double Z) c = ring.Vertices[ring.Indices[at + 2]];
            (double X, double Y, double Z) n = ring.Normals[ring.Indices[at]];
            double x = ((b.Y - a.Y) * (c.Z - a.Z)) - ((b.Z - a.Z) * (c.Y - a.Y));
            double y = ((b.Z - a.Z) * (c.X - a.X)) - ((b.X - a.X) * (c.Z - a.Z));
            double z = ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));

            Assert.True((x * n.X) + (y * n.Y) + (z * n.Z) < 0.0, $"Triangle at index {at}");
        }
    }

    /// <summary>Sizes that make no ring are refused.</summary>
    /// <remarks>
    /// <para>Purpose: A band that reaches the middle leaves no hole.</para>
    /// <para>When to use: Run after a change to the checks.</para>
    /// <para>Expected outcome: An argument exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0.0, 0.1, 0.1)]
    [InlineData(1.0, 0.0, 0.1)]
    [InlineData(1.0, 0.1, 0.0)]
    [InlineData(1.0, -0.1, 0.1)]
    [InlineData(1.0, 0.87, 0.1)]
    public void SizesThatMakeNoRingAreRefused(double outer, double band, double depth) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => HexRingGeometry.Build(outer, band, depth));
}
