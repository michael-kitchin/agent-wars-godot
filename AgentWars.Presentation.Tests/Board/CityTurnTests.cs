using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>The one turn that a city hex's blocks share, and the shape of each block.</summary>
[Collection(LoadedMapsGroup.Name)]
public sealed class CityTurnTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The shared maps.</param>
    public CityTurnTests(MapFixture maps) => _maps = maps;

    /// <summary>Many hexes use all four angles, and a hex always takes the same one.</summary>
    [Fact]
    public void EveryHexTakesOneOfTheFourAnglesStably()
    {
        HexCell[] hexes = [.. HexGrid.Disk(HexGrid.CellAt(new LatLng(48.0, 2.0), 3), 6)];

        Assert.All(hexes, hex =>
        {
            Assert.Contains(CityTurn.DegreesOf(hex), CityTurn.Choices);
            Assert.Equal(CityTurn.DegreesOf(hex), CityTurn.DegreesOf(hex));
        });
        Assert.Equal(CityTurn.Choices.Count, hexes.Select(CityTurn.DegreesOf).Distinct().Count());
    }

    /// <summary>On a frame where north is toward -Z, the yaw turns an edge to the chosen angle east of north.</summary>
    [Fact]
    public void TheYawIsMeasuredFromNorth()
    {
        GameMap map = _maps.Map("western_europe");
        SurfaceFrame frame = _maps.MillerSurface("western_europe").Frame;

        Assert.All(map.Hexes.Keys.Take(50), hex =>
        {
            double edge = CityTurn.YawOf(hex, frame);
            double east = CityTurn.DegreesOf(hex) * Math.PI / 180.0;
            Assert.Equal(Math.Cos((Math.PI / 2.0) - east), Math.Cos(edge), 3);
            Assert.Equal(Math.Sin((Math.PI / 2.0) - east), Math.Sin(edge), 3);
        });
    }

    /// <summary>Every block of a hex shares its yaw, and each block is a rectangle inside its square.</summary>
    [Fact]
    public void BlocksShareTheirHexsTurnAndAreRectangles()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        int along = 0;
        int across = 0;
        foreach (HexCell hex in map.Hexes.Keys.Where(spots.Has))
        {
            double turn = CityTurn.YawOf(hex, surface.Frame);
            ImmutableArray<HintSpot> blocks = spots.Standing(hex, 0);
            Assert.All(blocks, block =>
            {
                Assert.Equal(turn, block.Yaw, 9);
                Assert.Equal(1.0, Math.Max(block.StretchX, block.StretchZ));
                Assert.InRange(Math.Min(block.StretchX, block.StretchZ), UrbanFootprint.ShortLow, 1.0);
            });
            along += blocks.Count(block => block.StretchZ < block.StretchX);
            across += blocks.Count(block => block.StretchX < block.StretchZ);
            ImmutableArray<HintSpot> heaps = spots.Fallen(hex, int.MaxValue);
            Assert.All(heaps, heap => Assert.NotEqual(turn, heap.Yaw));
            Assert.Equal(heaps.Select(heap => heap.Yaw), spots.Fallen(hex, int.MaxValue).Select(heap => heap.Yaw));
        }

        Assert.InRange((double)along / (along + across), 0.4, 0.6);
    }
}
