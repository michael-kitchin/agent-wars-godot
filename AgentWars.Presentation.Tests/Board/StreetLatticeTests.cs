using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the street grid as numbers and the squares of a cell.</summary>
/// <remarks>
/// <para>Purpose: The streets and the blocks read one grid, and a cell's squares are chosen the same way every time.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class StreetLatticeTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The shared maps.</param>
    public StreetLatticeTests(MapFixture maps) => _maps = maps;

    /// <summary>Grid coordinates and world points are inverses, and a cell's squares have their middles in it and keep their order.</summary>
    [Fact]
    public void SquaresLieInTheirCellAndKeepTheirOrder()
    {
        GameMap map = _maps.Map("western_europe");
        SurfaceFrame frame = _maps.MillerSurface("western_europe").Frame;
        HexCell hex = map.Hexes.Values.OrderByDescending(item => item.Infrastructure.UrbanCells).First().Cell;
        HexCell[] children = [.. map.Profile.Resolutions.TacticalChildrenOf(hex)];
        StreetLattice grid = StreetLattice.For(map, frame, hex, children, StreetSizes.WorldSpacingShare)!;

        (double u, double v) = grid.GridOf(grid.PointAt(3.5, -7.25));
        Assert.Equal(3.5, u, 9);
        Assert.Equal(-7.25, v, 9);
        HexCell cell = children.Order().First(child => map.TacticalCells.TryGetValue(child, out TacticalCell tactical) && tactical.IsUrban);
        ImmutableArray<WorldPoint> squares = grid.SquaresIn(cell);
        // About 3.5 squares of half the cell spacing lie in a cell.
        Assert.InRange(squares.Length, 2, 6);
        Assert.Equal(squares.Length, squares.Distinct().Count());
        Assert.All(squares, square => Assert.Equal(cell, HexGrid.CellAt(frame.LatLngAtWorld(square.X, square.Z), cell.Resolution)));
        Assert.Equal(squares, grid.SquaresIn(cell));
        Assert.True(Math.Abs(grid.Spacing - (StreetSizes.WorldSpacingShare * StreetLattice.CellSpacing(frame, cell))) < grid.Spacing * 0.2);
    }
}
