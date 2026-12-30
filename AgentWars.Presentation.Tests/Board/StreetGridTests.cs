using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Battles;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>The street overlay of the urban cells.</summary>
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

    /// <summary>Whether a point lies in a convex outline.</summary>
    private static bool Inside(WorldPoint[] ring, double x, double z)
    {
        int sign = 0;
        for (int index = 0; index < ring.Length; index++)
        {
            WorldPoint from = ring[index];
            WorldPoint to = ring[(index + 1) % ring.Length];
            int side = Math.Sign(((to.X - from.X) * (z - from.Z)) - ((to.Z - from.Z) * (x - from.X)));
            if (side != 0 && sign != 0 && side != sign)
            {
                return false;
            }

            sign = side == 0 ? sign : side;
        }

        return true;
    }

    /// <summary>Every triangle lies on an urban land cell of its hex, and shared corners agree on the grid.</summary>
    [Fact]
    public void TrianglesLieOnUrbanCellsAndShareOneGrid()
    {
        GameMap map = _maps.Map("western_europe");
        SurfaceFrame frame = _maps.MillerSurface("western_europe").Frame;
        foreach (HexCell hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0).Select(item => item.Cell).Take(60))
        {
            StreetPatch? patch = StreetGrid.ForHex(map, frame, hex);
            HexCell[] cells = [.. map.Profile.Resolutions.TacticalChildrenOf(hex).Where(cell => IsStreetCell(map, cell))];
            if (cells.Length == 0)
            {
                Assert.Null(patch);
                continue;
            }

            Assert.NotNull(patch);
            WorldPoint[][] rings = [.. cells.Select(cell => HexGrid.Boundary(cell).Select(frame.WorldAt).ToArray())];
            for (int index = 0; index < patch.Indices.Length; index += 3)
            {
                StreetVertex[] corners = [patch.Vertices[patch.Indices[index]], patch.Vertices[patch.Indices[index + 1]], patch.Vertices[patch.Indices[index + 2]]];
                double x = corners.Average(corner => corner.X);
                double z = corners.Average(corner => corner.Z);
                Assert.Contains(rings, ring => Inside(ring, x, z));
            }

            Assert.All(patch.Vertices.GroupBy(corner => (Math.Round(corner.X, 6), Math.Round(corner.Z, 6))), same =>
            {
                Assert.Single(same.Select(corner => (Math.Round(corner.U, 5), Math.Round(corner.V, 5))).Distinct());
            });
        }
    }

    /// <summary>The grid's first axis runs along the edges of the hex's blocks, and building twice gives the same patch.</summary>
    [Fact]
    public void TheGridRunsWithTheBlocks()
    {
        GameMap map = _maps.Map("western_europe");
        MapSurface surface = _maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        HexCell hex = map.Hexes.Keys.Order().First(cell => spots.Has(cell) && spots.Standing(cell, 0).Length > 0);
        StreetPatch patch = StreetGrid.ForHex(map, surface.Frame, hex)!;
        StreetVertex first = patch.Vertices[0];
        StreetVertex other = patch.Vertices.First(corner => Math.Abs(corner.U - first.U) > 0.5);
        double yaw = spots.Standing(hex, 0)[0].Yaw;
        double x = other.X - first.X;
        double z = other.Z - first.Z;
        double spacing = StreetSizes.WorldSpacingShare * StreetLattice.CellSpacing(surface.Frame, patch.Vertices.Length > 0 ? map.Profile.Resolutions.TacticalChildrenOf(hex).Order().First(cell => IsStreetCell(map, cell)) : hex);

        Assert.Equal(((x * Math.Cos(yaw)) - (z * Math.Sin(yaw))) / spacing, other.U - first.U, 6);
        StreetPatch again = StreetGrid.ForHex(map, surface.Frame, hex)!;
        Assert.Equal(patch.Vertices, again.Vertices);
        Assert.Equal(patch.Indices, again.Indices);
    }

    /// <summary>A battle's streets cover every cell that was urban at the start, whether its city stands or lies in rubble.</summary>
    [Fact]
    public void ABattlePatchCoversRubbleCells()
    {
        GameMap map = _maps.Map("western_europe");
        SurfaceFrame frame = _maps.MillerSurface("western_europe").Frame;
        HexCell hex = map.Hexes.Values.OrderByDescending(item => item.Infrastructure.UrbanCells).First().Cell;
        HexCell[] children = [.. map.Profile.Resolutions.TacticalChildrenOf(hex).Order()];
        BattleView view = BattleSamples.View(1) with
        {
            Hex = hex,
            Cells = [.. children.Select(cell => new BattleCellView(cell, "A1", map.TacticalCells[cell].Terrain, true, [], []) { Rubble = true })],
        };

        StreetPatch patch = StreetGrid.ForBattle(map, frame, view)!;

        int urban = children.Count(cell => IsStreetCell(map, cell));
        Assert.Equal(urban * 6 * 4 * 3, patch.Indices.Length);
    }

    /// <summary>A hex with no urban cell has no patch.</summary>
    [Fact]
    public void AHexWithoutACityHasNoStreets()
    {
        GameMap map = _maps.Map("western_europe");
        HexCell hex = map.Hexes.Values.First(item => item.Infrastructure.UrbanCells == 0).Cell;

        Assert.Null(StreetGrid.ForHex(map, _maps.MillerSurface("western_europe").Frame, hex));
    }

    /// <summary>Writes the load of the whole map's overlay, for the later measurement.</summary>
    [Theory]
    [InlineData("western_europe")]
    [InlineData("global")]
    public void TheLoadOfAWholeMapIsBounded(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        SurfaceFrame frame = _maps.MillerSurface(mapId).Frame;
        StreetPatch[] patches = [.. map.Hexes.Keys.Select(hex => StreetGrid.ForHex(map, frame, hex)).OfType<StreetPatch>()];
        int vertices = patches.Sum(patch => patch.Vertices.Length);
        _output.WriteLine($"{mapId}: {patches.Length} patches, {vertices} vertices, {patches.Sum(patch => patch.Indices.Length) / 3} triangles");

        Assert.NotEmpty(patches);
    }
}
