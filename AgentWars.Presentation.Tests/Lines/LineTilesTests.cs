using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Lines;

/// <summary>Tests the cutting of lines into tiles and the ribbons made from them.</summary>
/// <remarks>
/// <para>Purpose: Proves that no piece crosses the edge of its tile, that no step of a ribbon is longer than 0.3 units, that nothing is lost or added, that a line over the 180th meridian ends at one edge and goes on at the other, and that the camera finds the tiles on both sides of it.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All rules hold on a small made-up frame, and the length rule on the real global map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class LineTilesTests(MapFixture maps)
{
    /// <summary>The shared fixture of loaded maps.</summary>
    private readonly MapFixture _maps = maps;

    /// <summary>The slack that floating point may take from a limit.</summary>
    private const double Slack = 1e-6;

    /// <summary>Makes a frame 64 units wide and 48 deep.</summary>
    /// <remarks>
    /// <para>Purpose: A small frame whose tiles are 4 units wide and 12 rows deep.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A Miller frame that wraps or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wraps">Whether the frame wraps.</param>
    private static SurfaceFrame Frame(bool wraps) => new()
    {
        Projection = new MillerProjection(),
        West = -Math.PI,
        North = 1.0,
        TexelSize = 2.0 * Math.PI / 64.0,
        Columns = 64,
        Rows = 48,
        UnitsPerPlane = 64.0 / (2.0 * Math.PI),
        UnitsPerMeter = 0.5,
        Wraps = wraps,
    };

    /// <summary>Makes a line through places given in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test say where a line goes on the map instead of in degrees.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A road whose points are the latitudes and longitudes under the places.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="places">The world X and Z of each point.</param>
    private static GroundLine Line(SurfaceFrame frame, params (double X, double Z)[] places) =>
        new(GroundLineKind.Road, [.. places.Select(place => frame.LatLngAtWorld(place.X, place.Z))]);

    /// <summary>Gives the length of a piece's points.</summary>
    /// <remarks>
    /// <para>Purpose: Adds up a piece for the length tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The sum of the steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points.</param>
    private static double Length(ImmutableArray<WorldPoint> points)
    {
        double sum = 0.0;
        for (int index = 1; index < points.Length; index++)
        {
            sum += Math.Sqrt(Math.Pow(points[index].X - points[index - 1].X, 2) + Math.Pow(points[index].Z - points[index - 1].Z, 2));
        }

        return sum;
    }

    /// <summary>No piece crosses the edge of its tile and no step of a ribbon is long.</summary>
    /// <remarks>
    /// <para>Purpose: A zigzag line that crosses many tiles is cut, and then every point lies in its tile's box, and the ribbon of each tile has steps of 0.3 units at most.</para>
    /// <para>When to use: Run it after changing the cutting or the ribbon.</para>
    /// <para>Expected outcome: Every point inside its tile and no long step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoPieceCrossesATileEdgeAndNoStepIsLong()
    {
        SurfaceFrame frame = Frame(wraps: true);
        GroundLine line = Line(frame, (-28, -20), (-11, 17), (3, -15), (9, 20), (27, -9), (31, 10));
        var tiles = LineTiles.Build(frame, [line]);
        var ground = new DrawnGround(GroundFactory.Surface(frame, (_, _) => 100.0), 1.0);

        Assert.True(tiles.All.Count() > 10);
        foreach (LineTile tile in tiles.All)
        {
            foreach (LinePiece piece in tile.Pieces)
            {
                foreach (WorldPoint point in piece.Points)
                {
                    Assert.InRange(point.X, tile.Bounds.MinX - Slack, tile.Bounds.MaxX + Slack);
                    Assert.InRange(point.Z, tile.Bounds.MinZ - Slack, tile.Bounds.MaxZ + Slack);
                }
            }

            LineMeshData mesh = LineMesh.Build(ground, tile);
            int vertex = 0;
            foreach (int count in mesh.PointCounts)
            {
                for (int point = 1; point < count; point++)
                {
                    int a = (vertex + ((point - 1) * 2)) * 3;
                    int b = (vertex + (point * 2)) * 3;
                    double step = Math.Sqrt(Math.Pow(mesh.Positions[b] - mesh.Positions[a], 2) + Math.Pow(mesh.Positions[b + 2] - mesh.Positions[a + 2], 2));
                    Assert.True(step <= LineMesh.MaxSpacing + Slack, $"a step of {step} units in tile {tile.Column}:{tile.Row}");
                }

                vertex += count * 2;
            }

            Assert.Equal(mesh.Positions.Length / 3, mesh.Sides.Length);
            Assert.All(mesh.Sides, side => Assert.True(side is -1f or 1f));
        }
    }

    /// <summary>All tiles together hold the length of the line.</summary>
    /// <remarks>
    /// <para>Purpose: Cutting must neither lose nor add a piece. The sum of the pieces equals the line's own length to within 0.1%.</para>
    /// <para>When to use: Run it after changing the cutting.</para>
    /// <para>Expected outcome: The two lengths agree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AllTilesTogetherHoldTheLengthOfTheLine()
    {
        SurfaceFrame frame = Frame(wraps: true);
        GroundLine line = Line(frame, (-28, -20), (-11, 17), (3, -15), (9, 20), (27, -9), (31, 10));
        double expected = 0.0;
        WorldPoint[] places = [.. line.Points.Select(frame.WorldAt)];
        for (int index = 1; index < places.Length; index++)
        {
            expected += Math.Sqrt(Math.Pow(places[index].X - places[index - 1].X, 2) + Math.Pow(places[index].Z - places[index - 1].Z, 2));
        }

        double held = LineTiles.Build(frame, [line]).All.Sum(tile => tile.Pieces.Sum(piece => Length(piece.Points)));

        Assert.Equal(expected, held, expected * 0.001);
    }

    /// <summary>The real global map keeps the length of its lines.</summary>
    /// <remarks>
    /// <para>Purpose: The same rule on the committed roads, railways and borders of the global map, where lines cross the 180th meridian.</para>
    /// <para>When to use: Run it after changing the cutting or the packs.</para>
    /// <para>Expected outcome: The tiles hold the length of the lines within 0.1%.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGlobalMapKeepsTheLengthOfItsLines()
    {
        SurfaceFrame frame = SurfaceFrames.ForMap(_maps.Map("global"), new MillerProjection(), 5);
        GroundLineData data = GroundLineData.Load(PackFolder.Root(), MapCatalog.GlobalId);
        double expected = 0.0;
        foreach (GroundLine line in data.Lines)
        {
            WorldPoint previous = frame.WorldAt(line.Points[0]);
            foreach (var point in line.Points.Skip(1))
            {
                WorldPoint place = frame.WorldAt(point);
                double dx = place.X - previous.X;
                dx -= Math.Round(dx / frame.WorldWidth) * frame.WorldWidth;
                expected += Math.Sqrt((dx * dx) + Math.Pow(place.Z - previous.Z, 2));
                previous = place;
            }
        }

        double held = LineTiles.Build(frame, data.Lines).All.Sum(tile => tile.Pieces.Sum(piece => Length(piece.Points)));

        Assert.InRange(held / expected, 0.999, 1.001);
    }

    /// <summary>A line that goes round the back of a region draws nothing across it.</summary>
    /// <remarks>
    /// <para>Purpose: On a map that does not wrap, two neighboring points on either side of the meridian opposite the middle land at opposite edges, and no straight piece may join them.</para>
    /// <para>When to use: Run it after changing the cutting.</para>
    /// <para>Expected outcome: No tile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALineThroughTheFarSideDoesNotCrossARegion()
    {
        SurfaceFrame frame = Frame(wraps: false);
        double latitude = frame.LatLngAtWorld(0.0, 0.0).Latitude;
        var line = new GroundLine(GroundLineKind.NationalBorder, [new(latitude, 179.0), new(latitude, -179.0)]);

        Assert.Empty(LineTiles.Build(frame, [line]).All);
    }

    /// <summary>A region keeps a line that lies inside it whole.</summary>
    /// <remarks>
    /// <para>Purpose: The break is only for the far side of the world.</para>
    /// <para>When to use: Run it after changing the cutting.</para>
    /// <para>Expected outcome: The tiles hold the length of the line, and its pieces join end to end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARegionKeepsALineInsideItWhole()
    {
        SurfaceFrame frame = Frame(wraps: false);
        GroundLine line = Line(frame, (-15.0, 2.0), (15.0, 2.0));

        LinePiece[] pieces = [.. LineTiles.Build(frame, [line]).All.SelectMany(tile => tile.Pieces).OrderBy(piece => piece.StartDistance)];

        Assert.Equal(30.0, pieces.Sum(piece => Length(piece.Points)), 6);
        Assert.All(pieces.Zip(pieces.Skip(1)), pair => Assert.Equal(pair.First.Points[^1], pair.Second.Points[0]));
    }

    /// <summary>The borders on the far side of the world stay off the North America map.</summary>
    /// <remarks>
    /// <para>Purpose: The border pack holds the whole world, and the borders in Asia cross the meridian opposite that map's middle.</para>
    /// <para>When to use: Run it after changing the cutting or the border pack.</para>
    /// <para>Expected outcome: Every point of a piece of such a border lies within one of its real segments' lengths of one of its points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNorthAmericaMapHasNoBorderDrawnAcrossIt()
    {
        SurfaceFrame frame = SurfaceFrames.ForMap(_maps.Map("northern_america"), new MillerProjection(), 5);
        double halfCircle = Math.PI * frame.UnitsPerPlane;
        int crossing = 0;
        foreach (GroundLine line in GroundLineData.Load(PackFolder.Root(), "northern_america").Of(GroundLineKind.NationalBorder))
        {
            WorldPoint[] places = [.. line.Points.Select(frame.WorldAt)];
            if (!places.Zip(places.Skip(1)).Any(pair => Math.Abs(pair.Second.X - pair.First.X) > halfCircle))
            {
                continue;
            }

            crossing++;
            double longest = places.Zip(places.Skip(1), Distance).Where(step => step < halfCircle).DefaultIfEmpty().Max();
            foreach (WorldPoint point in LineTiles.Build(frame, [line]).All.SelectMany(tile => tile.Pieces).SelectMany(piece => piece.Points))
            {
                Assert.InRange(places.Min(place => Distance(place, point)), 0.0, longest + Slack);
            }
        }

        Assert.True(crossing > 0, "no national border crosses the far side of this map");
    }

    /// <summary>Gives the distance between two places.</summary>
    /// <remarks>
    /// <para>Purpose: The step lengths of the test above.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: World units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first place.</param>
    /// <param name="b">The second place.</param>
    private static double Distance(WorldPoint a, WorldPoint b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Z - b.Z, 2));

    /// <summary>A line over the 180th meridian ends at one edge and goes on at the other.</summary>
    /// <remarks>
    /// <para>Purpose: On a map that wraps, a line that leaves at the east edge comes back at the west edge with its distance along the line unbroken.</para>
    /// <para>When to use: Run it after changing the cutting.</para>
    /// <para>Expected outcome: A piece ends at the east edge in the last column, another starts at the west edge in the first column at the same distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALineOverTheMeridianEndsAtOneEdgeAndGoesOnAtTheOther()
    {
        SurfaceFrame frame = Frame(wraps: true);
        double half = frame.WorldWidth / 2.0;
        GroundLine line = Line(frame, (half - 5.0, 3.0), (half + 5.0, 3.0));
        var tiles = LineTiles.Build(frame, [line]);

        LinePiece east = tiles.All.Single(tile => tile.Column == 15).Pieces.Single();
        LinePiece west = tiles.All.Single(tile => tile.Column == 0).Pieces.Single();

        Assert.Equal(half, east.Points[^1].X, 6);
        Assert.Equal(-half, west.Points[0].X, 6);
        Assert.Equal(east.Points[^1].Z, west.Points[0].Z, 6);
        Assert.Equal(east.StartDistance + Length(east.Points), west.StartDistance, 6);
    }

    /// <summary>Near the 180th meridian the camera finds the tiles of both edges.</summary>
    /// <remarks>
    /// <para>Purpose: The first and the last column are neighbors on a map that wraps, and a tile beyond the edge comes with the number of widths to move it by.</para>
    /// <para>When to use: Run it after changing the search.</para>
    /// <para>Expected outcome: Tiles of column 15 with 0 widths and of column 0 with 1 width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NearTheMeridianFindsTilesOfBothEdges()
    {
        SurfaceFrame frame = Frame(wraps: true);
        double half = frame.WorldWidth / 2.0;
        var tiles = LineTiles.Build(frame, [Line(frame, (-half + 1.0, 0.0), (-half + 9.0, 0.0)), Line(frame, (half - 9.0, 0.0), (half - 1.0, 0.0))]);

        ImmutableArray<NearTile> near = tiles.Near(new GroundRect(half - 1.0, -1.0, half + 1.0, 1.0));

        Assert.Contains(near, tile => tile.Tile.Column == 15 && tile.WidthsFromHome == 0);
        Assert.Contains(near, tile => tile.Tile.Column == 0 && tile.WidthsFromHome == 1);
        Assert.Contains(near, tile => tile.Tile.Column == 1 && tile.WidthsFromHome == 1);
        Assert.DoesNotContain(near, tile => tile.Tile.Column == 7);
    }

    /// <summary>A region drops what lies outside its frame.</summary>
    /// <remarks>
    /// <para>Purpose: A map that does not wrap holds only the part of a line inside the frame, cut at its edge.</para>
    /// <para>When to use: Run it after changing the cutting.</para>
    /// <para>Expected outcome: The pieces lie within the frame and the length is that of the part inside.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARegionDropsWhatLiesOutsideItsFrame()
    {
        SurfaceFrame frame = Frame(wraps: false) with { West = -0.8, Columns = 32 };
        double half = frame.WorldWidth / 2.0;
        GroundLine line = Line(frame, (half - 10.0, 2.0), (half + 10.0, 2.0));

        var tiles = LineTiles.Build(frame, [line]);

        Assert.All(tiles.All, tile => Assert.True(tile.Column >= 11 && tile.Bounds.MaxX <= half + Slack));
        Assert.Equal(10.0, tiles.All.Sum(tile => tile.Pieces.Sum(piece => Length(piece.Points))), 3);
    }
}
