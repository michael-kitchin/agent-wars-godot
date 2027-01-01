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

    /// <summary>Strips that meet at a corner share their joint lines, so that the corner is covered once with no gap.</summary>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void LinesThatMeetAtACornerShareTheirJoints(int count)
    {
        SurfaceFrame frame = BattleSamples.LocalFrame();
        HexEdge[] edges = CornerEdges(count);
        FrontLineVertex[] corners = [.. Assert.Single(FrontLineStrips.Build(frame, edges)).Vertices];

        // The first corner of a strip's middle lane that another line continues is the shared one.
        FrontLineVertex[] joints = [.. edges.SelectMany((_, index) => JointEnd(corners.AsSpan(index * StripCorners, StripCorners).ToArray()))];

        // Every side of a strip ends on a point that exactly one side of a neighbor also ends on.
        FrontLineVertex[] sides = [.. joints.Where(vertex => Math.Abs(vertex.Across) == 1.0)];
        Assert.Equal(2 * count, sides.Length);
        int shared = sides.Count(side => sides.Count(other => Distance(side, other) < 1e-6) == 2);
        Assert.Equal(count == 3 ? 6 : 4, shared);
    }

    /// <summary>A line with nothing to join reaches half a width past its corners, where the shader ends it round.</summary>
    [Fact]
    public void ALooseLineReachesPastItsCorners()
    {
        SurfaceFrame frame = BattleSamples.LocalFrame();
        FrontLineColumn column = Assert.Single(FrontLineStrips.Build(frame, [HexGrid.EdgesFrom(BattleSamples.Hex)[0]]));

        Assert.Equal(-1.0, column.Vertices.Min(vertex => vertex.FromStart), 6);
        Assert.Equal(-1.0, column.Vertices.Min(vertex => vertex.FromEnd), 6);
    }

    /// <summary>The first edges of the sample hex's ring that meet at one corner: two of its sides, and with them the edge that leaves the corner outward.</summary>
    private static HexEdge[] CornerEdges(int count)
    {
        var sides = HexGrid.EdgesFrom(BattleSamples.Hex);
        HexEdge first = sides[0];
        HexEdge[] all = [.. HexGrid.Disk(BattleSamples.Hex, 1).SelectMany(cell => HexGrid.EdgesFrom(cell))];
        var corner = HexGrid.EdgeBoundary(first)[0];
        HexEdge[] meeting =
        [
            .. all.Where(edge => HexGrid.EdgeBoundary(edge).Any(point => Math.Abs(point.Latitude - corner.Latitude) < 1e-6 && Math.Abs(point.Longitude - corner.Longitude) < 1e-6))
                .DistinctBy(edge => Math.Round(HexGrid.EdgeBoundary(edge).Sum(point => point.Latitude + point.Longitude), 4)),
        ];
        Assert.Equal(3, meeting.Length);
        return [.. meeting.Take(count)];
    }

    /// <summary>The corners of a strip's joined end.</summary>
    private static FrontLineVertex[] JointEnd(FrontLineVertex[] strip)
    {
        int width = FrontLineStrips.Lanes + 1;
        FrontLineVertex[] start = strip[..width];
        return start[width / 2].FromStart >= FrontLineStrips.Joined - 1e-6 && start[width / 2].FromStart <= FrontLineStrips.Joined + 1e-6 ? start : strip[^width..];
    }

    private static double Distance(FrontLineVertex one, FrontLineVertex other) => Math.Sqrt(Math.Pow(one.X - other.X, 2) + Math.Pow(one.Z - other.Z, 2));

    /// <summary>Compares a strip's middle line with its edge's ends.</summary>
    private static void AssertAsLongAsItsEdge(SurfaceFrame frame, HexEdge edge, FrontLineColumn column)
    {
        var ends = HexGrid.EdgeBoundary(edge);
        WorldPoint from = frame.WorldAt(ends[0]);
        WorldPoint to = frame.WorldAt(ends[^1]);
        double x = frame.Wraps ? Math.IEEERemainder(to.X - from.X, frame.WorldWidth) : to.X - from.X;
        double length = Math.Sqrt((x * x) + Math.Pow(to.Z - from.Z, 2));
        FrontLineVertex[] middle = [.. column.Vertices.Where(vertex => vertex.Across == 0.0)];
        double drawn = Math.Sqrt(Math.Pow(middle[^1].X - middle[0].X, 2) + Math.Pow(middle[^1].Z - middle[0].Z, 2));
        Assert.Equal(length * (1.0 + (2.0 * FrontLineStrips.HalfWidthShare)), drawn, 6);
    }
}
