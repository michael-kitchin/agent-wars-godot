using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the shape of a coin's rounded rim.</summary>
/// <remarks>
/// <para>Purpose: The rim must stay between its radii, rise by its crown, close around, and have unit normals that face the way the triangles do.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CoinRimTests
{
    /// <summary>The radius used in the tests.</summary>
    private const double Radius = 1.6;

    /// <summary>The face height used in the tests.</summary>
    private const double Face = 0.175;

    /// <summary>Every vertex lies between the inner and the full radius.</summary>
    /// <remarks>
    /// <para>Purpose: The rim must not stray onto the face or past the coin's side.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each distance from the axis is within 0.895 to 1.0 of the radius.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryVertexLiesBetweenTheRadii()
    {
        Assert.All(CoinRim.Positions(Radius, Face), point =>
        {
            double distance = Math.Sqrt((point.X * point.X) + (point.Z * point.Z));
            Assert.InRange(distance, (Radius * CoinRim.InnerShare) - 1e-9, Radius + 1e-9);
        });
    }

    /// <summary>The crown is the highest point and the face the lowest.</summary>
    /// <remarks>
    /// <para>Purpose: The rim rises 0.06 above the face and meets it at both edges.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The highest vertex is at the face plus the crown, the lowest at the face.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCrownRisesAboveTheFace()
    {
        var positions = CoinRim.Positions(Radius, Face);
        Assert.Equal(Face + CoinRim.Crown, positions.Max(point => point.Y), 6);
        Assert.Equal(Face, positions.Min(point => point.Y), 9);
    }

    /// <summary>The normals have unit length and never point down.</summary>
    /// <remarks>
    /// <para>Purpose: A bad normal would shade the rim wrongly.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Length 1 and a non-negative upward part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NormalsAreUnitAndFaceUp()
    {
        var normals = CoinRim.Normals(Radius);
        Assert.Equal(CoinRim.Positions(Radius, Face).Length, normals.Length);
        Assert.All(normals, normal =>
        {
            Assert.Equal(1.0, Math.Sqrt((normal.X * normal.X) + (normal.Y * normal.Y) + (normal.Z * normal.Z)), 9);
            Assert.True(normal.Y > 0.0);
        });
    }

    /// <summary>The ring closes and every triangle faces the way its normals do.</summary>
    /// <remarks>
    /// <para>Purpose: The last segment must join the first, every edge belongs to two triangles, and the engine's front faces wind clockwise, so a triangle's geometric normal is the negative of the cross product.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Indices in range, each edge used twice, and every triangle agrees with its vertex normals.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRingClosesAndTrianglesFaceTheirNormals()
    {
        var positions = CoinRim.Positions(Radius, Face);
        var normals = CoinRim.Normals(Radius);
        var indices = CoinRim.Indices();
        Assert.Equal(CoinRim.ProfileSteps * CoinRim.Segments * 6, indices.Length);
        Assert.All(indices, index => Assert.InRange(index, 0, positions.Length - 1));
        Dictionary<(int, int), int> uses = [];
        for (int triangle = 0; triangle < indices.Length; triangle += 3)
        {
            int a = indices[triangle];
            int b = indices[triangle + 1];
            int c = indices[triangle + 2];
            foreach ((int from, int to) in new[] { (a, b), (b, c), (c, a) })
            {
                (int, int) key = from < to ? (from, to) : (to, from);
                uses[key] = uses.GetValueOrDefault(key) + 1;
            }

            (double X, double Y, double Z) u = (positions[b].X - positions[a].X, positions[b].Y - positions[a].Y, positions[b].Z - positions[a].Z);
            (double X, double Y, double Z) v = (positions[c].X - positions[a].X, positions[c].Y - positions[a].Y, positions[c].Z - positions[a].Z);
            (double X, double Y, double Z) front = (-((u.Y * v.Z) - (u.Z * v.Y)), -((u.Z * v.X) - (u.X * v.Z)), -((u.X * v.Y) - (u.Y * v.X)));
            double facing = (front.X * normals[a].X) + (front.Y * normals[a].Y) + (front.Z * normals[a].Z);
            Assert.True(facing > 0.0, $"Triangle {triangle / 3} faces away from its normal.");
        }

        Assert.All(uses.Values, count => Assert.InRange(count, 1, 2));
        Assert.Equal(CoinRim.Segments * 2, uses.Values.Count(count => count == 1));
    }
}
