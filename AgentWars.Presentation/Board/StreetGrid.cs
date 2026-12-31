using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Builds the street overlay from the street squares where a block may stand.</summary>
/// <remarks>
/// <para>Purpose: A city reads as built-up land when its ground has streets. The overlay is the squares of one grid for the whole hex (<see cref="StreetLattice"/>) where a block may stand, so that about nine in ten of the squares it draws hold a block (<see cref="UrbanDensity"/>) and none is drawn where no block can stand. It reads only the map's start, so it never changes during a match, and a lost city keeps it under its heaps.</para>
/// <para>When to use: Once when a map is loaded, and when a battle opens.</para>
/// <para>Expected outcome: Equal corners for equal input. A square's outer sides reach half a line past it, so that the line round the built area shows whole.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StreetGrid
{
    /// <summary>Builds the overlay of some squares of one grid.</summary>
    /// <remarks>
    /// <para>Purpose: One quad for each square, with the grid's coordinates, so that lines run straight from square to square.</para>
    /// <para>When to use: For each hex of the world map, and once for a battle.</para>
    /// <para>Expected outcome: A patch, or null when there is no square.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null lattice or squares.</para>
    /// </remarks>
    /// <param name="lattice">The grid.</param>
    /// <param name="hex">The hex that the patch belongs to.</param>
    /// <param name="squares">The middles of the squares.</param>
    /// <param name="cellSpacing">The spacing of the grid's tactical cells, which sets how far above the ground it lies.</param>
    public static StreetPatch? Patch(StreetLattice lattice, HexCell hex, IEnumerable<WorldPoint> squares, double cellSpacing)
    {
        ArgumentNullException.ThrowIfNull(lattice);
        ArgumentNullException.ThrowIfNull(squares);
        HashSet<(int U, int V)> set = [.. squares.Select(square =>
        {
            (double u, double v) = lattice.GridOf(square);
            return ((int)Math.Floor(u), (int)Math.Floor(v));
        })];
        if (set.Count == 0)
        {
            return null;
        }

        double wrap = lattice.Frame.Wraps ? lattice.Frame.WorldWidth : 0.0;
        double lift = StreetSizes.LiftShare * cellSpacing;
        double edge = StreetSizes.LineShare / 2.0;
        List<StreetVertex> vertices = [];
        List<int> indices = [];
        foreach ((int column, int row) in set.OrderBy(square => square.U).ThenBy(square => square.V))
        {
            double left = column - (set.Contains((column - 1, row)) ? 0.0 : edge);
            double right = column + 1 + (set.Contains((column + 1, row)) ? 0.0 : edge);
            double top = row - (set.Contains((column, row - 1)) ? 0.0 : edge);
            double bottom = row + 1 + (set.Contains((column, row + 1)) ? 0.0 : edge);
            int first = vertices.Count;
            foreach ((double u, double v) in (ReadOnlySpan<(double, double)>)[(left, top), (right, top), (right, bottom), (left, bottom)])
            {
                WorldPoint point = lattice.PointAt(u, v);
                double x = lattice.Anchor.X + StreetLattice.Short(point.X - lattice.Anchor.X, wrap);
                vertices.Add(new StreetVertex(x, point.Z, u, v, lift));
            }

            indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }

        return new StreetPatch(hex, [.. vertices], [.. indices]);
    }
}
