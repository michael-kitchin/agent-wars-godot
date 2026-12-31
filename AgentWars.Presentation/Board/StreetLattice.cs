using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The street grid of one hex as numbers: where its squares are.</summary>
/// <remarks>
/// <para>Purpose: The streets (<see cref="StreetGrid"/>) and the blocks that stand in the squares between them (<see cref="UrbanSpots"/>, <see cref="Battles.BattleCityCluster"/>) read one grid, so a block can never stand across a street.</para>
/// <para>When to use: When the streets, the blocks or the heaps of a hex or a battle are prepared.</para>
/// <para>Expected outcome: Equal results for equal input. The grid runs at the hex's city turn (<see cref="CityTurn"/>), anchored at the hex's middle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Frame">The frame.</param>
/// <param name="Anchor">The hex's middle, where grid coordinates are zero.</param>
/// <param name="Yaw">The yaw of the hex's city turn, which the U axis runs along.</param>
/// <param name="Spacing">The distance between two neighboring lines, in world units.</param>
public sealed record StreetLattice(SurfaceFrame Frame, WorldPoint Anchor, double Yaw, double Spacing)
{
    /// <summary>Makes the grid of a hex, spaced by the cell spacing where its cities are.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that decides which cells measure the spacing, so that the streets and the blocks never disagree.</para>
    /// <para>When to use: For a hex of the world map with its tactical cells.</para>
    /// <para>Expected outcome: The grid, or null when none of the cells is urban on land.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="hex">The hex that anchors and turns the grid.</param>
    /// <param name="cells">The cells to look at.</param>
    /// <param name="spacingShare">The line spacing as a share of the cell spacing.</param>
    public static StreetLattice? For(GameMap map, SurfaceFrame frame, HexCell hex, IEnumerable<HexCell> cells, double spacingShare)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(cells);
        HexCell[] urban = [.. UrbanOnLand(map, frame, cells)];
        return urban.Length == 0 ? null : new StreetLattice(frame, frame.WorldAt(HexGrid.Center(hex)), CityTurn.YawOf(hex, frame), spacingShare * CellSpacing(frame, urban[0]));
    }

    /// <summary>Makes the grid of a battle map.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's streets and blocks read the grid from the battle alone, so they cannot disagree.</para>
    /// <para>When to use: When a battle's streets, blocks or heaps are prepared.</para>
    /// <para>Expected outcome: The grid anchored at the battle hex's middle, with finer streets measured at the battle's first cell.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="frame">The battle's frame.</param>
    /// <param name="view">The battle.</param>
    public static StreetLattice ForBattle(SurfaceFrame frame, BattleView view)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(view);
        return new StreetLattice(frame, frame.WorldAt(HexGrid.Center(view.Hex)), CityTurn.YawOf(view.Hex, frame), StreetSizes.BattleSpacingShare * CellSpacing(frame, view.Cells.Min(cell => cell.Cell)));
    }

    /// <summary>Picks the cells whose ground gets streets, in cell order.</summary>
    /// <param name="map">The map.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="cells">The cells to look at.</param>
    internal static IEnumerable<HexCell> UrbanOnLand(GameMap map, SurfaceFrame frame, IEnumerable<HexCell> cells) =>
        cells.Order().Where(cell => map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && tactical.IsUrban && tactical.Terrain != TerrainKind.Water && Math.Abs(HexGrid.Center(cell).Latitude) < frame.Projection.MaxAbsLatitude - 0.01);

    /// <summary>Gives the distance from a cell's middle to the nearest neighbor's middle, which is the cell spacing of a map at that place.</summary>
    /// <remarks>
    /// <para>Purpose: The street grid measures a map's cells.</para>
    /// <para>When to use: When a size is a share of the cell spacing.</para>
    /// <para>Expected outcome: A distance in world units.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null frame.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="cell">The cell.</param>
    public static double CellSpacing(SurfaceFrame frame, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(frame);
        double wrap = frame.Wraps ? frame.WorldWidth : 0.0;
        WorldPoint center = frame.WorldAt(HexGrid.Center(cell));
        return HexGrid.Disk(cell, 1).Where(other => other != cell).Min(other =>
        {
            WorldPoint at = frame.WorldAt(HexGrid.Center(other));
            double x = Short(at.X - center.X, wrap);
            double z = at.Z - center.Z;
            return Math.Sqrt((x * x) + (z * z));
        });
    }

    /// <summary>Gives the grid coordinates of a point, where a whole number lies on a line.</summary>
    /// <param name="point">The point, on either side of a world that wraps.</param>
    public (double U, double V) GridOf(WorldPoint point)
    {
        double x = Short(point.X - Anchor.X, Frame.Wraps ? Frame.WorldWidth : 0.0);
        double z = point.Z - Anchor.Z;
        (double cosine, double sine) = (Math.Cos(Yaw), Math.Sin(Yaw));
        return (((x * cosine) - (z * sine)) / Spacing, ((x * sine) + (z * cosine)) / Spacing);
    }

    /// <summary>Gives the world point of grid coordinates, inside the world's own range of X.</summary>
    /// <param name="u">The coordinate along the city turn.</param>
    /// <param name="v">The coordinate at right angles to it.</param>
    public WorldPoint PointAt(double u, double v)
    {
        (double cosine, double sine) = (Math.Cos(Yaw), Math.Sin(Yaw));
        double x = Anchor.X + (Spacing * ((u * cosine) + (v * sine)));
        double z = Anchor.Z + (Spacing * ((v * cosine) - (u * sine)));
        double width = Frame.Wraps ? Frame.WorldWidth : 0.0;
        return new WorldPoint(width > 0.0 ? x - (width * Math.Floor((x + (width / 2.0)) / width)) : x, z);
    }

    /// <summary>Lists the middles of the squares of a cell, in an order from a hash of the cell's id.</summary>
    /// <remarks>
    /// <para>Purpose: A square belongs to the one cell that holds its middle, so no square is ever taken twice.</para>
    /// <para>When to use: To choose where a cell's blocks stand. The first squares of the list are a random choice that is the same every time.</para>
    /// <para>Expected outcome: The middles of the squares between the lines whose middle lies in the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public ImmutableArray<WorldPoint> SquaresIn(HexCell cell)
    {
        (double u, double v) = GridOf(Frame.WorldAt(HexGrid.Center(cell)));
        // A hex cell reaches less than 0.6 of its spacing from its middle. A square more for the frame's stretching.
        double reach = (0.75 * CellSpacing(Frame, cell) / Spacing) + 1.0;
        var found = new List<(double Order, int U, int V, WorldPoint Point)>();
        for (int column = (int)Math.Floor(u - reach); column <= (int)Math.Ceiling(u + reach); column++)
        {
            for (int row = (int)Math.Floor(v - reach); row <= (int)Math.Ceiling(v + reach); row++)
            {
                WorldPoint middle = PointAt(column + 0.5, row + 0.5);
                if (HexGrid.CellAt(Frame.LatLngAtWorld(middle.X, middle.Z), cell.Resolution) == cell)
                {
                    found.Add((HintPlacement.Unit($"{cell}:square:{column}:{row}", 0, 0), column, row, middle));
                }
            }
        }

        return [.. found.OrderBy(item => item.Order).ThenBy(item => item.U).ThenBy(item => item.V).Select(item => item.Point)];
    }

    /// <summary>Gives the short way between two places of a world that wraps.</summary>
    /// <param name="difference">The difference of their X values.</param>
    /// <param name="worldWidth">The world's width, or 0 for one that does not wrap.</param>
    internal static double Short(double difference, double worldWidth) => worldWidth > 0.0 ? difference - (worldWidth * Math.Round(difference / worldWidth)) : difference;
}
