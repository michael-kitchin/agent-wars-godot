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

    /// <summary>The splash's chamfer.</summary>
    private const double Chamfer = 0.025;

    /// <summary>The ring has six faces on each of six sides.</summary>
    /// <remarks>
    /// <para>Purpose: A missing face would leave a hole.</para>
    /// <para>When to use: Run after a change to the geometry.</para>
    /// <para>Expected outcome: 144 vertices, 144 normals and 216 indices in range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRingHasEveryFace()
    {
        HexRingMesh ring = HexRingGeometry.Build(Outer, Band, Depth, Chamfer);

        Assert.Equal((144, 144, 216), (ring.Vertices.Length, ring.Normals.Length, ring.Indices.Length));
        Assert.All(ring.Indices, index => Assert.InRange(index, 0, 143));
        Assert.All(ring.Normals, normal => Assert.Equal(1.0, Math.Sqrt((normal.X * normal.X) + (normal.Y * normal.Y) + (normal.Z * normal.Z)), 9));
    }

    /// <summary>The corners lie on four radii and three depths, and the front and back faces look along Z.</summary>
    /// <remarks>
    /// <para>Purpose: The bevel is as wide as asked, measured across an edge, and as deep.</para>
    /// <para>When to use: Run after a change to the geometry.</para>
    /// <para>Expected outcome: Every corner at one of the four radii and at one of the three depths, all present, 24 front and 24 back corners,
    /// and every bevel leaning at 45°.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCornersLieOnTheBeveledProfile()
    {
        HexRingMesh ring = HexRingGeometry.Build(Outer, Band, Depth, Chamfer);
        double across = Math.Cos(Math.PI / 6.0);
        double inner = Outer - (Band / across);
        double[] expected = [Outer, Outer - (Chamfer / across), inner, inner + (Chamfer / across)];
        double[] depths = [Depth / 2.0, -Depth / 2.0, (Depth / 2.0) - Chamfer];
        double[] radii = [.. ring.Vertices.Select(vertex => Math.Sqrt((vertex.X * vertex.X) + (vertex.Y * vertex.Y)))];

        Assert.All(radii, radius => Assert.Contains(expected, value => Math.Abs(radius - value) < 1e-9));
        Assert.All(expected, value => Assert.Contains(radii, radius => Math.Abs(radius - value) < 1e-9));
        Assert.All(ring.Vertices, vertex => Assert.Contains(depths, z => Math.Abs(vertex.Z - z) < 1e-9));
        Assert.Equal(24, ring.Normals.Count(normal => normal == (0.0, 0.0, 1.0)));
        Assert.Equal(24, ring.Normals.Count(normal => normal == (0.0, 0.0, -1.0)));
        Assert.Equal(48, ring.Normals.Count(normal => Math.Abs(normal.Z - (Math.Sqrt(2.0) / 2.0)) < 1e-9));
        Assert.Contains((0.0, Outer), ring.Vertices.Select(vertex => (Math.Round(vertex.X, 9), Math.Round(vertex.Y, 9))));
    }

    /// <summary>A chamfer of 0 leaves the flat-cut prism.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the ring's outline apart from its bevel.</para>
    /// <para>When to use: Run after a change to the geometry.</para>
    /// <para>Expected outcome: Every corner on the outer or inner radius at half the depth.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChamferOfZeroGivesTheFlatCutRing()
    {
        HexRingMesh ring = HexRingGeometry.Build(Outer, Band, Depth, 0.0);
        double inner = Outer - (Band / Math.Cos(Math.PI / 6.0));

        Assert.All(ring.Vertices, vertex => Assert.Equal(Depth / 2.0, Math.Abs(vertex.Z), 9));
        Assert.All(ring.Vertices, vertex =>
        {
            double radius = Math.Sqrt((vertex.X * vertex.X) + (vertex.Y * vertex.Y));
            Assert.True(Math.Abs(radius - Outer) < 1e-9 || Math.Abs(radius - inner) < 1e-9, $"Radius {radius}");
        });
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
        HexRingMesh ring = HexRingGeometry.Build(Outer, Band, Depth, Chamfer);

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
    [InlineData(0.0, 0.1, 0.1, 0.01)]
    [InlineData(1.0, 0.0, 0.1, 0.01)]
    [InlineData(1.0, 0.1, 0.0, 0.0)]
    [InlineData(1.0, -0.1, 0.1, 0.01)]
    [InlineData(1.0, 0.87, 0.1, 0.01)]
    [InlineData(1.0, 0.1, 0.1, -0.01)]
    [InlineData(1.0, 0.1, 0.1, 0.05)]
    [InlineData(1.0, 0.5, 0.1, 0.1)]
    public void SizesThatMakeNoRingAreRefused(double outer, double band, double depth, double chamfer) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => HexRingGeometry.Build(outer, band, depth, chamfer));
}
