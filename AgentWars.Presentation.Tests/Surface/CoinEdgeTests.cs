using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the shape of a coin's edge.</summary>
/// <remarks>
/// <para>Purpose: The ring must close, the shades must stay in their range and every shade must be darker than the coin's face.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CoinEdgeTests
{
    /// <summary>The ring closes and every index is valid.</summary>
    /// <remarks>
    /// <para>Purpose: A gap would show as a missing wedge, and a bad index would crash the mesh.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 96 vertices, 288 indices all inside them, and every ring edge used by exactly two triangles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRingCloses()
    {
        var positions = CoinEdge.Positions(1.6, 0.175);
        var indices = CoinEdge.Indices();
        Assert.Equal(CoinEdge.Segments * 2, positions.Length);
        Assert.Equal(CoinEdge.Segments * 6, indices.Length);
        Assert.All(indices, index => Assert.InRange(index, 0, positions.Length - 1));
        Dictionary<(int, int), int> uses = [];
        for (int triangle = 0; triangle < indices.Length; triangle += 3)
        {
            for (int corner = 0; corner < 3; corner++)
            {
                int from = indices[triangle + corner];
                int to = indices[triangle + ((corner + 1) % 3)];
                (int, int) edge = (Math.Min(from, to), Math.Max(from, to));
                uses[edge] = uses.GetValueOrDefault(edge) + 1;
            }
        }

        int s = CoinEdge.Segments;
        for (int index = 0; index < s; index++)
        {
            int next = (index + 1) % s;
            Assert.Equal(1, uses[(Math.Min(index, next), Math.Max(index, next))]);
            Assert.Equal(1, uses[(s + Math.Min(index, next), s + Math.Max(index, next))]);
            Assert.Equal(2, uses[(index, s + index)]);
            Assert.Equal(2, uses[(Math.Min(next, s + index), Math.Max(next, s + index))]);
        }
    }

    /// <summary>The shades stay in their range and are darker than the face.</summary>
    /// <remarks>
    /// <para>Purpose: The edge must read as a shaded side, lightest at the upper left, and never as bright as the face.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Near-rim shades from 0.42 to 0.8, far-rim shades 0.8 of those, all below 1, and the lightest at the upper left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheShadesStayInRangeAndAreDarkerThanTheFace()
    {
        var shades = CoinEdge.Shades();
        Assert.Equal(CoinEdge.Segments * 2, shades.Length);
        Assert.All(shades, shade => Assert.InRange(shade, CoinEdge.DarkestShade * CoinEdge.FarRimShare - 1e-9, CoinEdge.LightestShade + 1e-9));
        Assert.All(shades, shade => Assert.True(shade < 1.0));
        for (int index = 0; index < CoinEdge.Segments; index++)
        {
            Assert.InRange(shades[index], CoinEdge.DarkestShade - 1e-9, CoinEdge.LightestShade + 1e-9);
            Assert.Equal(shades[index] * CoinEdge.FarRimShare, shades[CoinEdge.Segments + index], 9);
        }

        int lightest = Enumerable.Range(0, CoinEdge.Segments).MaxBy(index => shades[index]);
        double angle = lightest * 360.0 / CoinEdge.Segments;
        Assert.InRange(angle, 215.0, 235.0);
    }
}
