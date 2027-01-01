using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests that a lost city leaves rubble over all of its cells.</summary>
/// <remarks>
/// <para>Purpose: Blocks keep clear of the middle of a hex, where its piece hovers. Rubble is low enough to lie there, so a lost cell in the middle shows a heap and not the flat disk that stands in for one.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class RubbleCoverTests
{
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The fixture.</param>
    public RubbleCoverTests(MapFixture maps) => _maps = maps;

    /// <summary>With every city lost, each urban cell on land has a heap, except one with a city name, an airport or a seaport.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [InlineData("western_europe")]
    [InlineData("global")]
    public void EveryLostCellOnLandHasAHeap(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        MapSurface surface = _maps.MillerSurface(mapId);
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        IReadOnlySet<HexCell> wet = InfraMarks.WetCells(map, surface);
        HashSet<HexCell> heaps = [.. map.Hexes.Keys.SelectMany(hex => spots.FallenCells(hex, int.MaxValue))];

        HexCell[] bare =
        [
            .. map.TacticalCells
                .Where(pair => pair.Value.IsUrban && !pair.Value.IsAirport && !pair.Value.IsSeaport && !map.CityNames.ContainsKey(pair.Key))
                .Where(pair => map.Hexes.ContainsKey(HexGrid.Parent(pair.Key, map.Profile.Resolutions.Strategic)))
                .Select(pair => pair.Key)
                .Where(cell => !wet.Contains(cell) && !heaps.Contains(cell)),
        ];

        int middle = bare.Count(cell => IsInTheMiddle(map, surface, surface.Frame.WorldAt(HexGrid.Center(cell)), HexGrid.Parent(cell, map.Profile.Resolutions.Strategic)));
        Assert.True(bare.Length == 0, $"{bare.Length} lost cells have no heap, {middle} of them in the middle of a hex. {heaps.Count} cells have one.");
    }

    /// <summary>Standing blocks still keep clear of the middle, and losing the city puts heaps there.</summary>
    [Fact]
    public void OnlyRubbleLiesInTheMiddleOfAHex()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        int inTheMiddle = 0;
        foreach (HexCell hex in map.Hexes.Keys)
        {
            Assert.DoesNotContain(spots.Standing(hex, 0), spot => IsInTheMiddle(map, surface, spot.Point, hex));
            inTheMiddle += spots.Fallen(hex, int.MaxValue).Count(spot => IsInTheMiddle(map, surface, spot.Point, hex));
        }

        Assert.True(inTheMiddle > 0);
    }

    /// <summary>Smoke rises beside the middle of a hex, where it would cover the piece, whenever a heap lies elsewhere.</summary>
    [Fact]
    public void SmokeLeavesTheMiddleClearWhereItCan()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        foreach (HexCell hex in map.Hexes.Keys)
        {
            ImmutableArray<HintSpot> heaps = spots.Fallen(hex, int.MaxValue);
            ImmutableArray<HintSpot> smoking = spots.Smoking(hex, int.MaxValue);

            Assert.Equal(heaps.IsEmpty, smoking.IsEmpty);
            if (heaps.Any(spot => !IsInTheMiddle(map, surface, spot.Point, hex)))
            {
                Assert.DoesNotContain(smoking, spot => IsInTheMiddle(map, surface, spot.Point, hex));
            }
        }
    }

    /// <summary>Says whether a point is in the circle that a hex keeps free of blocks for its piece.</summary>
    /// <param name="map">The map.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="point">The point.</param>
    /// <param name="hex">The strategic hex.</param>
    private static bool IsInTheMiddle(GameMap map, MapSurface surface, WorldPoint point, HexCell hex)
    {
        Assert.True(map.Hexes.ContainsKey(hex));
        WorldPoint middle = surface.Frame.WorldAt(HexGrid.Center(hex));
        return Math.Sqrt(Math.Pow(point.X - middle.X, 2) + Math.Pow(point.Z - middle.Z, 2)) < HintPlacement.FreeRadius;
    }
}
