using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Builds the street overlay of the urban cells of a map.</summary>
/// <remarks>
/// <para>Purpose: A city reads as built-up land when its ground has streets. The overlay covers every cell that was urban at the start, standing or lost, so it never changes during a match, and it is one grid for the whole hex at the hex's city turn (<see cref="CityTurn"/>), so lines run straight from cell to cell.</para>
/// <para>When to use: Once when a map is loaded, and when a battle opens.</para>
/// <para>Expected outcome: Equal corners for equal input. Water cells and cells that were never urban get nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StreetGrid
{
    /// <summary>Builds the overlay of one strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: The hex's urban cells, anchored at the hex's middle.</para>
    /// <para>When to use: For each hex of the world map that has urban cells.</para>
    /// <para>Expected outcome: A patch, or null when the hex has no urban cell on land.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or frame.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="hex">The strategic hex.</param>
    public static StreetPatch? ForHex(GameMap map, SurfaceFrame frame, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(frame);
        return Build(map, frame, hex, map.Profile.Resolutions.TacticalChildrenOf(hex).Order(), StreetSizes.WorldSpacingShare);
    }

    /// <summary>Builds the overlay of a battle map.</summary>
    /// <remarks>
    /// <para>Purpose: Every battle cell that was urban at the start, rubble included, anchored at the battle hex's middle, with finer streets.</para>
    /// <para>When to use: When a battle's map is built. A destroyed port that was never urban gets no streets.</para>
    /// <para>Expected outcome: One patch, or null when the battle has no urban cell on land.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="frame">The battle's frame.</param>
    /// <param name="view">The battle.</param>
    public static StreetPatch? ForBattle(GameMap map, SurfaceFrame frame, BattleView view)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(view);
        return Build(map, frame, view.Hex, view.Cells.Select(cell => cell.Cell).Order(), StreetSizes.BattleSpacingShare);
    }

    /// <summary>Builds a patch over the urban cells among some cells.</summary>
    /// <param name="map">The map.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="hex">The hex that anchors and turns the grid.</param>
    /// <param name="cells">The cells to look at, in cell order.</param>
    /// <param name="spacingShare">The line spacing as a share of the cell spacing.</param>
    private static StreetPatch? Build(GameMap map, SurfaceFrame frame, HexCell hex, IEnumerable<HexCell> cells, double spacingShare)
    {
        double wrap = frame.Wraps ? frame.WorldWidth : 0.0;
        WorldPoint anchor = frame.WorldAt(HexGrid.Center(hex));
        HexCell[] urban = [.. cells.Where(cell => map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && tactical.IsUrban && tactical.Terrain != TerrainKind.Water && Math.Abs(HexGrid.Center(cell).Latitude) < frame.Projection.MaxAbsLatitude - 0.01)];
        if (urban.Length == 0)
        {
            return null;
        }

        double cellSpacing = UrbanSlots.Spacing(frame, urban[0]);
        double spacing = spacingShare * cellSpacing;
        double lift = StreetSizes.LiftShare * cellSpacing;
        double yaw = CityTurn.YawOf(hex, frame);
        (double cosine, double sine) = (Math.Cos(yaw), Math.Sin(yaw));
        List<StreetVertex> vertices = [];
        List<int> indices = [];
        foreach (HexCell cell in urban)
        {
            WorldPoint[] ring = [.. HexGrid.Boundary(cell).Select(point => Unwrap(frame.WorldAt(point), anchor, wrap))];
            Fan(vertices, indices, Unwrap(frame.WorldAt(HexGrid.Center(cell)), anchor, wrap), ring);
        }

        // The grid coordinates come last, so that every corner reads one anchor, turn and spacing.
        ImmutableArray<StreetVertex> placed = [.. vertices.Select(corner =>
        {
            double x = corner.X - anchor.X;
            double z = corner.Z - anchor.Z;
            return corner with { U = ((x * cosine) - (z * sine)) / spacing, V = ((x * sine) + (z * cosine)) / spacing, Lift = lift };
        })];
        return new StreetPatch(hex, placed, [.. indices]);
    }

    /// <summary>Moves a point the short way round a world that wraps, next to the anchor.</summary>
    /// <param name="point">The point.</param>
    /// <param name="anchor">The anchor.</param>
    /// <param name="worldWidth">The world's width, or 0.</param>
    private static WorldPoint Unwrap(WorldPoint point, WorldPoint anchor, double worldWidth) => new(anchor.X + UrbanSlots.Short(point.X - anchor.X, worldWidth), point.Z);

    /// <summary>Fans a cell's outline into triangles from its middle and splits each into four, so that the overlay can bend with the ground.</summary>
    /// <param name="vertices">Receives the corners, shared between the triangles of the cell.</param>
    /// <param name="indices">Receives the triangles.</param>
    /// <param name="middle">The cell's middle.</param>
    /// <param name="ring">The outline's corners.</param>
    private static void Fan(List<StreetVertex> vertices, List<int> indices, WorldPoint middle, WorldPoint[] ring)
    {
        int Add(double x, double z)
        {
            vertices.Add(new StreetVertex(x, z, 0.0, 0.0, 0.0));
            return vertices.Count - 1;
        }

        int Between(int first, int second) => Add((vertices[first].X + vertices[second].X) / 2.0, (vertices[first].Z + vertices[second].Z) / 2.0);

        int center = Add(middle.X, middle.Z);
        int[] corners = [.. ring.Select(point => Add(point.X, point.Z))];
        int[] spokes = [.. corners.Select(corner => Between(center, corner))];
        for (int side = 0; side < corners.Length; side++)
        {
            int next = (side + 1) % corners.Length;
            int edge = Between(corners[side], corners[next]);
            indices.AddRange([center, spokes[side], spokes[next]]);
            indices.AddRange([spokes[side], corners[side], edge]);
            indices.AddRange([spokes[next], edge, corners[next]]);
            indices.AddRange([spokes[side], edge, spokes[next]]);
        }
    }
}
