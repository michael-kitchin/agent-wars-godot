using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the edges that the border glow is measured from.</summary>
/// <remarks>
/// <para>Purpose: The shader trusts each edge's line and neighbor.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class CellEdgeTableTests
{
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The fixture.</param>
    public CellEdgeTableTests(MapFixture maps) => _maps = maps;

    /// <summary>Each edge's line passes through both of its ends, on the global map, across the 180th meridian too.</summary>
    [Fact]
    public void EveryEdgesLinePassesThroughBothEndsAndNeighborsPointBack()
    {
        MapSurface surface = _maps.MillerSurface("global");
        SurfaceFrame frame = surface.Frame;
        CellEdgeTable table = CellEdgeTable.Build(frame, surface.Cells);
        for (int number = 1; number <= surface.Cells.Length; number++)
        {
            HexCell cell = surface.Cells[number - 1];
            ImmutableArray<HexEdge> edges = HexGrid.EdgesFrom(cell);
            Assert.Equal(edges.Length, table.EdgeCount(number));
            WorldPoint middle = frame.WorldAt(HexGrid.Center(cell));
            for (int index = 0; index < edges.Length; index++)
            {
                CellEdge edge = table.Edge(number, index);
                Assert.True(edge.Distance > 0.0 && edge.Distance < frame.WorldWidth / 8.0, $"Edge {index} of {cell} is {edge.Distance} units from its middle.");
                ImmutableArray<LatLng> ring = HexGrid.EdgeBoundary(edges[index]);
                foreach (LatLng corner in new[] { ring[0], ring[^1] })
                {
                    WorldPoint at = frame.WorldAt(corner);
                    double x = at.X - middle.X;
                    x -= Math.Round(x / frame.WorldWidth) * frame.WorldWidth;
                    Assert.Equal(edge.Distance, (edge.NormalX * x) + (edge.NormalZ * (at.Z - middle.Z)), 6);
                }

                if (edge.Neighbor > 0)
                {
                    Assert.Contains(number, Enumerable.Range(0, table.EdgeCount(edge.Neighbor)).Select(other => table.Edge(edge.Neighbor, other).Neighbor));
                }
            }
        }
    }

    /// <summary>A pentagon has five edges and an empty sixth row, and other hexes have six.</summary>
    [Fact]
    public void APentagonHasFiveEdgesAndAnEmptyRow()
    {
        MapSurface surface = _maps.MillerSurface("global");
        ImmutableArray<HexCell> cells = [HexGrid.Pentagons(surface.Cells[0].Resolution)[0], surface.Cells[0]];
        CellEdgeTable table = CellEdgeTable.Build(surface.Frame, cells);

        Assert.Equal(5, table.EdgeCount(1));
        float[] encoded = table.Encode();
        int width = cells.Length + 1;
        Assert.Equal(width * CellEdgeTable.Rows * 4, encoded.Length);
        Assert.Equal([0f, 0f, 0f, 0f], encoded.AsSpan(((5 * width) + 1) * 4, 4).ToArray());
        Assert.All(Enumerable.Range(0, CellEdgeTable.Rows), row => Assert.Equal(0f, encoded[(row * width * 4) + 2]));
    }
}
