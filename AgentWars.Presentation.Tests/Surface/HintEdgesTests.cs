using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests which edges of the terrain models are drawn and how bright they are.</summary>
/// <remarks>
/// <para>Purpose: A line must follow a real edge only, at half the darker face.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HintEdgesTests
{
    /// <summary>Each corner's share with the two ends of the edge opposite it.</summary>
    private static List<(HintPoint A, HintPoint B, double Share)> EdgesOf(HintKind kind)
    {
        ImmutableArray<HintPoint> corners = HintMeshData.Of(kind);
        ImmutableArray<double> shares = HintEdges.Of(corners);
        return [.. Enumerable.Range(0, corners.Length).Select(corner => (corners[(corner - (corner % 3)) + ((corner + 1) % 3)], corners[(corner - (corner % 3)) + ((corner + 2) % 3)], shares[corner]))];
    }

    /// <summary>A block has its twelve edges and no diagonal, all a quarter as bright as its color.</summary>
    [Fact]
    public void ABlockHasNoDiagonals()
    {
        List<(HintPoint A, HintPoint B, double Share)> edges = EdgesOf(HintKind.Block);

        Assert.Equal(30, edges.Count);
        Assert.All(edges.Where(edge => edge.Share > 0.0), edge => Assert.Equal(1, new[] { edge.A.X - edge.B.X, edge.A.Y - edge.B.Y, edge.A.Z - edge.B.Z }.Count(part => Math.Abs(part) > 1e-9)));
        Assert.All(edges.Where(edge => edge.Share > 0.0), edge => Assert.Equal(0.25, edge.Share, 9));

        // The eight edges between two faces are seen from both, and the four on the ground belong to one side each.
        Assert.Equal((8 * 2) + 4, edges.Count(edge => edge.Share > 0.0));
    }

    /// <summary>Every slab of a heap of rubble has its twelve edges.</summary>
    [Fact]
    public void RubbleSlabsHaveTwelveEdgesEach() =>
        Assert.Equal(8 * 12 * 2, EdgesOf(HintKind.Rubble).Count(edge => edge.Share > 0.0));

    /// <summary>A dune's ridge is drawn at the brightness of a top, and every line is between a quarter and a half.</summary>
    [Fact]
    public void ADunesRidgeIsAnEdge()
    {
        (HintPoint _, HintPoint _, double share) = EdgesOf(HintKind.Dune).First(edge => edge.A.Y > 0.0 && edge.B.Y > 0.0);

        Assert.Equal(0.5, share, 9);
        foreach (HintKind kind in Enum.GetValues<HintKind>().Where(HintKinds.ShadesSides))
        {
            Assert.All(EdgesOf(kind), edge => Assert.True(edge.Share == 0.0 || edge.Share is >= 0.25 - 1e-9 and <= 0.5 + 1e-9, $"{kind} {edge.Share}"));
        }
    }

    /// <summary>A top's open edge is half its color, and a side's a quarter.</summary>
    [Fact]
    public void AnOpenEdgeTakesHalfItsOwnFace()
    {
        ImmutableArray<HintPoint> top = [new(0.0, 0.0, 0.0), new(1.0, 0.0, 0.0), new(0.0, 0.0, 1.0)];
        ImmutableArray<HintPoint> wall = [new(0.0, 0.0, 0.0), new(1.0, 0.0, 0.0), new(0.0, 1.0, 0.0)];

        Assert.All(HintEdges.Of(top), share => Assert.Equal(0.5, share, 9));
        Assert.All(HintEdges.Of(wall), share => Assert.Equal(0.25, share, 9));
    }
}
