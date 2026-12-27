using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the sample coins, the trees and the route.</summary>
/// <remarks>
/// <para>Purpose: Proves the sample content is the same every time, that trees stand in their own hex and out of water and coins, that the parts of a route join at each column edge and across 180 degrees, and that the line stays above the ground.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class PlacementTests
{
    /// <summary>The shared loader of maps and surfaces.</summary>
    /// <remarks>
    /// <para>Purpose: Loads each map and builds each surface once.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The fixture that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapFixture _maps;

    /// <summary>Takes the shared fixture.</summary>
    /// <remarks>
    /// <para>Purpose: Lets xunit pass the collection fixture.</para>
    /// <para>When to use: Called by xunit.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    public PlacementTests(MapFixture maps) => _maps = maps;

    /// <summary>The sample coins and route are the same twice and sit on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the rules of <see cref="SampleBoard.Coins"/> and <see cref="SampleBoard.Route"/>.</para>
    /// <para>When to use: Run after a change to the board.</para>
    /// <para>Expected outcome: Distinct hexes on the map, one coin for each side, a stack of three, and a route of at least two hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [InlineData("global")]
    [InlineData("western_europe")]
    [InlineData("southern_africa")]
    [InlineData("eastern_europe")]
    public void CoinsAndRouteAreStable(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        SampleBoard first = SampleBoard.Create(map);
        SampleBoard second = SampleBoard.Create(map);
        Assert.Equal(first.Coins, second.Coins);
        Assert.Equal(first.Route, second.Route);
        Assert.Equal(first.Coins.Length, first.Coins.Select(coin => coin.Cell).Distinct().Count());
        Assert.All(first.Coins, coin => Assert.True(map.Hexes.ContainsKey(coin.Cell)));
        Assert.Contains(first.Coins, coin => coin.Count == 3);
        Assert.True(first.Coins.Length >= 4 + Math.Min(4, map.Homes.Length) - 1);
        Assert.True(first.Route.Length > 1);
        Assert.True(map.Hexes.ContainsKey(first.Route[0]) && map.Hexes.ContainsKey(first.Route[^1]), "the route starts or ends off the map");
        Assert.All(first.Route, cell => Assert.Equal(map.Profile.Resolutions.Strategic, cell.Resolution));
    }

    /// <summary>A route across 180 degrees is continuous on a region that does not wrap.</summary>
    /// <remarks>
    /// <para>Purpose: Such a region draws both sides of 180 degrees side by side, so the part beyond it must follow on and not jump a whole turn to the west.</para>
    /// <para>When to use: Run after a change to the route line.</para>
    /// <para>Expected outcome: No step of the line is longer than 1.3 units, and it ends at the last hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RouteCrosses180DegreesOnARegion()
    {
        var projection = new MillerProjection();
        var frame = new SurfaceFrame
        {
            Projection = projection,
            West = 160.0 * Math.PI / 180.0,
            North = projection.Project(new LatLng(20, 0)).Y,
            TexelSize = 40.0 * Math.PI / 180.0 / 160.0,
            Columns = 160,
            Rows = 160,
            UnitsPerPlane = 200.0,
            UnitsPerMeter = 0.01,
            Wraps = false,
        };
        HexCell from = HexGrid.CellAt(new LatLng(0, 172), 2);
        HexCell to = HexGrid.CellAt(new LatLng(0, -172), 2);
        var ground = new DrawnGround(GroundFactory.Surface(frame, (_, _) => 0), 1.0);

        ImmutableArray<(double X, double Y, double Z)> points = [.. RouteLine.Build(ground, [from, to]).SelectMany(part => part.Points)];

        Assert.All(points.Zip(points.Skip(1)), pair => Assert.True(Math.Abs(pair.Second.X - pair.First.X) < 1.3, $"jumps from {pair.First.X} to {pair.Second.X}"));
        Assert.Equal(frame.WorldAt(HexGrid.Center(to)).X, points[^1].X, 6);
    }

    /// <summary>Something that travels a long leg stays on its line.</summary>
    /// <remarks>
    /// <para>Purpose: A missile's coin left its line, because the line is a great circle and the coin went straight across the map.</para>
    /// <para>When to use: Run after a change to the route line.</para>
    /// <para>Expected outcome: From Britain to Japan, and from Japan to California across 180 degrees, each tenth of the leg is within one unit of a point of the line. The ends are the hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fromLng">The longitude of the start, at 51 degrees north.</param>
    /// <param name="toLng">The longitude of the end, at 36 degrees north.</param>
    [Theory]
    [InlineData(0, 139)]
    [InlineData(139, -121)]
    public void AMoverStaysOnItsLine(double fromLng, double toLng)
    {
        MapSurface surface = _maps.MillerSurface("global");
        SurfaceFrame frame = surface.Frame;
        HexCell from = HexGrid.CellAt(new LatLng(51, fromLng), 1);
        HexCell to = HexGrid.CellAt(new LatLng(36, toLng), 1);
        (double X, double Y, double Z)[] line = [.. RouteLine.Build(new DrawnGround(surface, 1.0), [from, to]).SelectMany(part => part.Points)];
        for (int tenth = 0; tenth <= 10; tenth++)
        {
            WorldPoint at = RouteLine.PointBetween(frame, from, to, tenth / 10.0);
            Assert.Contains(line, point => Math.Abs(point.X - at.X) < 1.0 && Math.Abs(point.Z - at.Z) < 1.0);
        }

        Assert.Equal(frame.WorldAt(HexGrid.Center(from)).X, RouteLine.PointBetween(frame, from, to, 0.0).X, 6);
        Assert.Equal(frame.WorldAt(HexGrid.Center(to)).X, RouteLine.PointBetween(frame, from, to, 1.0).X, 6);
    }

    /// <summary>Trees are the same twice, stand in their own hex, and avoid water and the coin.</summary>
    /// <remarks>
    /// <para>Purpose: Checks <see cref="HintPlacement"/> for trees on every forest hex of Western Europe.</para>
    /// <para>When to use: Run after a change to the placement.</para>
    /// <para>Expected outcome: Up to 40 trees in each forest hex, equal on two calls, with texels of their own cell, on land, and outside the coin's circle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TreesStandInTheirOwnHex()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        SurfaceFrame frame = surface.Frame;
        int forests = 0;
        int trees = 0;
        foreach (HexCell cell in map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Forest).Select(hex => hex.Cell))
        {
            forests++;
            WorldPoint coin = frame.WorldAt(HexGrid.Center(cell));
            ImmutableArray<WorldPoint> placed = [.. HintPlacement.Place(surface, cell, coin, HintKind.Tree, HintLevel.Medium).Select(spot => spot.Point)];
            Assert.Equal(placed, HintPlacement.Place(surface, cell, coin, HintKind.Tree, HintLevel.Medium).Select(spot => spot.Point));
            Assert.InRange(placed.Length, 0, 40);
            trees += placed.Length;
            foreach (WorldPoint tree in placed)
            {
                LatLng point = frame.LatLngAtWorld(tree.X, tree.Z);
                TexelPoint texel = frame.TexelAt(point);
                int column = (int)Math.Floor(texel.Column);
                int row = (int)Math.Floor(texel.Row);
                Assert.Equal(cell, surface.CellAt(column, row));
                Assert.True(surface.WaterAt(column, row) < 128);
                Assert.True(Math.Sqrt(Math.Pow(tree.X - coin.X, 2) + Math.Pow(tree.Z - coin.Z, 2)) >= HintPlacement.FreeRadius);
            }
        }

        Assert.True(forests > 5);
        Assert.True(trees > forests * 10);
    }

    /// <summary>The route joins at column edges and across 180 degrees, and stays above the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Checks <see cref="RouteLine"/> on the global route from Japan to California and the Western Europe route over the Alps, at both exaggerations.</para>
    /// <para>When to use: Run after a change to the route.</para>
    /// <para>Expected outcome: The end of each part equals the start of the next in unwrapped X, height and Z, no step is longer than about 1.2 units, and each point is above the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [InlineData("global")]
    [InlineData("western_europe")]
    public void RoutePartsJoinAndStayAboveTheGround(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        MapSurface surface = _maps.MillerSurface(mapId);
        SurfaceFrame frame = surface.Frame;
        SampleBoard board = SampleBoard.Create(map);
        var baseGround = new DrawnGround(surface, 1.0);
        foreach (ReliefExaggeration setting in new[] { ReliefExaggeration.Default, ReliefExaggeration.High })
        {
            DrawnGround ground = baseGround.WithExaggeration(ExaggerationTable.Factor(setting, map.Profile.Resolutions.Strategic, battle: false));
            ImmutableArray<RoutePart> parts = RouteLine.Build(ground, board.Route);
            Assert.True(parts.Length >= (mapId == "global" ? 2 : 1), $"{mapId} route has {parts.Length} parts");
            for (int index = 0; index < parts.Length; index++)
            {
                RoutePart part = parts[index];
                Assert.InRange(part.Column, 0, TerrainColumns.Count - 1);
                foreach ((double x, double y, double z) in part.Points)
                {
                    double unwrapped = x + (part.WidthsFromHome * frame.WorldWidth);
                    Assert.True(y >= ground.HeightAt(unwrapped, z) + RouteLine.Lift - 1e-6, $"{mapId} part {index} dips below the ground");
                    double columnWidth = frame.WorldWidth / TerrainColumns.Count;
                    double west = (-frame.WorldWidth / 2.0) + (part.Column * columnWidth);
                    Assert.InRange(x, west - 1e-6, west + columnWidth + 1e-6);
                }

                for (int step = 1; step < part.Points.Length; step++)
                {
                    double dx = part.Points[step].X - part.Points[step - 1].X;
                    double dz = part.Points[step].Z - part.Points[step - 1].Z;
                    Assert.True(Math.Sqrt((dx * dx) + (dz * dz)) < 1.3, $"{mapId} part {index} jumps");
                }

                if (index > 0)
                {
                    (double x, double y, double z) end = parts[index - 1].Points[^1];
                    (double x, double y, double z) start = part.Points[0];
                    Assert.Equal(end.x + (parts[index - 1].WidthsFromHome * frame.WorldWidth), start.x + (part.WidthsFromHome * frame.WorldWidth), 6);
                    Assert.Equal(end.y, start.y, 6);
                    Assert.Equal(end.z, start.z, 6);
                }
            }

            if (mapId == "global")
            {
                Assert.Contains(parts, part => part.WidthsFromHome != parts[0].WidthsFromHome);
            }
        }
    }
}
