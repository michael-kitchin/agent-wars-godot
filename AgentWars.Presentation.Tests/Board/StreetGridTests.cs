using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Battles;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>The street overlay of the squares where blocks may stand.</summary>
[Collection(LoadedMapsGroup.Name)]
public sealed class StreetGridTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Writes the load figures.</summary>
    private readonly ITestOutputHelper _output;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The shared maps.</param>
    /// <param name="output">The test output.</param>
    public StreetGridTests(MapFixture maps, ITestOutputHelper output)
    {
        _maps = maps;
        _output = output;
    }

    /// <summary>Whether a cell takes streets.</summary>
    private static bool IsStreetCell(GameMap map, HexCell cell) => map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && tactical.IsUrban && tactical.Terrain != TerrainKind.Water;

    /// <summary>Gives the middles of a patch's squares, in grid coordinates rounded down.</summary>
    /// <param name="patch">The patch.</param>
    private static HashSet<(int U, int V)> SquaresOf(StreetPatch patch) => [.. Enumerable.Range(0, patch.Indices.Length / 6).Select(quad =>
    {
        StreetVertex[] corners = [.. Enumerable.Range(0, 6).Select(i => patch.Vertices[patch.Indices[(quad * 6) + i]])];
        return ((int)Math.Floor((corners.Min(c => c.U) + corners.Max(c => c.U)) / 2.0), (int)Math.Floor((corners.Min(c => c.V) + corners.Max(c => c.V)) / 2.0));
    })];

    /// <summary>Every standing block stands in a drawn square of its hex's streets, and the squares lie on the hex's urban land.</summary>
    [Fact]
    public void BlocksStandInTheDrawnSquares()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        foreach (StreetPatch patch in spots.Streets.Take(60))
        {
            HexCell[] children = [.. map.Profile.Resolutions.TacticalChildrenOf(patch.Hex).Order()];
            StreetLattice grid = StreetLattice.For(map, surface.Frame, patch.Hex, children, StreetSizes.WorldSpacingShare)!;
            HashSet<(int U, int V)> drawn = SquaresOf(patch);
            Assert.All(spots.Standing(patch.Hex, 0), spot =>
            {
                (double u, double v) = grid.GridOf(spot.Point);
                Assert.Contains(((int)Math.Floor(u), (int)Math.Floor(v)), drawn);
            });
            Assert.All(drawn, square =>
            {
                WorldPoint middle = grid.PointAt(square.U + 0.5, square.V + 0.5);
                Assert.Contains(HexGrid.CellAt(surface.Frame.LatLngAtWorld(middle.X, middle.Z), children[0].Resolution), children);
            });
        }
    }

    /// <summary>About nine in ten of the drawn squares of a whole map hold a block.</summary>
    /// <param name="mapId">The map.</param>
    [Theory]
    [InlineData("western_europe")]
    [InlineData("global")]
    public void BlocksCoverAboutNineInTenOfTheDrawnSquares(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        UrbanSpots spots = UrbanSpots.Prepare(map, _maps.MillerSurface(mapId));
        int drawn = spots.Streets.Sum(patch => patch.Indices.Length / 6);
        int blocks = spots.Streets.Sum(patch => spots.Standing(patch.Hex, 0).Length);
        _output.WriteLine($"{mapId}: {drawn} drawn squares, {blocks} blocks, {(double)blocks / drawn:P1}");

        Assert.InRange((double)blocks / drawn, 0.87, 0.93);
    }

    /// <summary>A battle's streets cover the same squares whether its cities stand or lie in rubble, and preparing twice gives the same patch.</summary>
    [Fact]
    public void ABattlePatchCoversRubbleCells()
    {
        MapSurface surface = BattleSamples.LocalSurface();
        BattleView Made(bool rubble) => BattleSamples.View(1) with
        {
            Cells = [.. BattleSamples.Cells.Select(cell => new BattleCellView(cell, "A1", TerrainKind.Plains, true, [], []) { Urban = true, Rubble = rubble })],
        };
        IReadOnlySet<HexCell> named = new HashSet<HexCell>();
        var levels = new Dictionary<HexCell, HintLevel>();

        StreetPatch standing = BattleGround.Streets(Made(false), surface, named, levels)!;
        StreetPatch fallen = BattleGround.Streets(Made(true), surface, named, levels)!;

        Assert.Equal(standing.Vertices, fallen.Vertices);
        Assert.Equal(standing.Indices, fallen.Indices);
        StreetLattice grid = StreetLattice.ForBattle(surface.Frame, Made(false));
        HashSet<(int U, int V)> drawn = SquaresOf(standing);
        Assert.All(BattleGround.UrbanSpots(Made(false), surface, named, levels).Values.SelectMany(blocks => blocks), block =>
        {
            (double u, double v) = grid.GridOf(block.Point);
            Assert.Contains(((int)Math.Floor(u), (int)Math.Floor(v)), drawn);
        });
    }

    /// <summary>A hex with no urban cell has no patch.</summary>
    [Fact]
    public void AHexWithoutACityHasNoStreets()
    {
        GameMap map = _maps.Map("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, _maps.MillerSurface("western_europe"));
        HexCell hex = map.Hexes.Values.First(item => item.Infrastructure.UrbanCells == 0).Cell;

        Assert.DoesNotContain(spots.Streets, patch => patch.Hex == hex);
    }
}
