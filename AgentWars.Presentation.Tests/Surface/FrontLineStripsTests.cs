using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Battles;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the strips of the front lines.</summary>
/// <remarks>
/// <para>Purpose: A strip must lie along its edge, on the date line too.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class FrontLineStripsTests
{
    private const int StripCorners = (FrontLineStrips.Pieces + 1) * (FrontLineStrips.Lanes + 1);

    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The fixture.</param>
    public FrontLineStripsTests(MapFixture maps) => _maps = maps;

    /// <summary>An edge whose ends lie on opposite sides of the world gives one short strip in one column.</summary>
    [Fact]
    public void AnEdgeAcrossTheDateLineGivesAShortStrip()
    {
        SurfaceFrame frame = _maps.MillerSurface("global").Frame;
        HexEdge[] across =
        [
            .. _maps.Map("global").Hexes.Keys.Order()
                .SelectMany(cell => HexGrid.EdgesFrom(cell))
                .Where(edge =>
                {
                    var ends = HexGrid.EdgeBoundary(edge);
                    return Math.Abs(frame.WorldAt(ends[0]).X - frame.WorldAt(ends[^1]).X) > frame.WorldWidth / 2.0;
                }),
        ];
        Assert.True(frame.Wraps);
        Assert.NotEmpty(across);

        foreach (HexEdge edge in across)
        {
            FrontLineColumn column = Assert.Single(FrontLineStrips.Build(frame, [edge]));
            Assert.Equal(StripCorners, column.Vertices.Length);
            double span = column.Vertices.Max(vertex => vertex.X) - column.Vertices.Min(vertex => vertex.X);
            // Cells near the poles are stretched wide by the projection, so the bound is far above an ordinary edge.
            Assert.True(span < frame.WorldWidth / 4.0, $"The strip spans {span} of {frame.WorldWidth}.");
            AssertAsLongAsItsEdge(frame, edge, column);
        }
    }

    /// <summary>Every strip is as long as its edge and lies inside its column's mesh, on a world map and on a battle's surface.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryStripIsAsLongAsItsEdge(bool battle)
    {
        SurfaceFrame frame = battle ? BattleSamples.LocalFrame() : _maps.MillerSurface("western_europe").Frame;

        foreach (HexEdge edge in HexGrid.EdgesFrom(BattleSamples.Hex))
        {
            FrontLineColumn column = Assert.Single(FrontLineStrips.Build(frame, [edge]));
            AssertAsLongAsItsEdge(frame, edge, column);
            Assert.Equal(FrontLineStrips.Pieces * FrontLineStrips.Lanes * 6, column.Indices.Length);
            Assert.All(column.Indices, index => Assert.InRange(index, 0, column.Vertices.Length - 1));
        }
    }

    /// <summary>Strips in one column share a mesh, and no edges give none.</summary>
    [Fact]
    public void StripsOfAColumnShareAMesh()
    {
        SurfaceFrame frame = BattleSamples.LocalFrame();
        HexEdge edge = HexGrid.EdgesFrom(BattleSamples.Hex)[0];

        Assert.Empty(FrontLineStrips.Build(frame, []));
        Assert.Equal(2 * StripCorners, Assert.Single(FrontLineStrips.Build(frame, [edge, edge])).Vertices.Length);
    }

    /// <summary>Compares a strip's middle line with its edge's ends.</summary>
    private static void AssertAsLongAsItsEdge(SurfaceFrame frame, HexEdge edge, FrontLineColumn column)
    {
        var ends = HexGrid.EdgeBoundary(edge);
        WorldPoint from = frame.WorldAt(ends[0]);
        WorldPoint to = frame.WorldAt(ends[^1]);
        double x = frame.Wraps ? Math.IEEERemainder(to.X - from.X, frame.WorldWidth) : to.X - from.X;
        double length = Math.Sqrt((x * x) + Math.Pow(to.Z - from.Z, 2));
        FrontLineVertex[] middle = [.. column.Vertices.Where(vertex => vertex.Across == 0.0).OrderBy(vertex => vertex.Share)];
        double drawn = Math.Sqrt(Math.Pow(middle[^1].X - middle[0].X, 2) + Math.Pow(middle[^1].Z - middle[0].Z, 2));
        Assert.Equal(length, drawn, 6);
        Assert.Equal(FrontLineStrips.AlongLength, middle[^1].Along);
    }
}
